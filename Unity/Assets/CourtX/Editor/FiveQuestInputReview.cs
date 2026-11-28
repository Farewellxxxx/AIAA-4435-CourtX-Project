#if COURTX_QUEST && UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CourtX;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

// Run in the Quest staging editor with -executeMethod FiveQuestInputReview.Run.
public static class FiveQuestInputReview
{
    const string HandLayout = "CourtXReviewRightController";
    const float Dt = .02f;

    static void Check(bool valid, string description)
    {
        if (!valid) throw new InvalidOperationException("Quest input review: " + description);
    }

    static void Invoke(MonoBehaviour component, string method, params object[] arguments)
    {
        component.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(component, arguments);
    }

    // Write through the device's actual packed state including its bit-sized buttons.
    static void Set<T>(InputControl<T> control, T value) where T : struct
    {
        using (StateEvent.From(control.device, out var stateEvent))
        {
            control.WriteValueIntoEvent(value, stateEvent);
            InputState.Change(control.device, stateEvent);
        }
    }

    public static void Run() => RunFixture(false);
    public static void RunDrills() => RunFixture(true);

    static void RunFixture(bool drills)
    {
        InputSystem.RegisterLayout(@"{
            ""name"": ""CourtXReviewRightController"", ""extend"": ""XRController"",
            ""controls"": [
                {""name"":""pointer"",""layout"":""Pose""},
                {""name"":""trigger"",""layout"":""Axis""},
                {""name"":""grip"",""layout"":""Axis""},
                {""name"":""primaryButton"",""layout"":""Button""},
                {""name"":""secondaryButton"",""layout"":""Button""},
                {""name"":""thumbstick"",""layout"":""Vector2""}
            ]}");
        var head = InputSystem.AddDevice<XRHMD>();
        var hand = InputSystem.AddDevice(HandLayout);
        InputSystem.SetDeviceUsage(hand, UnityEngine.InputSystem.CommonUsages.RightHand);
        var scene = EditorSceneManager.OpenScene(FivePlayerAuthoring.Scene, OpenSceneMode.Additive);
        try
        {
            var game = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<FiveCourtGame>()).Single();
            game.SaveFolder = Path.Combine(Path.GetTempPath(), "CourtX-input-review-" + Guid.NewGuid().ToString("N"));
            const int tracked = (int)(InputTrackingState.Position | InputTrackingState.Rotation);
            var seat = new Vector3(.4f, 1.12f, -.2f);
            Set(head.isTracked, 1f);
            Set(head.trackingState, tracked);
            Set(head.centerEyePosition, seat);
            Set(head.centerEyeRotation, Quaternion.Euler(0, 27, 0));

            var aimTracked = hand.GetChildControl<ButtonControl>("pointer/isTracked");
            var aimRotation = hand.GetChildControl<QuaternionControl>("pointer/rotation");
            var trigger = hand.GetChildControl<AxisControl>("trigger");
            var grip = hand.GetChildControl<AxisControl>("grip");
            var buttonB = hand.GetChildControl<ButtonControl>("secondaryButton");
            var stick = hand.GetChildControl<Vector2Control>("thumbstick");
            Set(aimTracked, 1f);
            Set(hand.GetChildControl<IntegerControl>("pointer/trackingState"), tracked);
            Set(hand.GetChildControl<Vector3Control>("pointer/position"), seat + new Vector3(.25f, -.25f, .30f));
            Set(aimRotation, Quaternion.identity);
            Set(hand.GetChildControl<QuaternionControl>("deviceRotation"), Quaternion.Euler(0, 135, 0));

            Invoke(game.player, "Awake");
            Invoke(game, "Start");
            var rig = game.GetComponent<FiveQuestRig>();
            Invoke(rig, "OnApplicationFocus", true);
            rig.Tick(Dt);
            Check(rig.CanPoint, "a tracked right OpenXR aim pose enables pointing");
            var eye = game.player.eyes;
            var origin = eye.transform.parent;
            Check(eye.stereoTargetEye == StereoTargetEyeMask.Both, "scene camera targets both eyes");
            Check(Vector3.Angle(rig.AimRay.direction, origin.forward) < .1f, "ray follows aim, independently of grip rotation");
            if (drills)
            {
                CheckDrills(game, rig, hand);
                return;
            }
            var hud = eye.transform.Find("Quest practice HUD").gameObject;
#if COURTX_QUEST_GRIP
            CheckGrip(game, rig, grip, hud);
#else
            game.StartPractice();
            rig.Tick(Dt);
            Check(hud.activeInHierarchy, "the regular Quest HUD is visible at rest");
#endif
            CheckTravel(game, rig, stick, hand.GetChildControl<ButtonControl>("primaryButton"));

            Set(trigger, 1f);
            rig.Tick(Dt);
            game.Role = 0;
            game.StartPractice();
            rig.Tick(Dt);
            var spawn = game.player.transform.position;
            Check(Vector3.Distance(eye.transform.position, spawn + Vector3.up * 1.68f) < .03f, "seated head starts over controlled player");
            var expectedHeading = (FiveFlight.Rim - game.Live.positions[0]).normalized;
            Check(Vector2.Dot(rig.Heading, expectedHeading) > .999f, "spawn faces the rim");
            Set(head.centerEyePosition, seat + Vector3.right * .12f);
            Set(head.centerEyeRotation, Quaternion.Euler(0, 97, 0));
            rig.Tick(Dt);
            Check(Mathf.Abs((eye.transform.position - spawn - Vector3.up * 1.68f).magnitude - .12f) < .02f,
                "physical seated lean survives the spawn calibration");
            Check(Mathf.Abs(Vector2.Angle(expectedHeading, rig.Heading) - 70f) < .3f, "physical head yaw turns view");
            var headForward = eye.transform.forward;
            Set(grip, 1f);
            Set(stick, Vector2.up);
            for (int i = 0; i < 20; i++) rig.Tick(Dt);
            var travel = game.player.transform.position - spawn;
            travel.y = 0;
            Check(travel.magnitude > .12f && Vector3.Dot(travel.normalized, headForward) > .95f,
                "right stick travels along horizontal head direction while grip is held");
            Check(hud.activeInHierarchy, "the HUD stays visible while running with grip held");
            var midRun = game.player.transform.position;
            Set(head.centerEyeRotation, Quaternion.Euler(0, 7, 0));
            for (int i = 0; i < 5; i++) rig.Tick(Dt);
            travel = game.player.transform.position - midRun;
            travel.y = 0;
            Check(travel.magnitude > .08f && Vector3.Dot(travel.normalized, headForward) > .95f,
                "swivelling to watch the defense while the stick stays forward preserves run direction");
            Set(stick, Vector2.zero);
            for (int i = 0; i < 12; i++) rig.Tick(Dt);
            midRun = game.player.transform.position;
            Set(stick, Vector2.up);
            for (int i = 0; i < 12; i++) rig.Tick(Dt);
            travel = game.player.transform.position - midRun;
            travel.y = 0;
            Check(travel.magnitude > .06f && Vector3.Dot(travel.normalized, eye.transform.forward) > .95f,
                "a new stick excursion adopts the new head direction");
            Set(stick, Vector2.zero);
            for (int i = 0; i < 12; i++) rig.Tick(Dt);

            var target = FiveRules.World(game.Live.positions[1], 1.15f);
            var direction = origin.InverseTransformDirection(target - rig.AimRay.origin);
            Set(aimRotation, Quaternion.LookRotation(direction));
            rig.Tick(Dt);
            Check(game.Target == 1 && game.Live.flight == null, "trigger held across start cannot pass");
            Set(trigger, 0f);
            rig.Tick(Dt);
            Check(game.Live.flight == null, "grip alone cannot release the ball");
            Set(buttonB, 1f);
            rig.Tick(Dt);
            Check(game.HasPausedPractice, "right B pauses the round");
            Check(!hud.activeInHierarchy, "the menu hides the practice HUD while grip is held");
            Set(buttonB, 0f);
            Set(trigger, 1f);
            game.ResumePractice();
            rig.Tick(Dt);
            Check(game.Practicing && game.Live.flight == null, "resume consumes a held trigger");
            Set(aimTracked, 0f);
            rig.Tick(Dt);
            Check(game.HasPausedPractice && !rig.CanPoint, "loss of right tracking pauses the active round");
            Set(aimTracked, 1f);
            rig.Tick(Dt);
            game.ResumePractice();
            rig.Tick(Dt);
            Check(rig.CanPoint && game.Live.flight == null, "reconnect cannot fire the held trigger");
#if COURTX_QUEST_GRIP
            Check(!hud.activeInHierarchy, "reconnect consumes a held grip");
#endif
            Set(grip, 0f);
            Set(trigger, 0f);
            rig.Tick(Dt);
            Set(grip, 1f);
            Set(trigger, 1f);
            rig.Tick(Dt);
            Check(game.Live.flight?.to == 1 && hud.activeInHierarchy,
                "simultaneous fresh grip and trigger show the HUD and pass to the pointed teammate");
            Debug.Log("QUEST INPUT PASS: stereo spawn, seated lean and yaw, independent aim, right-stick travel, B, trigger gates and tracked reconnect.");
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
            InputSystem.RemoveDevice(hand);
            InputSystem.RemoveDevice(head);
            InputSystem.RemoveLayout(HandLayout);
        }
    }

#if COURTX_QUEST_GRIP
    static void CheckGrip(FiveCourtGame game, FiveQuestRig rig, AxisControl grip, GameObject hud)
    {
        Set(grip, 1f);
        rig.Tick(Dt);
        Check(!game.Practicing && !hud.activeInHierarchy, "grip on the board does not start a round or show the HUD");
        game.StartPractice();
        rig.Tick(Dt);
        Check(!hud.activeInHierarchy, "a grip held across court entry must be released before showing the HUD");
        Set(grip, 0f);
        rig.Tick(Dt);
        Check(!hud.activeInHierarchy, "the trial HUD is hidden at rest");
        Set(grip, 1f);
        rig.Tick(Dt);
        Check(hud.activeInHierarchy, "a fresh grip shows the trial HUD");
        Set(grip, .45f);
        rig.Tick(Dt);
        Check(hud.activeInHierarchy, "a partial relaxation during a squeeze keeps the HUD visible");
        Set(grip, 0f);
        rig.Tick(Dt);
        Check(!hud.activeInHierarchy, "releasing grip immediately hides the trial HUD");
        Set(grip, 1f);
        rig.Tick(Dt);
        Invoke(rig, "OnApplicationFocus", false);
        Check(!hud.activeInHierarchy, "loss of focus hides the HUD before another game tick");
        Invoke(rig, "OnApplicationFocus", true);
        rig.Tick(Dt);
        Check(!hud.activeInHierarchy, "returning to focus with grip held cannot reopen the HUD");
        Set(grip, 0f);
        rig.Tick(Dt);
        Debug.Log("QUEST GRIP INPUT PASS: board, court entry, squeeze, hold, release and focus.");
    }
#endif

    static void CheckTravel(FiveCourtGame game, FiveQuestRig rig, Vector2Control stick, ButtonControl buttonA)
    {
        game.Role = 0;
        bool withinLimits = true;
        foreach (int hz in new[] { 60, 72, 90 })
        {
            float dt = 1f / hz;
            Vector2 Position() => FiveRules.Flat(game.player.transform.position);
            void Tick(int frames)
            {
                for (int i = 0; i < frames; i++) rig.Tick(dt);
            }

            Set(stick, Vector2.zero);
            Set(buttonA, 0f);
            game.StartPractice();
            Tick(1);
            var start = Position();
            Set(stick, Vector2.up * .244f); // 10% of travel beyond the dead zone.
            Tick(hz / 6);
            float lightTap = Vector2.Distance(start, Position());
            Set(stick, Vector2.zero);
            Tick(hz / 2);
            float lightStop = Vector2.Distance(start, Position());
            start = Position();
            Set(stick, Vector2.up);
            Tick(hz / 6);
            float fullTap = Vector2.Distance(start, Position());
            Set(stick, Vector2.zero);
            Tick(hz / 2);
            float fullStop = Vector2.Distance(start, Position());
            start = Position();
            Set(stick, Vector2.up);
            Tick(hz);
            float firstSecond = Vector2.Distance(start, Position());
            start = Position();
            Tick(hz / 2);
            float fullSpeed = 2f * Vector2.Distance(start, Position());
            start = Position();
            Set(stick, Vector2.zero);
            Tick(hz / 2);
            float coast = Vector2.Distance(start, Position());
            var stopped = Position();
            Tick(hz / 2);
            Check(Vector2.Distance(stopped, Position()) < .001f, "released stick stays stopped");

            game.StartPractice();
            var mark = FiveCoach.RunTarget(game.Live);
            start = mark + Vector2.right * (mark.x <= 0f ? 5f : -5f);
            Invoke(game, "Teleport", start);
            game.Live.positions[game.Live.controlled] = start;
            Tick(1);
            Check(game.ShowRunTarget, "approach starts outside the waypoint");
            Set(buttonA, 1f);
            Tick(1);
            Set(buttonA, 0f);
            Tick(hz / 6 - 1);
            float assistStart = Vector2.Distance(start, Position());
            Tick(hz / 2 - hz / 6);
            var steady = Position();
            Tick(hz / 2);
            float assistSpeed = 2f * Vector2.Distance(steady, Position());
            for (int i = 0; i < 8 * hz && game.ShowRunTarget; i++) rig.Tick(dt);
            bool arrived = !game.ShowRunTarget;
            var arrival = Position();
            Tick(hz / 2);
            float assistCoast = Vector2.Distance(arrival, Position());
            float inside = FiveCoach.PlayerArrival - Vector2.Distance(Position(), mark);
            Debug.Log($"QUEST TRAVEL {hz}Hz lightTap={lightTap:F4}m lightStop={lightStop:F4}m fullTap={fullTap:F4}m fullStop={fullStop:F4}m firstSecond={firstSecond:F4}m fullSpeed={fullSpeed:F4}m/s coast={coast:F4}m assistStart={assistStart:F4}m assistSpeed={assistSpeed:F4}m/s assistCoast={assistCoast:F4}m insideMark={inside:F4}m");
            withinLimits &= lightTap > .034f && lightTap < .045f && lightStop < .05f &&
                fullTap > .070f && fullTap < .083f && fullStop < .10f &&
                firstSecond > 2.04f && firstSecond < 2.09f &&
                Mathf.Abs(fullSpeed - 2.75f) < .025f && coast < .17f &&
                assistStart > .070f && assistStart < .083f && Mathf.Abs(assistSpeed - 1.5f) < .025f &&
                arrived && assistCoast < .045f && inside >= 0f && inside < .06f;
        }
        Check(withinLimits, "Quest stick precision, acceleration, speed, braking and assisted arrival at 60/72/90 Hz");
    }

    static void CheckDrills(FiveCourtGame game, FiveQuestRig rig, UnityEngine.InputSystem.InputDevice hand)
    {
        const float step = 1f/60;
        var buttonA = hand.GetChildControl<ButtonControl>("primaryButton");
        var trigger = hand.GetChildControl<AxisControl>("trigger");
        var grip = hand.GetChildControl<AxisControl>("grip");
        var rotation = hand.GetChildControl<QuaternionControl>("pointer/rotation");
        var origin = game.player.eyes.transform.parent;
        var hud = game.player.eyes.transform.Find("Quest practice HUD").gameObject;
        for (int task = 0; task < 9; task++)
        for (int variant = 0; variant < 2; variant++)
        {
            string label = ((FivePlay)(task / 3)) + "/" + (task % 3) + "/" + variant;
            var state = FiveDrill.Create((FivePlay)(task / 3), task % 3, variant != 0);
            Invoke(game, "BeginRound", state);
            Set(trigger, 0f);
            Set(buttonA, 0f);
            Set(grip, 0f);
            rig.Tick(step);
            Set(grip, variant == 1 ? 1f : 0f);
            bool previousPrompt = false;
            for (int frame = 0; frame < 60 * 80 && !game.CanActWithBall && !FiveDrill.IsFinished(state); frame++)
            {
                bool prompt = game.ShowRunTarget;
                Set(buttonA, prompt && !previousPrompt ? 1f : 0f);
                previousPrompt = prompt;
                rig.Tick(step);
                game.StepPractice(step);
                game.Visuals.Apply();
            }
            Check(game.CanActWithBall, label + " A-assisted approach did not reach the decision");
            int choice = state.drill.expectedTarget;
            int target = choice < 0 ? FiveActors.RimTarget : choice;
            var point = choice < 0 ? FiveRules.World(FiveFlight.Rim, FiveFlight.RimHeight)
                : FiveRules.World(state.positions[choice], 1.15f);
            Set(rotation, Quaternion.LookRotation(origin.InverseTransformDirection(point - rig.AimRay.origin)));
            rig.Tick(step);
            Check(game.Target == target, label + " aimed at " + target + ", selected " + game.Target);
#if COURTX_QUEST_GRIP
            Check(hud.activeInHierarchy == (variant == 1), label + " drill decision HUD follows grip");
#else
            Check(hud.activeInHierarchy, label + " regular drill decision HUD stays visible");
#endif
            Set(trigger, 1f);
            rig.Tick(step);
            Check(state.drill.chosenTarget == choice && state.drill.decisionCorrect,
                label + " right trigger did not record the expected decision");
            for (int frame = 0; frame < 60 * 30 && !FiveDrill.IsFinished(state); frame++)
                game.StepPractice(step);
            Check(FiveDrill.IsFinished(state) && !string.IsNullOrEmpty(state.drill.outcome),
                label + " release did not resolve to a drill outcome");
            game.FinishPractice();
            Check(!game.Practicing && game.Page == 2 && game.LiveRecord.id == game.SelectedReplayId,
                label + " did not reach the saved result screen");
            Debug.Log("QUEST DRILL CASE " + label + " target=" + target + " outcome=" + state.drill.outcome);
        }
        Debug.Log("QUEST DRILLS PASS: 9 plays/branches x 2 defenses through tracked right aim, A and trigger.");
    }
}
#endif
