using System;
using System.IO;
using System.Linq;
using CourtX;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FiveWaypointReview
{
    // A separate player can capture the screen-space HUD after IMGUI has drawn.
    public static void BuildCapturePlayer()
    {
        string output=Path.Combine(ReactiveReview.Folder,"HudProbe","CourtX.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report=UnityEditor.BuildPipeline.BuildPlayer(new UnityEditor.BuildPlayerOptions{
            scenes=new[]{FivePlayerAuthoring.Scene},target=UnityEditor.BuildTarget.StandaloneWindows64,
            locationPathName=output,extraScriptingDefines=new[]{"COURTX_FIVE_REVIEW"}});
        Check(report.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Windows HUD capture player builds.");
    }

    // Capture the same approach in the actual practice scene for visual comparisons.
    public static void CaptureApproach()
    {
        var scene=EditorSceneManager.OpenScene(FivePlayerAuthoring.Scene,OpenSceneMode.Additive);
        try
        {
            var game=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<FiveCourtGame>(true)).Single();
            ReactiveReview.InvokeInEditor(game.player,"Awake");
            game.Role=4;
            game.StartPractice();
            var actors=new FiveActors(game);
            var s=game.Live;
            s.phase=1;
            FiveRules.Refresh(s);
            var eye=game.player.eyes;
            var target=FiveRules.World(FiveCoach.RunTarget(s));
            var forward=Vector3.ProjectOnPlane(eye.transform.forward,Vector3.up).normalized;
            var body=game.player.GetComponent<CharacterController>();
            body.enabled=false;
            Directory.CreateDirectory(ReactiveReview.Folder);
            foreach(float distance in new[]{6f,2f,1.05f,.95f})
            {
                game.player.transform.position=target-forward*distance;
                s.positions[s.controlled]=FiveRules.Flat(game.player.transform.position);
                foreach(int pitch in new[]{0,28,65})
                {
                    eye.transform.rotation=Quaternion.LookRotation(forward)*Quaternion.Euler(pitch,0,0);
                    actors.Apply();
                    Capture(eye,Path.Combine(ReactiveReview.Folder,$"{ReactiveReview.Label}-{Mathf.RoundToInt(distance*100)}cm-{pitch}.png"));
                }
            }
        }
        finally{EditorSceneManager.CloseScene(scene,true);}
    }

    public static void CaptureScreen()
    {
        var scene=EditorSceneManager.OpenScene(FivePlayerAuthoring.Scene,OpenSceneMode.Additive);
        try
        {
            var game=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<FiveCourtGame>(true)).Single();
            ReactiveReview.InvokeInEditor(game.player,"Awake");
            game.Play=FivePlay.Screen;game.Role=0;game.StartPractice();
            var s=game.Live;
            s.phase=2;
            var set=FiveZoneBook.Frame(s.play,s.branch,1);
            for(int i=0;i<5;i++){s.positions[i]=set.offense[i];s.positions[5+i]=set.defense[i];}
            FiveRules.Refresh(s);
            game.player.GetComponent<CharacterController>().enabled=false;
            var eye=game.player.eyes;
            game.player.transform.position=FiveRules.World(s.positions[0]);
            eye.transform.LookAt(FiveRules.World(s.positions[4],.70f));
            var actors=new FiveActors(game);
            game.StepPractice(1f/60);
            actors.Apply();
            Directory.CreateDirectory(ReactiveReview.Folder);
            Capture(eye,Path.Combine(ReactiveReview.Folder,"set-screen.png"));
        }
        finally{EditorSceneManager.CloseScene(scene,true);}
    }

    static void Capture(Camera eye,string path)
    {
        var previous=RenderTexture.active;
        var originalTarget=eye.targetTexture;
        var rt=RenderTexture.GetTemporary(960,600,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var pixels=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        try
        {
            eye.targetTexture=rt;
            eye.Render();
            RenderTexture.active=rt;
            pixels.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            pixels.Apply();
            File.WriteAllBytes(path,pixels.EncodeToPNG());
        }
        finally
        {
            eye.targetTexture=originalTarget;
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(pixels);
        }
    }

    public static void Run()
    {
        var scene=EditorSceneManager.OpenScene(FivePlayerAuthoring.Scene,OpenSceneMode.Additive);
        try
        {
            var game=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<FiveCourtGame>(true)).Single();
            ReactiveReview.InvokeInEditor(game.player,"Awake");
            game.Role=4;
            game.SaveFolder=Path.Combine(ReactiveReview.Folder,"waypoint-records");
            game.StartPractice();
            var actors=new FiveActors(game);
            var s=game.Live;
            int self=s.controlled;
            actors.Apply();
            Check(actors.ArrivalOpacity==0,"Spawning in position does not acknowledge an arrival.");

            var eye=game.player.eyes;
            s.phase=1;
            FiveRules.Refresh(s);
            var destination=FiveCoach.RunTarget(s);
            var forward=FiveRules.Flat(eye.transform.forward).normalized;
            void Stand(float distance)
            {
                var p=destination-forward*distance;
                game.player.transform.position=FiveRules.World(p);
                s.positions[self]=p;
            }
            game.player.GetComponent<CharacterController>().enabled=false;
            Stand(1.05f);
            actors.Apply();
            var arrow=game.transform.Find("Your running waypoint");
            var ring=game.transform.Find("Suggested tactical area");
            Check(!arrow,"A run target has no floating arrow.");
            var mat=ring.GetComponent<MeshRenderer>().sharedMaterial;
            Check(mat&&mat.shader.isSupported,"Floor marker shader is supported.");
            Check(ring.gameObject.activeInHierarchy&&Mathf.Abs(ring.position.y-.035f)<.001f
                && Mathf.Abs(Vector3.Dot(ring.forward,Vector3.up))>.999f,"The ground marker stays on the court.");
            float radius=ring.localScale.x*.82f*.5f;
            Check(Mathf.Approximately(radius,FiveCoach.PlayerArrival)&&Mathf.Approximately(radius,1f),
                "The outer mint edge matches the one-metre arrival boundary.");
            CheckHud(eye);
            Stand(1.01f);
            game.StepPractice(1f/60);actors.Apply();
            Check(ring.gameObject.activeInHierarchy,"One centimetre outside the ring is still en route.");
            // Use a cardinal offset so the point exactly on the boundary is representable.
            s.positions[self]=destination+Vector2.right;
            game.player.transform.position=FiveRules.World(s.positions[self]);
            game.StepPractice(1f/60);
            actors.Apply();
            Check(actors.ArrivalOpacity>.95f && !ring.gameObject.activeInHierarchy,
                "Entering the outer tolerance acknowledges arrival and clears the ordinary marker.");
            Stand(1.4f);
            s.time+=.75f;
            actors.Apply();
            Check(actors.ArrivalOpacity>0 && actors.ArrivalOpacity<1 && !ring.gameObject.activeInHierarchy,
                "Turning away after an ordinary arrival keeps the beat complete as the confirmation fades.");
            s.time+=1;
            actors.Apply();
            Check(actors.ArrivalOpacity==0,"A pending new waypoint does not keep prior feedback visible.");
            s.time=0; // Leave the fixture round unarchived when starting another.
            ReactiveReview.InvokeInEditor(game,"BeginRound",FiveDrill.Create(FivePlay.Horns,2,true));
            s=game.Live;
            s.positions[s.controlled]=new Vector2(-5,10);
            actors.Apply();
            Check(actors.ArrivalOpacity==0 && !ring.gameObject.activeInHierarchy,
                "The opening of the assessment shows no destination even if the human is away.");
            s.drill.stage=FiveDrillStage.Decision;
            actors.Apply();
            Check(!ring.gameObject.activeInHierarchy,
                "The assessment decision hides both directional markers.");
            game.Play=FivePlay.Screen;game.Role=0;game.StartPractice();
            s=game.Live;s.phase=2;
            var set=FiveZoneBook.Frame(s.play,s.branch,1);
            for(int i=0;i<5;i++){s.positions[i]=set.offense[i];s.positions[5+i]=set.defense[i];}
            FiveRules.Refresh(s);actors.Apply();
            var tee=game.transform.Find("Set screen");
            Check(tee&&tee.gameObject.activeInHierarchy,"The planted screen shows its T.");
            Check(Vector3.Dot(tee.up,FiveRules.World(s.positions[6]-s.positions[4]).normalized)>.98f,
                "The crossbar faces the defender.");
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || COURTX_QUEST
            game.StepPractice(1f/60);actors.Apply();
            var toX2=FiveRules.World(s.positions[6]-s.positions[4]).normalized;
            Check(Vector3.Dot(game.actors[4].transform.forward,toX2)>.999f,
                "O5's chest faces X2 while the screen is planted.");
            var offset=tee.position-FiveRules.World(s.positions[4],tee.position.y);
            Check(offset.magnitude<.36f&&Vector3.Dot(offset,toX2)>.23f&&Vector3.Dot(tee.up,toX2)>.999f,
                "The T is close to O5's feet with its crossbar on X2's side.");
#endif
            s.positions[0]=s.positions[4]+new Vector2(1.0f,-.8f);
            game.StepPractice(1f/60);actors.Apply();
            Check(!tee.gameObject.activeInHierarchy,"The T clears when the ball handler passes the screen.");
            game.Play=FivePlay.Horns;game.StartPractice();
            s=game.Live;s.phase=2;
            var under=FiveZoneBook.Frame(s.play,s.branch,s.phase);
            s.holder=under.holder;
            for(int i=0;i<5;i++){s.positions[i]=under.offense[i];s.positions[5+i]=under.defense[i];}
            FiveRules.Refresh(s);actors.Apply();
            Check(s.screenActive&&!tee.gameObject.activeInHierarchy,"The off-ball screen is played without a T.");
            CheckRunTargets();
            Debug.Log("FiveWaypointReview passed.");
        }
        finally{EditorSceneManager.CloseScene(scene,true);}
    }

    static void CheckRunTargets()
    {
        for(int branch=0;branch<3;branch++)
        {
            var high=FiveCoach.Create(FivePlay.HighPost,4,branch);
            high.phase=1;
            var catchSpot=FiveZoneBook.Frame(high.play,branch,2).offense[4];
            Check(FiveCoach.RunTarget(high)==catchSpot,"High post points directly to the catch.");
            var cut=FiveCoach.Create(FivePlay.Horns,0,branch);
            cut.phase=1;cut.holder=1;
            var rim=FiveZoneBook.Frame(cut.play,branch,2).offense[0];
            var corner=FiveZoneBook.Frame(cut.play,branch,3).offense[0];
            Check(FiveCoach.RunTarget(cut)==rim,"First cut is straight to the basket.");
            cut.positions[0]=rim;
            FiveRules.Step(cut,1f/60,0);
            Check(FiveCoach.NeedsRunTarget(cut)&&FiveCoach.RunTarget(cut)==corner,"Immediately show the corner on reaching the basket.");
            cut.positions[0]=corner;
            for(int k=0;k<240;k++)
            {
                FiveRules.Step(cut,1f/60,0);
                Check(!FiveCoach.NeedsRunTarget(cut),"Later frames cannot recall a cutter who reached the corner.");
            }
            var screen=FiveCoach.Create(FivePlay.Screen,0,branch);
            screen.phase=2;
            var set=FiveZoneBook.Frame(screen.play,branch,1);
            for(int i=0;i<5;i++){screen.positions[i]=set.offense[i];screen.positions[5+i]=set.defense[i];}
            Vector2 pick=screen.positions[4];
            screen.positions[0]=pick+new Vector2(.95f,.62f);
            for(int k=0;k<300;k++)FiveRules.Step(screen,1f/60,0);
            Check(screen.screenActive&&Vector2.Distance(screen.positions[4],pick)<.1f,"Pausing before the shoulder keeps the screen planted.");
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || COURTX_QUEST
            Check(Vector2.Dot(screen.facing[4],(screen.positions[6]-pick).normalized)>.999f,
                "O5 keeps facing X2 while the guard waits.");
#endif
            Check(Vector2.Distance(screen.positions[6],pick)>.59f&&screen.positions[6].x<pick.x,"X2 stays on the screened side until the guard clears.");
            screen.positions[0]=pick+new Vector2(1.1f,-.65f);
            for(int k=0;k<60;k++)FiveRules.Step(screen,1f/60,0);
            Check(!screen.screenActive&&Vector2.Distance(screen.positions[4],pick)>.7f,"After the guard passes the shoulder, O5 rolls.");
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || COURTX_QUEST
            Check(Vector2.Dot(screen.facing[4],screen.velocities[4].normalized)>.99f,
                "The rolling screener turns with his movement after the guard clears.");
#endif
        }
    }

    static void CheckHud(Camera eye)
    {
        foreach(var size in new[]{new Vector2(1280,720),new Vector2(1024,768),new Vector2(640,400)})
        foreach(bool teaching in new[]{true,false})
        {
            var view=new Rect(Vector2.zero,size);
            var hud=new FiveCourtUI.PracticeLayout(view,teaching);
            Check(hud.MapPanel.xMax<view.center.x && hud.MapPanel.yMax<view.center.y
                && !hud.MapPanel.Overlaps(hud.Header) && !hud.MapPanel.Overlaps(hud.Footer),
                "The fixed court occupies the top-left and leaves the centre clear at "+size);
            Check(Mathf.Abs(hud.MapCourt.width/hud.MapCourt.height-15f/14)<.001f,
                "The half-court retains its aspect ratio.");
            Check(!FiveCourtUI.TryWaypointEdge(eye,hud,eye.transform.TransformPoint(Vector3.forward*3),out _,out _),
                "An unobstructed waypoint in front needs no edge indicator.");
            var rotation=eye.transform.rotation;
            Vector3 ahead=Vector3.ProjectOnPlane(eye.transform.forward,Vector3.up).normalized;
            eye.transform.LookAt(eye.transform.position+ahead+Vector3.up*2);
            Check(!FiveCourtUI.TryWaypointEdge(eye,hud,eye.transform.position+ahead*2+Vector3.down*2,out _,out _),
                "Pitching the camera up does not turn a forward waypoint into a rear arrow.");
            eye.transform.rotation=rotation;
            foreach(float side in new[]{-2f,0,2f})
            {
                var marker=eye.transform.TransformPoint(new Vector3(side,0,-3));
                Check(FiveCourtUI.TryWaypointEdge(eye,hud,marker,out var tag,out var direction)
                    && direction.y>0 && (side==0?Mathf.Abs(direction.x)<.001f:direction.x*side>0)
                    && view.Contains(tag.center) && !tag.Overlaps(hud.MapPanel) && !tag.Overlaps(hud.Header) && !tag.Overlaps(hud.Footer),
                    "An offscreen waypoint keeps a visible and correctly directed tag at "+size);
            }
        }
    }

    static void Check(bool condition,string description)
    {
        if(!condition)throw new InvalidOperationException(description);
    }
}
