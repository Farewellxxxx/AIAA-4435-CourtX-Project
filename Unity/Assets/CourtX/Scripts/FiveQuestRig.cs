#if COURTX_QUEST
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.XR;

namespace CourtX
{
    public sealed class FiveQuestRig : MonoBehaviour
    {
        const InputTrackingState PoseFlags = InputTrackingState.Position | InputTrackingState.Rotation;
        const float StickDeadZone = .16f;
        public const string HudPreference = "CourtX.Quest.HoldHud";

        FiveCourtGame game;
        Camera eye;
        Transform origin;
        Vector3 seatedEye;
        FiveQuestBoard board;
        FiveQuestHud hud;
        LineRenderer beam;
        Transform tip;
        MeshRenderer marker;
        Material boardPointerInk;
        XRHMD head;
        XRController hand;
        ButtonControl aimTracked, buttonA, buttonB;
        IntegerControl aimState;
        Vector3Control aimPosition;
        QuaternionControl aimRotation;
        AxisControl trigger, grip;
        Vector2Control thumbstick;
        Pose localAim;
        bool alignHead = true, headTracked, focused, suspended, trackingInterrupted;
        bool previousPractice, stickReady, movingStick;
        int previousPage = -1;
        ButtonGate select, assist, back, hudGrip;
        Vector3 motionForward;

        public bool CanPoint { get; private set; }
        public Ray AimRay => new Ray(origin.TransformPoint(localAim.position),
            origin.TransformDirection(localAim.rotation * Vector3.forward));
        public Vector2 Heading => FiveRules.Flat(HorizontalForward(eye.transform.rotation));

        // A load, pause, or reconnect can start halfway through a physical press.
        // Require a real release sample before sending an edge into the new context.
        struct ButtonGate
        {
            bool armed;
            public bool Held { get; private set; }
            public bool Read(float value)
            {
                if (value <= .25f) { armed = true; Held = false; }
                if (!armed || Held || value < .60f) return false;
                Held = true;
                return true;
            }
        }

        public void Initialize(FiveCourtGame owner)
        {
            game = owner;
            eye = game.player.eyes;
            seatedEye = eye.transform.localPosition;
            origin = new GameObject("Seated tracking origin").transform;
            origin.SetParent(game.player.transform, false);
            eye.transform.SetParent(origin, false);
            eye.stereoTargetEye = StereoTargetEyeMask.Both;
            XRDevice.DisableAutoXRCameraTracking(eye, true);
            focused = Application.isFocused;
            TrackDevices();
            ReadPoses();
            bool hold = PlayerPrefs.GetInt(HudPreference, 0) == 1;
            board = new FiveQuestBoard(game, eye, hold);
            hud = new FiveQuestHud(game, eye, hold);
            board.HudModeChanged += ChangeHudMode;
            board.LayoutEditRequested += hud.BeginLayoutEdit;
            CreatePointer();
            InputSystem.onAfterUpdate += LateTracking;
        }

        void ChangeHudMode(bool hold)
        {
            hud.SetLayout(hold);
            hudGrip = default;
            PlayerPrefs.SetInt(HudPreference, hold ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void OnRoundStarted()
        {
            alignHead = true;
            ResetControls();
            ReadPoses();
        }

        void TrackDevices()
        {
            var currentHead = InputSystem.GetDevice<XRHMD>();
            var currentHand = XRController.rightHand;
            if (currentHead != head)
            {
                trackingInterrupted |= CanPoint;
                head = currentHead;
                alignHead = true;
                ResetControls();
            }
            if (currentHand == hand) return;
            trackingInterrupted |= CanPoint;
            hand = currentHand;
            ResetControls();
            // Both Touch and Touch Plus expose these children of OpenXR /input/aim/pose.
            aimTracked = hand?.TryGetChildControl<ButtonControl>("pointer/isTracked");
            aimState = hand?.TryGetChildControl<IntegerControl>("pointer/trackingState");
            aimPosition = hand?.TryGetChildControl<Vector3Control>("pointer/position");
            aimRotation = hand?.TryGetChildControl<QuaternionControl>("pointer/rotation");
            trigger = hand?.TryGetChildControl<AxisControl>("trigger");
            grip = hand?.TryGetChildControl<AxisControl>("grip");
            buttonA = hand?.TryGetChildControl<ButtonControl>("primaryButton");
            buttonB = hand?.TryGetChildControl<ButtonControl>("secondaryButton");
            thumbstick = hand?.TryGetChildControl<Vector2Control>("thumbstick");
        }

        static Vector3 HorizontalForward(Quaternion rotation)
        {
            var forward = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up);
            if (forward.sqrMagnitude < .0001f) forward = Vector3.Cross(rotation * Vector3.right, Vector3.up);
            return forward.normalized;
        }

        void ReadPoses()
        {
            headTracked = head != null && head.added && head.isTracked.isPressed &&
                ((InputTrackingState)head.trackingState.ReadValue() & PoseFlags) == PoseFlags;
            if (headTracked)
            {
                var position = head.centerEyePosition.ReadValue();
                var rotation = head.centerEyeRotation.ReadValue();
                if (alignHead)
                {
                    // Works for both local and floor tracking origins. Physical lean and pitch
                    // are preserved after this one-time seated spawn alignment.
                    origin.localRotation = Quaternion.Inverse(Quaternion.LookRotation(HorizontalForward(rotation)));
                    origin.localPosition = seatedEye - origin.localRotation * position;
                    alignHead = false;
                }
                eye.transform.SetLocalPositionAndRotation(position, rotation);
            }
            bool usable = focused && !suspended && headTracked && hand != null && hand.added &&
                aimTracked != null && aimTracked.isPressed && aimState != null &&
                ((InputTrackingState)aimState.ReadValue() & PoseFlags) == PoseFlags &&
                aimPosition != null && aimRotation != null;
            trackingInterrupted |= CanPoint && !usable;
            CanPoint = usable;
            if (CanPoint) localAim = new Pose(aimPosition.ReadValue(), aimRotation.ReadValue());
        }

        void LateTracking()
        {
            if (InputState.currentUpdateType != InputUpdateType.BeforeRender || !isActiveAndEnabled) return;
            // Refresh the stereo eye and laser with the render-time samples. All button edges
            // and simulation mutations belong to the normal game tick.
            ReadPoses();
            UpdatePointer();
        }

        void ResetControls()
        {
            select = default;
            assist = default;
            back = default;
            hudGrip = default;
            hud?.CancelLayoutPress();
            hud?.Tick(false);
            if (game) game.ResetQuestVelocity();
            stickReady = false;
            movingStick = false;
        }

        void CheckContext()
        {
            if (previousPractice == game.Practicing && previousPage == game.Page) return;
            ResetControls();
            previousPractice = game.Practicing;
            previousPage = game.Page;
        }

        public void Tick(float dt)
        {
            TrackDevices();
            ReadPoses();
            CheckContext();

            bool canInteract = CanPoint && !trackingInterrupted && game.AcceptsInput && trigger != null && thumbstick != null &&
                buttonA != null && buttonB != null;
            trackingInterrupted = false;
            if (!canInteract)
            {
                ResetControls();
                if (game.Practicing && game.AcceptsInput) game.PausePractice();
            }
            board.SetVisible(!game.Practicing && !hud.EditingLayout && headTracked);
            bool selectDown = false, assistDown = false, backDown = false;
            var stick = Vector2.zero;
            if (canInteract)
            {
                selectDown = select.Read(trigger.ReadValue());
                assistDown = assist.Read(buttonA.ReadValue());
                backDown = back.Read(buttonB.ReadValue());
                if (board.GripLayout && game.Practicing && grip != null) hudGrip.Read(grip.ReadValue());
                var raw = Vector2.ClampMagnitude(thumbstick.ReadValue(), 1f);
                if (raw.magnitude <= StickDeadZone) stickReady = true;
                if (stickReady)
                    stick = raw.normalized * Mathf.InverseLerp(StickDeadZone, 1f, raw.magnitude);
            }
            bool wasEditing = hud.EditingLayout;
            if (game.Practicing && canInteract)
            {
                if (backDown) game.PausePractice();
                else
                {
                    // Swivelling to watch the defense should not steer an ongoing run.
                    // Push again from neutral to take a fresh heading from the headset.
                    bool pushed = stick.sqrMagnitude > 0f;
                    if (pushed && !movingStick) motionForward = HorizontalForward(eye.transform.rotation);
                    movingStick = pushed;
                    var right = Vector3.Cross(Vector3.up, motionForward);
                    var desired = right * stick.x + motionForward * stick.y;
                    game.DriveQuest(new Vector2(desired.x, desired.z), dt, assistDown);
                    if (selectDown && game.Target >= 0) game.ReleaseAt(game.Target);
                }
            }
            else if (hud.EditingLayout)
                hud.EditLayout(AimRay, canInteract, selectDown, select.Held, backDown);
            else if (!game.Practicing)
                board.Tick(AimRay, canInteract, select.Held, stick, backDown);

            if (wasEditing != hud.EditingLayout)
            {
                // A held hand control must be released before it can act in the next menu.
                select = default;
                back = default;
                if (canInteract)
                {
                    select.Read(trigger.ReadValue());
                    back.Read(buttonB.ReadValue());
                }
            }
            CheckContext();
            board.SetVisible(!game.Practicing && !hud.EditingLayout && headTracked);
            bool onCourt = game.Practicing && headTracked;
            hud.Tick(hud.EditingLayout && headTracked || onCourt && (!board.GripLayout || hudGrip.Held));
            hud.UpdateArrow(onCourt);
            UpdatePointer();
        }

        void CreatePointer()
        {
            var obj = new GameObject("Right Touch aim ray");
            obj.transform.SetParent(transform, false);
            beam = obj.AddComponent<LineRenderer>();
            beam.positionCount = 2;
            beam.useWorldSpace = true;
            beam.startWidth = .006f;
            beam.endWidth = .008f;
            beam.sharedMaterial = game.indicatorMaterial;
            beam.shadowCastingMode = ShadowCastingMode.Off;
            beam.receiveShadows = false;
            tip = new GameObject("Aim point").transform;
            tip.SetParent(obj.transform, false);
            tip.gameObject.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            marker = tip.gameObject.AddComponent<MeshRenderer>();
            marker.sharedMaterial = game.indicatorMaterial;
            marker.shadowCastingMode = ShadowCastingMode.Off;
            marker.receiveShadows = false;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_Color", new Color(.57f, .95f, .86f));
            beam.SetPropertyBlock(tint);
            marker.SetPropertyBlock(tint);
            // The board draws over court geometry. Draw the controller laser over the
            // board in menu mode, and depth-test it normally against players in practice.
            boardPointerInk = new Material(Resources.Load<Shader>("FiveQuestPanel"));
            boardPointerInk.SetInt("_ZTest", (int)CompareFunction.Always);
            boardPointerInk.renderQueue = 3850;
            obj.SetActive(false);
        }

        void UpdatePointer()
        {
            bool visible = CanPoint && game.AcceptsInput;
            beam.gameObject.SetActive(visible);
            if (!visible) return;
            int queue = hud.EditingLayout ? 3903 : 3850;
            if (boardPointerInk.renderQueue != queue) boardPointerInk.renderQueue = queue;
            var ink = game.Practicing ? game.indicatorMaterial : boardPointerInk;
            if (beam.sharedMaterial != ink) beam.sharedMaterial = marker.sharedMaterial = ink;
            var ray = AimRay;
            float distance = game.Practicing ? 4f : 2f;
            if (hud.EditingLayout && hud.ProjectLayoutRay(ray, out _, out float layoutDepth))
                distance = Mathf.Max(.03f, layoutDepth - .008f);
            else if (!game.Practicing && board.TryRayDistance(ray, out float panelDepth))
                distance = Mathf.Max(.03f, panelDepth - .008f);
            else if (game.Practicing && game.Target >= 0)
            {
                // Any selectable teammate or the basket uses the same marker in a drill.
                Vector3 target = game.Target == FiveActors.RimTarget
                    ? FiveRules.World(FiveFlight.Rim, FiveFlight.RimHeight)
                    : FiveRules.World(game.Live.positions[game.Target], 1.15f);
                distance = Mathf.Clamp(Vector3.Dot(target - ray.origin, ray.direction), .04f, 22f);
            }
            if (!hud.EditingLayout && ray.direction.y < -.001f && ray.origin.y > .03f)
                distance = Mathf.Min(distance, (.03f - ray.origin.y) / ray.direction.y);
            tip.position = ray.GetPoint(distance);
            tip.localScale = Vector3.one * Mathf.Clamp(distance * .010f, .012f, .075f);
            beam.SetPosition(0, ray.origin);
            beam.SetPosition(1, tip.position);
        }

        void OnApplicationFocus(bool hasFocus)
        {
            focused = hasFocus;
            if (!hasFocus) ResetControls();
        }

        void OnApplicationPause(bool paused)
        {
            suspended = paused;
            if (paused) ResetControls();
        }

        void OnDestroy()
        {
            InputSystem.onAfterUpdate -= LateTracking;
            if (eye) XRDevice.DisableAutoXRCameraTracking(eye, false);
            board?.Dispose();
            hud?.Dispose();
            if (Application.isPlaying) Destroy(boardPointerInk);
            else DestroyImmediate(boardPointerInk);
        }
    }
}
#endif
