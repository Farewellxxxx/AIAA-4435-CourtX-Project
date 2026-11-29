using System;
using System.IO;
using System.Linq;
using CourtX;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FiveQuestViewReview
{
    static void Check(bool condition,string label)
    {
        if(!condition)throw new InvalidOperationException("Quest view: "+label);
    }
    // The broken atlas rendered missing Chinese characters as solid bright tiles on the dark HUD.
    // At this capture's resolution each glyph is 14–18 px and its strokes are much thinner than a tile.
    static void CheckHudText(Camera eye,Texture2D image,Vector2 center,Vector2 size,string label)
    {
        Vector2 Pixel(Vector2 p)
        {
            var point=eye.WorldToViewportPoint(eye.transform.TransformPoint(new Vector3(p.x,p.y,1.317f)));
            return new Vector2(point.x*image.width,point.y*image.height);
        }
        var min=Pixel(center-size*.5f);
        var max=Pixel(center+size*.5f);
        int left=Mathf.CeilToInt(min.x),bottom=Mathf.CeilToInt(min.y);
        int width=Mathf.FloorToInt(max.x)-left,height=Mathf.FloorToInt(max.y)-bottom;
        var pixels=image.GetPixels(left,bottom,width,height);
        var columnRuns=new int[width];
        int ink=0;
        for(int y=0;y<height;y++)
        {
            int across=0;
            for(int x=0;x<width;x++)
            {
                var c=pixels[y*width+x];
                bool bright=c.r>.70f&&c.g>.70f&&c.b>.50f;
                if(bright)ink++;
                columnRuns[x]=bright?columnRuns[x]+1:0;
                across=columnRuns[x]>=7?across+1:0;
                Check(across<7,label+" contains a solid glyph tile");
            }
        }
        Check(ink>=20,label+" has visible lettering");
    }

    internal static Color32[] Capture(Camera eye,string name,bool checkShooterText=false,int width=1440,int height=1000,
        bool gripLayout=false,bool compareCourt=false)
    {
        var prior=eye.targetTexture;
        var active=RenderTexture.active;
        var output=RenderTexture.GetTemporary(width,height,24);
        var image=new Texture2D(output.width,output.height,TextureFormat.RGB24,false);
        try
        {
            eye.targetTexture=output;
            eye.Render();
            RenderTexture.active=output;
            image.ReadPixels(new Rect(0,0,output.width,output.height),0,0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(ReactiveReview.Folder,name),image.EncodeToPNG());
            if(checkShooterText)
            {
                var role=gripLayout?new Vector2(0,.324f):new Vector2(.33f,.37f);
                var owner=gripLayout?new Vector2(0,-.275f):new Vector2(0,-.23f);
                var cue=gripLayout?new Vector2(0,-.330f):new Vector2(0,-.33f);
                CheckHudText(eye,image,role,new Vector2(.38f,.061f),"role and phase");
                CheckHudText(eye,image,owner,new Vector2(.15f,.034f),"possession");
                CheckHudText(eye,image,cue,new Vector2(.50f,.046f),"pass cue");
            }
            return compareCourt?image.GetPixels32():null;
        }
        finally
        {
            eye.targetTexture=prior;RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(output);UnityEngine.Object.DestroyImmediate(image);
        }
    }
    static Transform VisibleHud(Camera head)=>head.GetComponentsInChildren<MeshFilter>()
        .Single(layer=>layer.sharedMesh&&layer.sharedMesh.name=="Quest HUD map and panels").transform;

    static void CheckGeometry(Camera eye,bool grip)
    {
        var hud=VisibleHud(eye);
        Check(hud.parent==eye.transform&&Mathf.Abs(hud.localPosition.z-1.32f)<.001f,"HUD follows the head at its original depth");
        var ink=hud.GetComponent<MeshFilter>().sharedMesh;
        var vertices=ink.vertices;
        var colors=ink.colors32;
        // Every court line uses the same translucent ink. Recover the actual court size from the built mesh.
        Color32 courtInk=new Color(.65f,.78f,.70f,.85f);
        var lines=vertices.Where((p,i)=>colors[i].Equals(courtInk)).ToArray();
        var bounds=new Bounds(lines[0],Vector3.zero);
        foreach(var p in lines)bounds.Encapsulate(p);
        var center=grip?new Vector3(0,.018f):new Vector3(-.43f,.27f);
        float width=grip?.54f:.32f;
        Check(Vector3.Distance(bounds.center,center)<.003f&&Mathf.Abs(bounds.size.x-width)<.004f
            &&Mathf.Abs(bounds.size.y-width*14/15)<.004f,"court center, width and half-court aspect");
        int playerVertices=colors.Count(c=>c.Equals((Color32)FiveCourtView.MapOffense)||c.Equals((Color32)FiveCourtView.MapDefense));
        Check(playerVertices==10*15,"all ten player discs retained");
        var textLayer=hud.Find("Quest HUD text").GetComponent<MeshFilter>();
        var text=textLayer.sharedMesh;
        Check(text.colors32.Count(c=>c.Equals((Color32)new Color(.07f,.14f,.12f)))==10*4,"all ten jersey numbers retained");
        if(!grip)return;
        var panel=new Bounds(vertices[0],Vector3.zero);
        for(int i=1;i<4;i++)panel.Encapsulate(vertices[i]);
        Check(panel.center.magnitude<.002f&&panel.size.x>width&&panel.size.y>bounds.size.y,"one centered grip backdrop");
        var chars=text.vertices;
        var glyphColors=text.colors32;
        for(int i=0;i<chars.Length;i++)
        {
            var point=hud.InverseTransformPoint(textLayer.transform.TransformPoint(chars[i]));
            Check(Mathf.Abs(point.x)<panel.extents.x&&Mathf.Abs(point.y)<panel.extents.y,"all glyphs fit inside the grip panel");
            if(glyphColors[i].r>80)Check(point.y<bounds.min.y-.008f||point.y>bounds.max.y+.008f,
                "role, possession and cue are clear of the court");
        }
    }

    static void CheckBothEyes(Camera head,bool grip=false)
    {
        // An inscribed circle in a deliberately narrow square view also tests the upper corners.
        // Move the eye independently of the HUD, as binocular rendering does.
        var hud=VisibleHud(head);
        var layers=hud.GetComponentsInChildren<MeshFilter>();
        var viewer=new GameObject("HUD stereo review").AddComponent<Camera>();
        try
        {
            viewer.CopyFrom(head);
            viewer.enabled=false;
            viewer.stereoTargetEye=StereoTargetEyeMask.None;
            viewer.aspect=1f;
            viewer.fieldOfView=82f;
            foreach(int side in new[]{-1,1})
            {
                string eyeName=side<0?"left":"right";
                viewer.transform.SetPositionAndRotation(head.transform.TransformPoint(side*.036f,0,0),head.transform.rotation);
                float radius=0;
                foreach(var layer in layers)
                    foreach(var vertex in layer.sharedMesh.vertices)
                    {
                        var point=viewer.WorldToViewportPoint(layer.transform.TransformPoint(vertex));
                        Check(point.z>0,"HUD in front of "+eyeName+" eye");
                        radius=Mathf.Max(radius,Vector2.Distance(new Vector2(point.x,point.y),new Vector2(.5f,.5f)));
                    }
                Check(layers.Length==2&&radius>0&&radius<.49f,"HUD stays inside the "+eyeName+" lens margin");
                Capture(viewer,(grip?"quest-grip-":"quest-simulated-")+eyeName+".png",false,1024,1024);
                Debug.Log("Quest simulated "+eyeName+" eye HUD radial extent: "+(radius*2).ToString("P1"));
            }
        }
        finally{UnityEngine.Object.DestroyImmediate(viewer.gameObject);}
    }
    public static void Run()
    {
        var scene=EditorSceneManager.OpenScene(FivePlayerAuthoring.Scene,OpenSceneMode.Additive);
        try
        {
            var game=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<FiveCourtGame>(true)).Single();
            game.SaveFolder=Path.Combine(ReactiveReview.Folder,"review-"+Guid.NewGuid().ToString("N"));
            ReactiveReview.InvokeInEditor(game.player,"Awake");
            ReactiveReview.InvokeInEditor(game,"Start");
            var eye=game.player.eyes;
            using var board=new FiveQuestBoard(game,eye);
            board.SetVisible(true);
            Ray RayAt(Vector2 p)
            {
                var hand=eye.transform.TransformPoint(new Vector3(.17f,-.17f,.19f));
                return new Ray(hand,board.WorldPoint(p)-hand);
            }
            void Send(Vector2 p,bool held)=>board.Tick(RayAt(p),true,held,Vector2.zero,false);
            void Click(int x,int y){var p=new Vector2(x,y);Send(p,false);Send(p,true);Send(p,false);}
            Check(board.TryRayDistance(RayAt(new Vector2(600,410)),out var distance)&&distance>1,"hand ray hits the board");
            Capture(eye,"quest-board.png");
            board.SetVisible(false);
            using(var trialBoard=new FiveQuestBoard(game,eye,gripLayout:true))
            {
                trialBoard.SetVisible(true);
                Capture(eye,"quest-grip-board.png");
                var target=trialBoard.WorldPoint(new Vector2(356,36));
                var hand=eye.transform.TransformPoint(new Vector3(.17f,-.17f,.19f));
                var ray=new Ray(hand,target-hand);
                Check(trialBoard.TryRayDistance(ray,out _),"trial board accepts controller ray");
                foreach(bool held in new[]{false,true,false})trialBoard.Tick(ray,true,held,Vector2.zero,false);
                Check(game.Page==2,"trial board enlarged drill tab hit matches the visible button");
                game.ShowPage(0);
            }
            board.SetVisible(true);
            Click(126,190);
            Check(game.Play==FivePlay.Screen,"second tactic selected with controller");
            Click(126,368);
            Check(game.Branch==1,"second tactical branch selected");
            Click(442,730);Check(game.Board.Playing,"ray starts playback");
            game.Board.Tick(.3f);
            Click(442,730);Check(!game.Board.Playing,"ray pauses playback");
            Click(610,689);Check(game.Board.Time>1,"ray seeks on timeline");
            var court=new Rect(322,113,540,504);
            var original=game.Board.State.positions[8];
            var start=FiveCourtView.ScreenPoint(court,original);
            var moved=start+new Vector2(-42,9);
            Send(start,false);Send(start,true);Send(moved,true);Send(moved,false);
            Check(game.Board.IsFrameStudy&&Vector2.Distance(original,game.Board.State.positions[8])>.35f,"paused defender dragged with ray");
            Check(game.Board.DefenderShiftMask!=0,"other defenders rotate after manual drag");
            Click(356,36);Check(game.Page==2,"drill tab opens");
            Click(350,472);Check(game.Practicing&&game.IsDrill,"ray starts a random drill");
            board.SetVisible(false);
            game.StepPractice(.2f);game.FinishPractice();
            Check(game.History.Count==1,"round was saved");
            board.SetVisible(true);Click(501,36);
            Check(game.Page==1&&game.SelectedReplayId==game.History[0].id,"history reopens actual round");
            board.SetVisible(false);
            game.SelectPlay(FivePlay.HighPost);game.StartPractice();
            using var hud=new FiveQuestHud(game,eye);hud.Tick(true);
            Capture(eye,"quest-court.png");
            var s=game.Live.Copy();
            s.controlled=0;
            for(int i=0;i<5;i++)s.positions[i]=new Vector2((i-2)*2,6);
            var origin=FiveRules.World(new Vector2(-.5f,12),1.25f);
            int Hit(Vector3 target,bool rim=true)=>FiveActors.PickRayTarget(new Ray(origin,target-origin),s,rim);
            for(int i=1;i<5;i++)
                Check(Hit(FiveRules.World(s.positions[i],1.22f))==i,"hand ray selects teammate "+i);
            Check(Hit(FiveRules.World(s.positions[0],1.2f))==-1,"own player ignored");
            Check(Hit(origin+Vector3.back)==-1,"no target behind the ray");
            var hoop=FiveRules.World(FiveFlight.Rim,FiveFlight.RimHeight);
            Check(Hit(hoop)==FiveActors.RimTarget&&Hit(hoop,false)!=FiveActors.RimTarget,"rim follows the same release gate");

            // Reproduce the handoff from the tactics panel to the three HUD labels in the Quest capture.
            hud.Tick(false);
            game.FinishPractice();
            game.SelectPlay(FivePlay.Horns);
            game.SelectBranch(2);
            board.SetVisible(true);
            Capture(eye,"quest-shooter-board.png");
            board.SetVisible(false);
            game.StartPractice();
            for(int i=0;i<120;i++)
            {
                game.StepPractice(1f/60);
                hud.Tick(true);
            }
            Check(game.Live.holder==0&&game.Live.controlled==0&&FiveCoach.Cue(game.Live,0).Contains("按 Q 传球"),
                "shooter 01 holds the ball and sees the pass cue");
            Capture(eye,"quest-shooter-cue.png",true);
            CheckGeometry(eye,false);
            CheckBothEyes(eye);
            hud.Tick(false);
            var courtPixels=Capture(eye,"quest-court-without-hud.png",compareCourt:true);
            using(var trialHud=new FiveQuestHud(game,eye,gripLayout:true))
            {
                trialHud.Tick(true);
                CheckGeometry(eye,true);
                Capture(eye,"quest-grip-held.png",true,gripLayout:true);
                CheckBothEyes(eye,true);
                trialHud.Tick(false);
                Check(!eye.GetComponentsInChildren<MeshFilter>().Any(m=>m.sharedMesh&&m.sharedMesh.name=="Quest HUD map and panels"),
                    "releasing grip hides the entire overlay");
                var released=Capture(eye,"quest-grip-released.png",compareCourt:true);
                // Independent renders can differ by one channel level at a rasterized scene edge.
                bool SamePixel(Color32 a,Color32 b)=>Math.Abs(a.r-b.r)<=2&&Math.Abs(a.g-b.g)<=2&&Math.Abs(a.b-b.b)<=2;
                Check(!released.Where((pixel,i)=>!SamePixel(pixel,courtPixels[i])).Any(),
                    "released view matches the court without a HUD within two channel levels");
            }
            game.FinishPractice();
            board.SetVisible(true);
            Check(game.Page==1&&game.SelectedReplayId==game.LiveRecord.id,"shooter round opens in replay");
            Capture(eye,"quest-shooter-replay.png");
            board.SetVisible(false);
            game.Play=FivePlay.HighPost;game.Role=4;game.StartPractice();
            game.Live.phase=1;FiveRules.Refresh(game.Live);
            Vector2 goal=FiveCoach.RunTarget(game.Live);
            game.Live.positions[4]=goal+Vector2.up*3f;
            game.player.transform.position=FiveRules.World(game.Live.positions[4]);
            eye.transform.rotation=Quaternion.LookRotation(FiveRules.World(Vector2.up));
            game.Visuals.Apply();
            hud.SetLayout(true);hud.Tick(false);
            hud.UpdateArrow(false);
            var bare=Capture(eye,"quest-behind-reference.png",compareCourt:true);
            hud.UpdateArrow(true);
            var marked=Capture(eye,"quest-behind-arrow.png",compareCourt:true);
            var lower=eye.WorldToViewportPoint(eye.transform.TransformPoint(new Vector3(0,-.51f,1.32f)));
            int cx=Mathf.RoundToInt(lower.x*1440),cy=Mathf.RoundToInt(lower.y*1000),mint=0,dark=0;
            for(int y=cy-40;y<=cy+40;y++)for(int x=cx-40;x<=cx+40;x++)
            {
                int pixel=y*1440+x;var color=marked[pixel];
                if(Math.Abs(color.g-bare[pixel].g)<12)continue;
                if(color.g>color.r+20&&color.g>color.b&&color.g>140)mint++;
                if(color.g<90&&color.r<90&&color.b<90)dark++;
            }
            Check(mint>25&&dark>15,"rear waypoint arrow renders mint fill and dark outline without holding grip");
            Debug.Log("QUEST VIEW PASSED: board ray in both modes, tactic and branch selection, playback, timeline, drag and help defense, random drill, replay, classic and held/released grip HUD geometry, glyphs, binocular margins and rendering, hand aim and rim gating");
        }
        finally{EditorSceneManager.CloseScene(scene,true);}
    }
}
