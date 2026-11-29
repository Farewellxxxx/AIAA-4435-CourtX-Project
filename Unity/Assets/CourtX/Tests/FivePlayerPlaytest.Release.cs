#if COURTX_FIVE_REVIEW && (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX) && !COURTX_QUEST
using System.Collections;
using System.IO;
using CourtX;
using UnityEngine;

public sealed partial class FivePlayerPlaytest
{
    IEnumerator ReviewReleaseKeys(bool restarted)
    {
        var binding=game.ReleaseInput;
        if(restarted)
        {
            Check(binding.Key==KeyCode.Mouse0,"A newly launched player loaded the saved left mouse binding.");
            PlayerPrefs.DeleteKey(FiveReleaseInput.Preference);
            PlayerPrefs.Save();
        }
        else
        {
            PlayerPrefs.DeleteKey(FiveReleaseInput.Preference);
            binding.Load();
            Check(binding.Key==KeyCode.Q,"A fresh preference defaults to Q.");
            PlayerPrefs.SetInt(FiveReleaseInput.Preference,-37);
            binding.Load();
            Check(binding.Key==KeyCode.Q,"An invalid saved key falls back to Q.");
            hudFrame=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
            game.enabled=false; // Step time and provide input edges explicitly for this fixture.
            game.AcceptsInput=true;
            game.Play=FivePlay.HighPost;
            game.Role=0;
            var candidates=new[]{KeyCode.Q,KeyCode.E,KeyCode.Return,KeyCode.KeypadEnter,KeyCode.Mouse0};
            var target=typeof(FiveCourtGame).GetProperty(nameof(game.Target));
            for(int option=0;option<FiveReleaseInput.Options.Length;option++)
            {
                binding.Select(option);
                foreach(var key in candidates)
                {
                    game.StartPractice();
                    target.SetValue(game,1);
                    bool Matches(KeyCode k)=>k==key;
                    game.HandleReleaseInput(Matches,Matches);
                    Check(game.Live.flight==null,"Starting consumes the opening press: "+key);
                    yield return null;
                    game.HandleReleaseInput(k=>false,k=>false);
                    game.HandleReleaseInput(Matches,Matches);
                    bool active=key==binding.Key||(binding.Key==KeyCode.Return&&key==KeyCode.KeypadEnter);
                    Check(active?game.Live.flight?.to==1:game.Live.flight==null,"Pass mapping: "+binding.Label+" / "+key);
                }
                game.StartPractice();
                game.PausePractice();
                game.ResumePractice();
                target.SetValue(game,FiveActors.RimTarget);
                game.HandleReleaseInput(k=>k==binding.Key,k=>k==binding.Key);
                Check(game.Live.flight==null,"Resuming consumes the opening press: "+binding.Label);
                binding.EnterCourt(Time.frameCount,true);
                yield return null;
                game.HandleReleaseInput(k=>k==binding.Key,k=>false);
                Check(game.Live.flight==null,"Holding through entry does not shoot: "+binding.Label);
                game.HandleReleaseInput(k=>false,k=>false);
                game.HandleReleaseInput(k=>k==binding.Key,k=>k==binding.Key);
                Check(game.Live.flight?.shot==true,"A fresh press shoots: "+binding.Label);
            }
            game.StartPractice();
            target.SetValue(game,1);
            game.player.eyes.transform.LookAt(FiveRules.World(game.Live.positions[1],1.2f));
            yield return CaptureHud("release-crosshair");
            game.PausePractice();
            game.LoadLesson();
            yield return CaptureHud("release-board");
            game.OpenDrill();
            yield return CaptureHud("release-drill");
            RenderTexture.ReleaseTemporary(hudFrame);
        }
        checks.Add("Failures: "+(failures+runtimeErrors.Count));
        File.WriteAllLines(Path.Combine(Folder,restarted?"saved-key-checks.txt":"release-key-checks.txt"),checks);
        Application.Quit(failures+runtimeErrors.Count==0?0:1);
    }
}
#endif
