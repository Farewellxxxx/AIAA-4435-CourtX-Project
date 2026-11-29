#if COURTX_FIVE_REVIEW
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CourtX;
using UnityEngine;

public sealed partial class FivePlayerPlaytest:MonoBehaviour
{
    FiveCourtGame game;int failures;readonly List<string> checks=new List<string>();
    static readonly string CaptureFolder=System.Environment.GetEnvironmentVariable("COURTX_WAYPOINT_CAPTURE_DIR");
    static string Folder=>CaptureFolder??"E:/study documents/2026 Fall/AIAA 4435 Inter/CourtX/Preview/Playtests/FivePlayer-20261117-Timing";
    RenderTexture hudFrame;
    string pendingHudShot;
    static readonly List<string> runtimeErrors=new List<string>();
    static bool Headless=>SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        Application.logMessageReceived+=(text,trace,type)=>{if(type==LogType.Error||type==LogType.Exception)runtimeErrors.Add(text);};
        var g=FindObjectOfType<FiveCourtGame>();if(g)g.AcceptsInput=false;new GameObject("Five-player QA only").AddComponent<FivePlayerPlaytest>();
    }
    void Check(bool value,string name){checks.Add((value?"PASS ":"FAIL ")+name);if(!value)failures++;}
    IEnumerator Shot(string name)
    {
        if(Headless)yield break;
        yield return new WaitForSecondsRealtime(.2f);yield return new WaitForEndOfFrame();
        var texture=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);texture.Apply();
        File.WriteAllBytes(Path.Combine(Folder,name+".png"),texture.EncodeToPNG());Destroy(texture);
    }

    void OnGUI()
    {
        if(pendingHudShot==null||Event.current.type!=EventType.Repaint)return;
        // Hidden Windows test players have no readable swap chain. Composite the game's
        // normal IMGUI pass over its rendered camera frame in an explicit render target.
        var previous=RenderTexture.active;
        RenderTexture.active=hudFrame;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
        FiveCourtUI.Draw(game);
        GL.PopMatrix();
        var pixels=new Texture2D(hudFrame.width,hudFrame.height,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,pixels.width,pixels.height),0,0);
        pixels.Apply();
        RenderTexture.active=previous;
        File.WriteAllBytes(Path.Combine(Folder,pendingHudShot+".png"),pixels.EncodeToPNG());
        Destroy(pixels);
        pendingHudShot=null;
    }
    IEnumerator CaptureHud(string name)
    {
        yield return null;
        var eye=game.player.eyes;
        eye.targetTexture=hudFrame;
        eye.Render();
        eye.targetTexture=null;
        pendingHudShot=name;
        float deadline=Time.realtimeSinceStartup+4;
        while(pendingHudShot!=null&&Time.realtimeSinceStartup<deadline)yield return null;
        if(pendingHudShot!=null)Debug.LogError("Offscreen HUD repaint timed out: "+name);
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(Folder);Application.runInBackground=true;QualitySettings.vSyncCount=0;
        yield return null;game=FindObjectOfType<FiveCourtGame>();game.AcceptsInput=false;game.SaveFolder=Path.Combine(Folder,"QA-SyntheticSessions");
        while(!Headless&&!UnityEngine.Rendering.SplashScreen.isFinished)yield return null;
        if(!string.IsNullOrEmpty(CaptureFolder))
        {
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX) && !COURTX_QUEST
            var args=System.Environment.GetCommandLineArgs();
            if(args.Contains("-checkScreenPose"))
            {
                game.Play=FivePlay.Screen;game.Role=0;game.StartPractice();
                game.enabled=false;
                game.player.GetComponent<CharacterController>().enabled=false;
                var state=game.Live;
                state.phase=2;
                var set=FiveZoneBook.Frame(state.play,state.branch,1);
                for(int i=0;i<5;i++){state.positions[i]=set.offense[i];state.positions[5+i]=set.defense[i];}
                FiveRules.Refresh(state);
                hudFrame=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
                IEnumerator Observe(string name)
                {
                    game.player.transform.position=FiveRules.World(state.positions[0]);
                    for(int tick=0;tick<60;tick++)game.StepPractice(1f/60);
                    game.Visuals.Apply();
                    game.player.eyes.transform.LookAt(FiveRules.World(state.positions[4],.70f));
                    yield return null;
                    yield return CaptureHud(name);
                }
                yield return Observe("screen-set");
                var tee=game.transform.Find("Set screen");
                var pick=state.positions[4];
                var toX2=FiveRules.World(state.positions[6]-pick).normalized;
                Check(tee.gameObject.activeInHierarchy && Vector3.Dot(game.actors[4].transform.forward,toX2)>.999f
                    && Vector3.Dot(tee.up,toX2)>.999f,"O5 and the T face X2 before the guard clears.");
                state.positions[0]=pick+new Vector2(1.1f,-.65f);
                yield return Observe("screen-roll");
                Check(state.pickReleased&&!tee.gameObject.activeInHierarchy&&Vector2.Distance(pick,state.positions[4])>.7f,
                    "O5 rolls and the T clears after the guard crosses the shoulder.");
                File.WriteAllLines(Path.Combine(Folder,"screen-pose-checks.txt"),checks);
                RenderTexture.ReleaseTemporary(hudFrame);
                Application.Quit(failures+runtimeErrors.Count==0?0:1);
                yield break;
            }
            if(args.Contains("-checkReleaseKeys")||args.Contains("-checkSavedReleaseKey"))
            {
                yield return ReviewReleaseKeys(args.Contains("-checkSavedReleaseKey"));
                yield break;
            }
#endif
            game.Play=FivePlay.HighPost;game.Role=4;game.StartPractice();
            var s=game.Live;s.phase=1;FiveRules.Refresh(s);
            var eye=game.player.eyes;
            Vector3 forward=Vector3.ProjectOnPlane(FiveRules.World(FiveCoach.RunTarget(s))-eye.transform.position,Vector3.up).normalized;
            hudFrame=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
            foreach(int bearing in new[]{0,105,180})
            {
                game.player.transform.rotation=Quaternion.AngleAxis(bearing,Vector3.up)*Quaternion.LookRotation(forward);
                yield return CaptureHud("hud-"+bearing);
            }
            // Hold the camera and simulation still so changes in the marker can be detected.
            game.enabled=false;
            var target=FiveRules.World(FiveCoach.RunTarget(s));
            game.player.GetComponent<CharacterController>().enabled=false;
            game.player.transform.position=target-forward*3f;
            s.positions[s.controlled]=FiveRules.Flat(game.player.transform.position);
            eye.transform.LookAt(target+Vector3.up*.22f);
            game.Visuals.Apply();
            for(int frame=0;frame<8;frame++)
            {
                yield return CaptureHud("light-"+frame);
                yield return new WaitForSecondsRealtime(.4f);
            }
            RenderTexture.ReleaseTemporary(hudFrame);
            Application.Quit(runtimeErrors.Count==0&&!Headless?0:1);
            yield break;
        }
        Check(game.Visuals!=null&&game.indicatorMaterial!=null,"Startup completes with an explicitly included indicator material");
        Check(FindObjectsOfType<TacticalSession>().Length==0,"New scene does not expose legacy four-page UI");
        Check(game.actors.Length==10&&game.actors.All(a=>a!=null)&&game.actors.Distinct().Count()==10,"Scene owns ten distinct character models");
        Check(game.actors.All(a=>a.GetComponentsInChildren<Transform>(true).Count(t=>t.name=="Eye")==2),"All characters have two physical front eyes");
        foreach(var size in Headless?new[]{new Vector2Int(1280,720)}:new[]{new Vector2Int(1280,720),new Vector2Int(1024,576),new Vector2Int(1920,1080)})
        {
            if(!Headless)Screen.SetResolution(size.x,size.y,false);yield return new WaitForSecondsRealtime(.5f);string tag=Headless?"headless":size.x+"x"+size.y;
            game.Play=FivePlay.Screen;game.LoadLesson();game.Board.Seek(1.6f);yield return Shot(tag+"-lesson");
            if(!Headless){Check(Screen.width==size.x&&Screen.height==size.y,tag+": actual rendered resolution");
            var r=FiveCourtUI.CourtPixels;var layout=new FiveCourtUI.BoardLayout(Screen.width,Screen.height);
            Check(r==layout.Court&&r.xMin>FiveCourtUI.HistoryPixels.xMax&&r.xMax<layout.Intent.xMin&&r.yMax<layout.Timeline.yMin
                &&r.width/layout.Scale>630&&Mathf.Abs(r.width/r.height-15f/14)<.001f,tag+": enlarged court renders between the sidebars above the controls");}
            string original=JsonUtility.ToJson(game.Board.Record);float frozen=game.Board.Time;var oldLayout=game.Board.State.Copy();game.Board.PlaceFrame(6,new Vector2(5.5f,10.5f));
            typeof(FiveCourtUI).GetField("selected",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,6);
            typeof(FiveCourtUI).GetField("prior",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,game.Board.Record);
            Check(game.Board.DefenderShiftMask!=0&&(game.Board.DefenderShiftMask&(1<<6))==0,"Live highlight identifies automatic defense shifts at "+tag);
            typeof(FiveCourtUI).GetField("practiceSettings",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
            typeof(FiveCourtUI).GetField("more",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
            yield return Shot(tag+"-paused-layout");
            Check(game.Board.Time==frozen&&!game.Board.Playing&&game.Board.IsFrameStudy,"Paused edit freezes the actual player clock at "+tag);
            Check(Enumerable.Range(5,5).Any(i=>i!=6&&Vector2.Distance(game.Board.State.positions[i],oldLayout.positions[i])>.3f),"Other defenders rearrange immediately without playback at "+tag);
            Check(game.Board.IsBranch,"Editable lesson uses branch state at "+tag);game.Board.Restore();Check(JsonUtility.ToJson(game.Board.Record)==original,"Restore preserves original lesson at "+tag);
            typeof(FiveCourtUI).GetField("practiceSettings",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,false);
            typeof(FiveCourtUI).GetField("more",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,false);
        }
        if(!Headless)Screen.SetResolution(1280,720,false);yield return new WaitForSecondsRealtime(.5f);
        game.History.Clear();
        for(int i=0;i<8;i++)
        {
            var day=System.DateTime.Today.AddDays(i<2?0:i<5?-1:-4);
            var record=new FiveRecording{name=FiveRules.Plays[i%3],created=day.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture)+" 12:00:"+i.ToString("00"),kind="actual"};
            var state=FiveRules.Create((FivePlay)(i%3),FiveDefense.Balanced,i%5,0);record.Add(state,true);state.time=10+i*3;state.success=i%3==0;state.turnover=i%3==1;record.Add(state,true);game.History.Add(record);
        }
        for(int i=0;i<8;i++){game.SelectReplay(i);Check(game.Board.Record.id==game.History[i].id&&game.Board.End==10+i*3,"History selects unique recording "+i);}
        game.ShowPage(0);game.ShowPage(1);Check(game.SelectedReplayIndex==7,"Selected old round survives tab changes in player");
        game.SelectReplay(2);yield return Shot("history-selection");
        foreach(FivePlay play in System.Enum.GetValues(typeof(FivePlay)))
        {game.Play=play;game.LoadLesson();game.Board.Seek(7);yield return Shot("play-"+play);}
        for(int role=0;role<5;role++)
        {
            game.Role=role;game.StartPractice();yield return null;
            Check(game.actors.Count(a=>a.gameObject.activeInHierarchy)==9&&!game.actors[role].gameObject.activeSelf,"Role "+role+": nine NPCs and fixed human identity");
            Check(Vector2.Distance(FiveRules.Flat(game.player.transform.position),game.Live.positions[role])<.01f,"Role "+role+": player spawns at corresponding five-player position");
        }
        game.Role=0;game.Play=FivePlay.Screen;game.StartPractice();yield return Shot("3d-first-person");
        var controller=game.player.GetComponent<CharacterController>();controller.enabled=false;
        game.player.transform.position=FiveRules.World(game.Live.positions[6]+game.Live.facing[6]*1.8f);
        game.player.transform.rotation=Quaternion.LookRotation(FiveRules.World(-game.Live.facing[6]));controller.enabled=true;yield return Shot("3d-eyes");
        game.Play=FivePlay.HighPost;game.StartPractice();for(int i=0;i<5;i++)game.Live.positions[i]=game.Live.targets[i];game.Live.phaseAge=1;
        for(int i=5;i<10;i++){game.Live.positions[i]=new Vector2(i-7,2);game.Live.pinned[i]=true;}
        Check(game.DirectPass(1)&&game.Live.flight!=null,"Single direct-pass action releases immediately in actual player");
        yield return new WaitForSecondsRealtime(.7f);Check(game.Live.holder==1,"Player receives an assisted pass without charge timing");
        game.CallPlay();Check(game.Live.phase==0&&!game.Live.turnover,"Player can call a new sequence");
        game.FinishPractice();yield return Shot("actual-replay");
        Check(game.Page==1&&!game.Practicing&&game.Board.Record.kind=="actual","Actual practice returns to replay entrance");
        var actual=game.History[0];string saved=File.ReadAllText(Path.Combine(game.RecordingFolder,actual.id+".json"));
        game.Board.Seek(.4f);game.Board.PlaceFrame(6,new Vector2(5,8));yield return Shot("actual-replay-paused-layout");
        Check(game.Board.IsBranch&&saved==File.ReadAllText(Path.Combine(game.RecordingFolder,actual.id+".json")),"What-if on real round leaves disk evidence untouched");
        game.LoadHistory();Check(game.History.Any(r=>r.id==actual.id),"Saved round loads through normal history reader");
        foreach(string error in runtimeErrors){failures++;checks.Add("ERROR "+error);}
        checks.Add("Failures: "+failures);checks.Add(Headless?"HEADLESS: native window, screenshots and resolution checks intentionally not run.":"WINDOWED: screenshots and resolution checks run.");checks.Add("Synthetic automated QA sessions, not user performance evidence.");
        File.WriteAllLines(Path.Combine(Folder,"player-checks.txt"),checks);Application.Quit(failures==0?0:1);
    }
}
#endif
