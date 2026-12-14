using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LeBaoSimulator
{
    public class FirstPersonOperatorController : MonoBehaviour
    {
        public CharacterController Controller;
        public Camera PlayerCamera;

        public Transform HandsPivot;
        public Transform LeftShoulderAnchor;
        public Transform RightShoulderAnchor;
        public Transform LeftHandTransform;
        public Transform RightHandTransform;
        public Transform LeftArmCable;
        public Transform RightArmCable;
        public Transform LeftHoldAnchor;
        public Transform RightHoldAnchor;

        public Renderer[] HandRenderers;
        public Renderer[] CuffRenderers;
        public GameObject HeldPreformTemplate;

        public Transform LeftGreenButtonTarget;
        public Transform RightGreenButtonTarget;

        public float MoveSpeed = 2.85f;
        public float MouseSensitivity = 0.14f;
        public float InteractionRange = 4.0f;
        public float HandExtendSpeed = 16f;
        public float HandRetractSpeed = 13f;
        public float StandingHeight = 1.76f;
        public float CrouchHeight = 1.06f;
        public float StandingEyeHeight = 1.56f;
        public float CrouchEyeHeight = 0.90f;
        public float CrouchSpeedMultiplier = 0.65f;
        public float CrouchTransitionSpeed = 11f;
        public float AimAssistRadius = 0.068f;

        public bool ThermalGlovesEquipped { get; private set; }
        public bool IsCursorUnlocked { get; private set; }
        public bool IsModalPaused { get; private set; }
        public bool IsCrouching { get; private set; }

        public HeldItemKind CurrentHeldKind { get; private set; } = HeldItemKind.None;
        public HandSide ItemHeldByHand { get; private set; } = HandSide.Right;
        public PreformThermalData HeldPreformData { get; private set; }
        public BottleInspectionResult HeldBottleResult { get; private set; }
        public SimulatorInteractable CurrentHoveredInteractable { get; private set; }

        public bool IsLeftHoldingButton => leftLockedButtonSubIndex >= 0;
        public bool IsRightHoldingButton => rightLockedButtonSubIndex >= 0;
        public bool IsLeftHandBusy => IsLeftHoldingButton || (CurrentHeldKind != HeldItemKind.None && ItemHeldByHand == HandSide.Left);
        public bool IsRightHandBusy => IsRightHoldingButton || (CurrentHeldKind != HeldItemKind.None && ItemHeldByHand == HandSide.Right);

        public event Action<SimulatorInteractable, HandSide, bool> OnInteractRequested;
        public event Action<HandSide, int> OnGreenButtonHoldStarted;
        public event Action<HandSide, int> OnGreenButtonHoldEnded;
        public event Action<bool> OnGlovesToggled;
        public event Action OnModeToggleRequested;
        public event Action OnAudioMuteRequested;
        public event Action<int> OnFaultShortcutPressed;
        public event Action OnOverTransferCoolingWarning;
        public event Action OnHandExtendedFeedback;

        private float cameraPitch;
        private float verticalVelocity;
        private float bobTimer;
        private float cameraShakeTimer;
        private float currentEyeHeight = 1.56f;
        private Vector3 handsDefaultLocalPos;
        private Vector3 cameraDefaultLocalPos;
        private Vector3 leftRestLocalPos;
        private Vector3 rightRestLocalPos;
        private Quaternion leftRestLocalRot;
        private Quaternion rightRestLocalRot;

        private bool leftExtending;
        private bool rightExtending;
        private bool leftMouseFreeHold;
        private bool rightMouseFreeHold;
        private float leftPulseTimer;
        private float rightPulseTimer;
        private Vector3 leftWorldReachTarget;
        private Vector3 rightWorldReachTarget;
        private Transform leftLockedTransform;
        private Transform rightLockedTransform;
        private int leftLockedButtonSubIndex = -1;
        private int rightLockedButtonSubIndex = -1;

        private GameObject activeHeldVisual;
        private Material activeHeldPreformMat;
        private bool coolingWarningTriggered;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Start()
        {
            EnsureHandsRigWired();

            if (HandsPivot != null)
            {
                handsDefaultLocalPos = HandsPivot.localPosition;
            }

            if (PlayerCamera != null)
            {
                cameraDefaultLocalPos = PlayerCamera.transform.localPosition;
                StandingEyeHeight = cameraDefaultLocalPos.y > 0.5f ? cameraDefaultLocalPos.y : 1.56f;
                CrouchEyeHeight = Mathf.Min(CrouchEyeHeight, StandingEyeHeight * 0.58f);
                currentEyeHeight = StandingEyeHeight;
                cameraPitch = NormalizeAngle(PlayerCamera.transform.localEulerAngles.x);
            }

            if (Controller != null && Controller.height > 0.5f)
            {
                StandingHeight = Controller.height;
                CrouchHeight = Mathf.Min(CrouchHeight, StandingHeight * 0.62f);
            }

            if (LeftHandTransform != null)
            {
                leftRestLocalPos = LeftHandTransform.localPosition;
                leftRestLocalRot = LeftHandTransform.localRotation;
            }

            if (RightHandTransform != null)
            {
                rightRestLocalPos = RightHandTransform.localPosition;
                rightRestLocalRot = RightHandTransform.localRotation;
            }

            SetCursorUnlocked(false);
            ApplyGloveVisuals();
        }

        public static bool IsMachineControlInteractable(InteractableType type)
        {
            switch (type)
            {
                case InteractableType.OvenKnob:
                case InteractableType.EmergencyStopButton:
                case InteractableType.Bf541Key:
                case InteractableType.PidPanel:
                case InteractableType.PidButton:
                case InteractableType.PressureGauge:
                case InteractableType.PressureRegulator:
                case InteractableType.PpeGloveStation:
                    return true;
                default:
                    return false;
            }
        }

        private void EnsureHandsRigWired()
        {
            if (PlayerCamera == null)
            {
                PlayerCamera = GetComponentInChildren<Camera>() ?? Camera.main;
            }

            if (HandsPivot == null && PlayerCamera != null)
            {
                Transform existingPivot = PlayerCamera.transform.Find("HandsPivot");
                if (existingPivot != null)
                {
                    HandsPivot = existingPivot;
                }
                else
                {
                    GameObject pivotObj = new GameObject("HandsPivot");
                    pivotObj.transform.SetParent(PlayerCamera.transform, false);
                    pivotObj.transform.localPosition = new Vector3(0f, -0.26f, 0.40f);
                    HandsPivot = pivotObj.transform;
                }
            }

            if (HandsPivot == null)
            {
                return;
            }

            if (LeftHandTransform != null && RightHandTransform != null && LeftHoldAnchor != null && RightHoldAnchor != null)
            {
                return;
            }

            Transform existingLeft = HandsPivot.Find("ManoRig_Izq");
            Transform existingRight = HandsPivot.Find("ManoRig_Der");
            if (existingLeft != null && existingRight != null)
            {
                LeftHandTransform = existingLeft;
                RightHandTransform = existingRight;
                LeftShoulderAnchor = LeftShoulderAnchor ?? HandsPivot.Find("Hombro_Izq");
                RightShoulderAnchor = RightShoulderAnchor ?? HandsPivot.Find("Hombro_Der");
                LeftArmCable = LeftArmCable ?? HandsPivot.Find("BrazoExtensible_Izq");
                RightArmCable = RightArmCable ?? HandsPivot.Find("BrazoExtensible_Der");
                LeftHoldAnchor = LeftHoldAnchor ?? existingLeft.Find("HoldAnchor_Izq");
                RightHoldAnchor = RightHoldAnchor ?? existingRight.Find("HoldAnchor_Der");
                return;
            }

            // Legacy scene had static hand meshes without arm rig references: rebuild clean dual-arm rig at runtime
            for (int i = HandsPivot.childCount - 1; i >= 0; i--)
            {
                Destroy(HandsPivot.GetChild(i).gameObject);
            }

            Material skinMat = CreateRuntimeHandMaterial("Mat_Runtime_Mano", new Color(0.86f, 0.67f, 0.55f, 1f), 0.25f, 0f);
            Material sleeveMat = CreateRuntimeHandMaterial("Mat_Runtime_Manga", new Color(0.22f, 0.36f, 0.56f, 1f), 0.25f, 0.1f);
            Material cableMat = CreateRuntimeHandMaterial("Mat_Runtime_Brazo", new Color(0.16f, 0.20f, 0.26f, 1f), 0.45f, 0.4f);

            System.Collections.Generic.List<Renderer> handRendList = new System.Collections.Generic.List<Renderer>();
            System.Collections.Generic.List<Renderer> cuffRendList = new System.Collections.Generic.List<Renderer>();

            BuildRuntimeSingleHand(
                HandsPivot,
                -0.24f,
                "Izq",
                skinMat,
                sleeveMat,
                cableMat,
                handRendList,
                cuffRendList,
                out LeftShoulderAnchor,
                out LeftHandTransform,
                out LeftArmCable,
                out LeftHoldAnchor);

            BuildRuntimeSingleHand(
                HandsPivot,
                0.24f,
                "Der",
                skinMat,
                sleeveMat,
                cableMat,
                handRendList,
                cuffRendList,
                out RightShoulderAnchor,
                out RightHandTransform,
                out RightArmCable,
                out RightHoldAnchor);

            HandRenderers = handRendList.ToArray();
            CuffRenderers = cuffRendList.ToArray();
        }

        private static void BuildRuntimeSingleHand(
            Transform parent,
            float xOffset,
            string side,
            Material handMat,
            Material sleeveMat,
            Material cableMat,
            System.Collections.Generic.List<Renderer> handRenderers,
            System.Collections.Generic.List<Renderer> cuffRenderers,
            out Transform shoulderAnchor,
            out Transform handTransform,
            out Transform cableTransform,
            out Transform holdAnchor)
        {
            GameObject shoulderObj = new GameObject($"Hombro_{side}");
            shoulderObj.transform.SetParent(parent, false);
            shoulderObj.transform.localPosition = new Vector3(xOffset * 1.15f, -0.06f, -0.22f);
            shoulderAnchor = shoulderObj.transform;

            GameObject cableObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cableObj.name = $"BrazoExtensible_{side}";
            Destroy(cableObj.GetComponent<Collider>());
            cableObj.transform.SetParent(parent, false);
            cableObj.GetComponent<Renderer>().sharedMaterial = cableMat;
            cableTransform = cableObj.transform;

            GameObject handRoot = new GameObject($"ManoRig_{side}");
            handRoot.transform.SetParent(parent, false);
            handRoot.transform.localPosition = new Vector3(xOffset, 0f, 0.04f);
            handRoot.transform.localRotation = Quaternion.Euler(10f, xOffset < 0f ? 10f : -10f, 0f);
            handTransform = handRoot.transform;

            GameObject cuff = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cuff.name = $"Manguito_{side}";
            Destroy(cuff.GetComponent<Collider>());
            cuff.transform.SetParent(handRoot.transform, false);
            cuff.transform.localPosition = new Vector3(0f, -0.008f, -0.065f);
            cuff.transform.localScale = new Vector3(0.088f, 0.072f, 0.11f);
            Renderer cr = cuff.GetComponent<Renderer>();
            cr.sharedMaterial = sleeveMat;
            cuffRenderers.Add(cr);

            GameObject palm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            palm.name = $"Palma_{side}";
            Destroy(palm.GetComponent<Collider>());
            palm.transform.SetParent(handRoot.transform, false);
            palm.transform.localPosition = new Vector3(0f, 0f, 0.045f);
            palm.transform.localScale = new Vector3(0.082f, 0.048f, 0.125f);
            Renderer pr = palm.GetComponent<Renderer>();
            pr.sharedMaterial = handMat;
            handRenderers.Add(pr);

            GameObject thumb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            thumb.name = $"Pulgar_{side}";
            Destroy(thumb.GetComponent<Collider>());
            thumb.transform.SetParent(handRoot.transform, false);
            thumb.transform.localPosition = new Vector3(xOffset < 0f ? 0.048f : -0.048f, 0.012f, 0.045f);
            thumb.transform.localScale = new Vector3(0.028f, 0.028f, 0.068f);
            Renderer tr = thumb.GetComponent<Renderer>();
            tr.sharedMaterial = handMat;
            handRenderers.Add(tr);

            GameObject holdObj = new GameObject($"HoldAnchor_{side}");
            holdObj.transform.SetParent(handRoot.transform, false);
            holdObj.transform.localPosition = new Vector3(0f, 0.03f, 0.11f);
            holdAnchor = holdObj.transform;
        }

        private static Material CreateRuntimeHandMaterial(string name, Color color, float smoothness, float metallic)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.name = name;
            if (mat.HasProperty(BaseColorId))
            {
                mat.SetColor(BaseColorId, color);
            }

            if (mat.HasProperty(ColorId))
            {
                mat.SetColor(ColorId, color);
            }

            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", smoothness);
            }

            if (mat.HasProperty("_Metallic"))
            {
                mat.SetFloat("_Metallic", metallic);
            }

            return mat;
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (kb != null)
            {
                if (kb.mKey.wasPressedThisFrame)
                {
                    OnAudioMuteRequested?.Invoke();
                }

                if (!IsModalPaused)
                {
                    if (kb.leftAltKey.wasPressedThisFrame || kb.rightAltKey.wasPressedThisFrame)
                    {
                        SetCursorUnlocked(!IsCursorUnlocked);
                    }

                    if (kb.gKey.wasPressedThisFrame)
                    {
                        ToggleThermalGloves();
                    }

                    if (kb.fKey.wasPressedThisFrame)
                    {
                        OnModeToggleRequested?.Invoke();
                    }

                    if (kb.digit1Key.wasPressedThisFrame)
                    {
                        OnFaultShortcutPressed?.Invoke(1);
                    }
                    else if (kb.digit2Key.wasPressedThisFrame)
                    {
                        OnFaultShortcutPressed?.Invoke(2);
                    }
                    else if (kb.digit3Key.wasPressedThisFrame)
                    {
                        OnFaultShortcutPressed?.Invoke(3);
                    }
                    else if (kb.digit4Key.wasPressedThisFrame)
                    {
                        OnFaultShortcutPressed?.Invoke(4);
                    }
                }
            }

            if (!IsCursorUnlocked && !IsModalPaused)
            {
                HandleMouseLook(mouse);
                UpdateCrouch(kb, Time.deltaTime);
                HandleMovement(kb);
                HandleDualHandInput(kb, mouse);
            }
            else
            {
                ClearHover();
                ReleaseAllHeldButtons();
            }

            UpdateHeldPreformCooling(Time.deltaTime);
            UpdateHandsAnimation(Time.deltaTime);
            UpdateCameraShake(Time.deltaTime);
        }

        private void HandleMouseLook(Mouse mouse)
        {
            if (mouse == null || PlayerCamera == null)
            {
                return;
            }

            Vector2 delta = mouse.delta.ReadValue();
            transform.Rotate(Vector3.up, delta.x * MouseSensitivity, Space.World);
            cameraPitch = Mathf.Clamp(cameraPitch - delta.y * MouseSensitivity, -80f, 80f);
            PlayerCamera.transform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }

        private void UpdateCrouch(Keyboard kb, float dt)
        {
            IsCrouching = kb != null && (kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed);
            float targetHeight = IsCrouching ? CrouchHeight : StandingHeight;
            float targetEyeY = IsCrouching ? CrouchEyeHeight : StandingEyeHeight;

            if (Controller != null)
            {
                float newHeight = Mathf.Lerp(Controller.height, targetHeight, dt * CrouchTransitionSpeed);
                Controller.height = newHeight;
                Controller.center = new Vector3(0f, newHeight * 0.5f, 0f);
            }

            currentEyeHeight = Mathf.Lerp(currentEyeHeight, targetEyeY, dt * CrouchTransitionSpeed);
        }

        private void HandleMovement(Keyboard kb)
        {
            if (Controller == null || kb == null)
            {
                return;
            }

            float horizontal = 0f;
            float vertical = 0f;

            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)
            {
                horizontal -= 1f;
            }

            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed)
            {
                horizontal += 1f;
            }

            if (kb.wKey.isPressed || kb.upArrowKey.isPressed)
            {
                vertical += 1f;
            }

            if (kb.sKey.isPressed || kb.downArrowKey.isPressed)
            {
                vertical -= 1f;
            }

            Vector3 moveDir = transform.right * horizontal + transform.forward * vertical;
            if (moveDir.sqrMagnitude > 1f)
            {
                moveDir.Normalize();
            }

            if (Controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity += Physics.gravity.y * Time.deltaTime;
            float effectiveSpeed = IsCrouching ? MoveSpeed * CrouchSpeedMultiplier : MoveSpeed;
            Controller.Move((moveDir * effectiveSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);

            if (moveDir.sqrMagnitude > 0.05f)
            {
                bobTimer += Time.deltaTime * (IsCrouching ? 5.8f : 8.5f);
            }
        }

        private void HandleDualHandInput(Keyboard kb, Mouse mouse)
        {
            if (PlayerCamera == null)
            {
                return;
            }

            Ray ray = new Ray(PlayerCamera.transform.position, PlayerCamera.transform.forward);
            SimulatorInteractable hitInteractable = DetectBestInteractable(ray, out Vector3 hitPoint, out bool hasRayHit);

            if (hitInteractable != CurrentHoveredInteractable)
            {
                if (CurrentHoveredInteractable != null)
                {
                    CurrentHoveredInteractable.SetHighlighted(false);
                }

                CurrentHoveredInteractable = hitInteractable;
                if (CurrentHoveredInteractable != null)
                {
                    CurrentHoveredInteractable.SetHighlighted(true);
                }
            }

            bool leftDown = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool leftHeld = mouse != null && mouse.leftButton.isPressed;
            bool leftUp = mouse != null && mouse.leftButton.wasReleasedThisFrame;

            bool rightDown = mouse != null && mouse.rightButton.wasPressedThisFrame;
            bool rightHeld = mouse != null && mouse.rightButton.isPressed;
            bool rightUp = mouse != null && mouse.rightButton.wasReleasedThisFrame;

            bool ePressed = kb != null && kb.eKey.wasPressedThisFrame;
            bool rPressed = kb != null && kb.rKey.wasPressedThisFrame;

            if (leftHeld && rightHeld && TryAutoDualBimanualEngage())
            {
                ValidateButtonDistances();
                return;
            }

            Vector3 leftAimPoint = hasRayHit
                ? hitPoint
                : PlayerCamera.transform.position + PlayerCamera.transform.forward * 1.15f - PlayerCamera.transform.right * 0.16f;
            Vector3 rightAimPoint = hasRayHit
                ? hitPoint
                : PlayerCamera.transform.position + PlayerCamera.transform.forward * 1.15f + PlayerCamera.transform.right * 0.16f;

            if (leftDown)
            {
                TriggerArmMouseAction(HandSide.Left, hitInteractable, leftAimPoint);
            }
            else if (leftHeld && leftMouseFreeHold && leftLockedButtonSubIndex < 0)
            {
                leftWorldReachTarget = leftAimPoint;
                leftExtending = true;
            }

            if (rightDown)
            {
                TriggerArmMouseAction(HandSide.Right, hitInteractable, rightAimPoint);
            }
            else if (rightHeld && rightMouseFreeHold && rightLockedButtonSubIndex < 0)
            {
                rightWorldReachTarget = rightAimPoint;
                rightExtending = true;
            }

            if (ePressed && hitInteractable != null && IsMachineControlInteractable(hitInteractable.Type))
            {
                HandSide preferred = !IsLeftHandBusy ? HandSide.Left : HandSide.Right;
                Vector3 switchReach = hasRayHit ? hitPoint : PlayerCamera.transform.position + PlayerCamera.transform.forward * 1.0f;
                StartHandPulse(preferred, switchReach);
                OnInteractRequested?.Invoke(hitInteractable, preferred, false);
            }

            if (rPressed && hitInteractable != null && !IsMachineControlInteractable(hitInteractable.Type))
            {
                HandSide preferred = !IsLeftHandBusy ? HandSide.Left : HandSide.Right;
                Vector3 reach = hasRayHit ? hitPoint : PlayerCamera.transform.position + PlayerCamera.transform.forward * 1.0f;
                StartHandPulse(preferred, reach);
                OnInteractRequested?.Invoke(hitInteractable, preferred, true);
            }

            if (leftUp || !leftHeld)
            {
                leftMouseFreeHold = false;
                ReleaseHandHold(HandSide.Left);
            }

            if (rightUp || !rightHeld)
            {
                rightMouseFreeHold = false;
                ReleaseHandHold(HandSide.Right);
            }

            ValidateButtonDistances();
        }

        private bool TryAutoDualBimanualEngage()
        {
            if (LeftGreenButtonTarget == null || RightGreenButtonTarget == null || PlayerCamera == null)
            {
                return false;
            }

            if (CurrentHeldKind != HeldItemKind.None)
            {
                return false;
            }

            Vector3 panelCenter = (LeftGreenButtonTarget.position + RightGreenButtonTarget.position) * 0.5f;
            float dist = Vector3.Distance(PlayerCamera.transform.position, panelCenter);
            if (dist > InteractionRange)
            {
                return false;
            }

            Vector3 toPanel = (panelCenter - PlayerCamera.transform.position).normalized;
            float alignment = Vector3.Dot(PlayerCamera.transform.forward, toPanel);
            if (alignment < 0.55f)
            {
                return false;
            }

            if (!IsLeftHoldingButton)
            {
                LockHandToGreenButton(HandSide.Left, LeftGreenButtonTarget, 0);
            }

            if (!IsRightHoldingButton)
            {
                LockHandToGreenButton(HandSide.Right, RightGreenButtonTarget, 1);
            }

            return true;
        }

        private void TriggerArmMouseAction(
            HandSide side,
            SimulatorInteractable target,
            Vector3 reachPoint)
        {
            if (target != null && target.Type == InteractableType.BlowStartButton)
            {
                bool isThisHandCarrying = CurrentHeldKind != HeldItemKind.None && ItemHeldByHand == side;
                if (!isThisHandCarrying)
                {
                    LockHandToGreenButton(side, target.transform, target.SubIndex);
                    return;
                }
            }

            if (side == HandSide.Left)
            {
                leftMouseFreeHold = true;
            }
            else
            {
                rightMouseFreeHold = true;
            }

            StartHandPulse(side, reachPoint);

            // Mouse clicks ONLY interact with physical hand targets (never machine ON/OFF switches/panels, which use [E])
            if (target != null && !IsMachineControlInteractable(target.Type))
            {
                OnInteractRequested?.Invoke(target, side, false);
            }
        }

        private void LockHandToGreenButton(HandSide side, Transform buttonTransform, int buttonSubIndex)
        {
            if (side == HandSide.Left)
            {
                leftLockedTransform = buttonTransform;
                leftLockedButtonSubIndex = buttonSubIndex;
                leftExtending = true;
                leftWorldReachTarget = buttonTransform.position;
            }
            else
            {
                rightLockedTransform = buttonTransform;
                rightLockedButtonSubIndex = buttonSubIndex;
                rightExtending = true;
                rightWorldReachTarget = buttonTransform.position;
            }

            OnHandExtendedFeedback?.Invoke();
            OnGreenButtonHoldStarted?.Invoke(side, buttonSubIndex);
        }

        private void StartHandPulse(HandSide side, Vector3 worldPoint)
        {
            if (side == HandSide.Left)
            {
                leftWorldReachTarget = worldPoint;
                leftPulseTimer = 0.34f;
                leftExtending = true;
            }
            else
            {
                rightWorldReachTarget = worldPoint;
                rightPulseTimer = 0.34f;
                rightExtending = true;
            }

            OnHandExtendedFeedback?.Invoke();
        }

        private void ReleaseHandHold(HandSide side)
        {
            if (side == HandSide.Left)
            {
                if (leftLockedButtonSubIndex >= 0)
                {
                    int releasedIdx = leftLockedButtonSubIndex;
                    leftLockedButtonSubIndex = -1;
                    leftLockedTransform = null;
                    leftExtending = false;
                    OnGreenButtonHoldEnded?.Invoke(HandSide.Left, releasedIdx);
                }
                else if (leftPulseTimer <= 0f)
                {
                    leftExtending = false;
                }
            }
            else
            {
                if (rightLockedButtonSubIndex >= 0)
                {
                    int releasedIdx = rightLockedButtonSubIndex;
                    rightLockedButtonSubIndex = -1;
                    rightLockedTransform = null;
                    rightExtending = false;
                    OnGreenButtonHoldEnded?.Invoke(HandSide.Right, releasedIdx);
                }
                else if (rightPulseTimer <= 0f)
                {
                    rightExtending = false;
                }
            }
        }

        private void ReleaseAllHeldButtons()
        {
            ReleaseHandHold(HandSide.Left);
            ReleaseHandHold(HandSide.Right);
        }

        private void ValidateButtonDistances()
        {
            if (PlayerCamera == null)
            {
                return;
            }

            if (leftLockedTransform != null && Vector3.Distance(PlayerCamera.transform.position, leftLockedTransform.position) > InteractionRange + 0.35f)
            {
                ReleaseHandHold(HandSide.Left);
            }

            if (rightLockedTransform != null && Vector3.Distance(PlayerCamera.transform.position, rightLockedTransform.position) > InteractionRange + 0.35f)
            {
                ReleaseHandHold(HandSide.Right);
            }
        }

        private void UpdateHandsAnimation(float dt)
        {
            if (leftPulseTimer > 0f)
            {
                leftPulseTimer -= dt;
                if (leftPulseTimer <= 0f && leftLockedButtonSubIndex < 0 && !leftMouseFreeHold)
                {
                    leftExtending = false;
                }
            }

            if (rightPulseTimer > 0f)
            {
                rightPulseTimer -= dt;
                if (rightPulseTimer <= 0f && rightLockedButtonSubIndex < 0 && !rightMouseFreeHold)
                {
                    rightExtending = false;
                }
            }

            if (HandsPivot != null)
            {
                float bobX = Mathf.Cos(bobTimer * 0.5f) * 0.007f;
                float bobY = Mathf.Sin(bobTimer) * 0.009f;
                HandsPivot.localPosition = Vector3.Lerp(HandsPivot.localPosition, handsDefaultLocalPos + new Vector3(bobX, bobY, 0f), dt * 10f);
            }

            UpdateSingleHandTransform(
                LeftHandTransform,
                LeftShoulderAnchor,
                LeftArmCable,
                leftRestLocalPos,
                leftRestLocalRot,
                leftExtending,
                leftLockedTransform != null ? leftLockedTransform.position : leftWorldReachTarget,
                CurrentHeldKind != HeldItemKind.None && ItemHeldByHand == HandSide.Left,
                dt);

            UpdateSingleHandTransform(
                RightHandTransform,
                RightShoulderAnchor,
                RightArmCable,
                rightRestLocalPos,
                rightRestLocalRot,
                rightExtending,
                rightLockedTransform != null ? rightLockedTransform.position : rightWorldReachTarget,
                CurrentHeldKind != HeldItemKind.None && ItemHeldByHand == HandSide.Right,
                dt);
        }

        private void UpdateSingleHandTransform(
            Transform handTf,
            Transform shoulderTf,
            Transform cableTf,
            Vector3 restLocalPos,
            Quaternion restLocalRot,
            bool extending,
            Vector3 worldTarget,
            bool holdingItem,
            float dt)
        {
            if (handTf == null || handTf.parent == null)
            {
                return;
            }

            Vector3 desiredLocalPos = restLocalPos;
            Quaternion desiredLocalRot = restLocalRot;

            if (extending)
            {
                Vector3 targetInParent = handTf.parent.InverseTransformPoint(worldTarget);
                if (targetInParent.magnitude > 2.4f)
                {
                    targetInParent = targetInParent.normalized * 2.4f;
                }

                desiredLocalPos = targetInParent;
                Vector3 dir = (desiredLocalPos - restLocalPos);
                if (dir.sqrMagnitude > 0.001f)
                {
                    desiredLocalRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                }
            }
            else if (holdingItem)
            {
                desiredLocalPos = restLocalPos + new Vector3(0f, 0.03f, 0.09f);
            }

            float speed = extending ? HandExtendSpeed : HandRetractSpeed;
            handTf.localPosition = Vector3.Lerp(handTf.localPosition, desiredLocalPos, dt * speed);
            handTf.localRotation = Quaternion.Slerp(handTf.localRotation, desiredLocalRot, dt * speed);

            if (cableTf != null && shoulderTf != null)
            {
                Vector3 startWorld = shoulderTf.position;
                Vector3 endWorld = handTf.position;
                Vector3 delta = endWorld - startWorld;
                float len = delta.magnitude;
                cableTf.position = (startWorld + endWorld) * 0.5f;
                if (len > 0.005f)
                {
                    cableTf.rotation = Quaternion.LookRotation(delta.normalized, PlayerCamera != null ? PlayerCamera.transform.up : Vector3.up);
                    cableTf.localScale = new Vector3(0.034f, 0.034f, len);
                }
            }
        }

        private void UpdateHeldPreformCooling(float dt)
        {
            if (CurrentHeldKind != HeldItemKind.HotPreform || HeldPreformData == null)
            {
                return;
            }

            HeldPreformData.TransferElapsedSeconds += dt;
            float coolingRate = 2.6f;
            HeldPreformData.NeckTemp = Mathf.Max(24f, HeldPreformData.NeckTemp - coolingRate * 1.12f * dt);
            HeldPreformData.BodyTemp = Mathf.Max(24f, HeldPreformData.BodyTemp - coolingRate * 0.95f * dt);
            HeldPreformData.BaseTemp = Mathf.Max(24f, HeldPreformData.BaseTemp - coolingRate * 1.05f * dt);

            if (HeldPreformData.TransferElapsedSeconds > 6.0f)
            {
                HeldPreformData.CoolingAsymmetry += dt * 4.5f;
                if (!coolingWarningTriggered)
                {
                    coolingWarningTriggered = true;
                    OnOverTransferCoolingWarning?.Invoke();
                }
            }

            if (activeHeldPreformMat != null)
            {
                float heatFactor = Mathf.Clamp01((HeldPreformData.AverageTemp - 45f) / 80f);
                activeHeldPreformMat.SetColor(EmissionColorId, new Color(0.9f, 0.25f, 0.05f, 1f) * (heatFactor * 0.5f));
            }
        }

        private SimulatorInteractable DetectBestInteractable(Ray ray, out Vector3 hitPoint, out bool hasRayHit)
        {
            float range = Mathf.Max(InteractionRange, 4.0f);
            hitPoint = ray.origin + ray.direction * 1.05f;
            hasRayHit = false;

            // Stage 1: Exact RaycastAll sorted by distance
            RaycastHit[] directHits = Physics.RaycastAll(ray, range, ~0, QueryTriggerInteraction.Collide);
            if (directHits.Length > 0)
            {
                Array.Sort(directHits, (a, b) => a.distance.CompareTo(b.distance));

                float firstOpaqueBlockerDist = range + 1f;
                SimulatorInteractable bestDirect = null;
                Vector3 bestDirectPoint = hitPoint;
                float bestDirectDist = range + 1f;

                for (int i = 0; i < directHits.Length; i++)
                {
                    RaycastHit h = directHits[i];
                    if (h.collider == null || h.collider.transform.IsChildOf(transform))
                    {
                        continue;
                    }

                    if (!hasRayHit && !h.collider.isTrigger)
                    {
                        hasRayHit = true;
                        hitPoint = h.point;
                    }

                    SimulatorInteractable inter = h.collider.GetComponentInParent<SimulatorInteractable>();
                    if (inter == null)
                    {
                        if (!h.collider.isTrigger && h.distance < firstOpaqueBlockerDist)
                        {
                            firstOpaqueBlockerDist = h.distance;
                        }

                        continue;
                    }

                    if (h.distance > firstOpaqueBlockerDist + 0.16f)
                    {
                        break;
                    }

                    // Prefer BlownBottle over MoldStation if both are hit along the same line
                    if (bestDirect == null || (bestDirect.Type == InteractableType.MoldStation && inter.Type == InteractableType.BlownBottle && h.distance <= bestDirectDist + 0.30f))
                    {
                        bestDirect = inter;
                        bestDirectPoint = h.point;
                        bestDirectDist = h.distance;
                    }
                }

                if (bestDirect != null)
                {
                    hasRayHit = true;
                    hitPoint = bestDirectPoint;
                    return bestDirect;
                }
            }

            // Stage 2: Tight aim-assist SphereCast so small knobs, switches, and preforms are easy to aim at
            RaycastHit[] sphereHits = Physics.SphereCastAll(ray, AimAssistRadius, range, ~0, QueryTriggerInteraction.Collide);
            SimulatorInteractable bestAssisted = null;
            Vector3 bestAssistedPoint = hitPoint;
            float bestScore = float.MaxValue;

            for (int i = 0; i < sphereHits.Length; i++)
            {
                RaycastHit h = sphereHits[i];
                if (h.collider == null || h.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                SimulatorInteractable inter = h.collider.GetComponentInParent<SimulatorInteractable>();
                if (inter == null)
                {
                    continue;
                }

                Vector3 targetCenter = h.collider.bounds.center;
                Vector3 toTarget = targetCenter - ray.origin;
                float forwardDist = Vector3.Dot(toTarget, ray.direction);
                if (forwardDist < 0.08f || forwardDist > range)
                {
                    continue;
                }

                Vector3 closestOnRay = ray.origin + ray.direction * forwardDist;
                float perpendicularOffset = Vector3.Distance(targetCenter, closestOnRay);

                // Slight priority boost for small controls and bottles so they snap cleanly
                float priorityBias = 1.0f;
                if (inter.Type == InteractableType.OvenKnob || inter.Type == InteractableType.Bf541Key || inter.Type == InteractableType.BlowStartButton || inter.Type == InteractableType.BlownBottle)
                {
                    priorityBias = 0.72f;
                }

                float score = (perpendicularOffset * priorityBias) + (forwardDist * 0.015f);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestAssisted = inter;
                    bestAssistedPoint = targetCenter;
                }
            }

            if (bestAssisted != null)
            {
                hasRayHit = true;
                hitPoint = bestAssistedPoint;
            }

            return bestAssisted;
        }

        private void UpdateCameraShake(float dt)
        {
            if (PlayerCamera == null)
            {
                return;
            }

            Vector3 baseCamPos = new Vector3(cameraDefaultLocalPos.x, currentEyeHeight, cameraDefaultLocalPos.z);
            if (cameraShakeTimer > 0f)
            {
                cameraShakeTimer -= dt;
                Vector3 offset = UnityEngine.Random.insideUnitSphere * (0.045f * Mathf.Clamp01(cameraShakeTimer * 2f));
                PlayerCamera.transform.localPosition = baseCamPos + offset;
            }
            else
            {
                PlayerCamera.transform.localPosition = Vector3.Lerp(PlayerCamera.transform.localPosition, baseCamPos, dt * 14f);
            }
        }

        public bool CanHandInteractWithHovered(HandSide side)
        {
            if (CurrentHoveredInteractable == null)
            {
                return false;
            }

            if (IsMachineControlInteractable(CurrentHoveredInteractable.Type))
            {
                return false;
            }

            bool handBusy = side == HandSide.Left ? IsLeftHandBusy : IsRightHandBusy;
            if (CurrentHoveredInteractable.Type == InteractableType.BlowStartButton)
            {
                if (side == HandSide.Left && CurrentHoveredInteractable.SubIndex == 0)
                {
                    return !IsLeftHandBusy;
                }

                if (side == HandSide.Right && CurrentHoveredInteractable.SubIndex == 1)
                {
                    return !IsRightHandBusy;
                }

                return !handBusy;
            }

            if (CurrentHoveredInteractable.Type == InteractableType.MoldStation ||
                CurrentHoveredInteractable.Type == InteractableType.ClassificationApprovedBin ||
                CurrentHoveredInteractable.Type == InteractableType.ClassificationScrapBin)
            {
                return true;
            }

            return !handBusy;
        }

        public void TriggerCameraShake(float duration)
        {
            cameraShakeTimer = Mathf.Max(cameraShakeTimer, duration);
        }

        public void SetModalPaused(bool paused)
        {
            IsModalPaused = paused;
            SetCursorUnlocked(paused);
            if (paused)
            {
                ReleaseAllHeldButtons();
            }
        }

        public void SetCursorUnlocked(bool unlocked)
        {
            IsCursorUnlocked = unlocked;
            Cursor.lockState = unlocked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = unlocked;
        }

        public void ToggleThermalGloves()
        {
            ThermalGlovesEquipped = !ThermalGlovesEquipped;
            ApplyGloveVisuals();
            OnGlovesToggled?.Invoke(ThermalGlovesEquipped);
        }

        public void EquipThermalGlovesIfNeeded()
        {
            if (!ThermalGlovesEquipped)
            {
                ToggleThermalGloves();
            }
        }

        public void ForceUnequipGlovesForIncident()
        {
            if (ThermalGlovesEquipped)
            {
                ThermalGlovesEquipped = false;
                ApplyGloveVisuals();
            }
        }

        private void ApplyGloveVisuals()
        {
            Color handColor = ThermalGlovesEquipped
                ? new Color(0.95f, 0.56f, 0.08f, 1f)
                : new Color(0.86f, 0.67f, 0.55f, 1f);

            Color cuffColor = ThermalGlovesEquipped
                ? new Color(0.15f, 0.21f, 0.30f, 1f)
                : new Color(0.22f, 0.36f, 0.56f, 1f);

            ApplyColorToRenderers(HandRenderers, handColor);
            ApplyColorToRenderers(CuffRenderers, cuffColor);
        }

        public void HoldColdPreform(HandSide side)
        {
            ClearHeldItem();
            CurrentHeldKind = HeldItemKind.ColdPreform;
            ItemHeldByHand = side;
            HeldPreformData = new PreformThermalData();
            HeldPreformData.ResetToAmbient(24f);
            SpawnHeldPreformVisual(false, side);
        }

        public void HoldHotPreform(PreformThermalData data, HandSide side)
        {
            ClearHeldItem();
            CurrentHeldKind = HeldItemKind.HotPreform;
            ItemHeldByHand = side;
            HeldPreformData = data.Clone();
            coolingWarningTriggered = false;
            SpawnHeldPreformVisual(true, side);
        }

        public void HoldFinishedBottle(GameObject bottleObject, BottleInspectionResult result, HandSide side)
        {
            ClearHeldItem();
            CurrentHeldKind = HeldItemKind.FinishedBottle;
            ItemHeldByHand = side;
            HeldBottleResult = result;
            activeHeldVisual = bottleObject;

            Transform anchor = side == HandSide.Left ? LeftHoldAnchor : RightHoldAnchor;
            if (activeHeldVisual != null && anchor != null)
            {
                Collider[] cols = activeHeldVisual.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++)
                {
                    cols[i].enabled = false;
                }

                activeHeldVisual.transform.SetParent(anchor, false);
                activeHeldVisual.transform.localPosition = new Vector3(0f, -0.05f, 0.14f);
                activeHeldVisual.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
                activeHeldVisual.transform.localScale = Vector3.one * 0.52f;
            }
        }

        public PreformThermalData ReleaseHeldPreform()
        {
            PreformThermalData data = HeldPreformData != null ? HeldPreformData.Clone() : null;
            ClearHeldItem();
            return data;
        }

        public BottleInspectionResult ReleaseHeldBottle(out GameObject releasedBottleObject)
        {
            BottleInspectionResult res = HeldBottleResult;
            releasedBottleObject = activeHeldVisual;
            activeHeldVisual = null;
            activeHeldPreformMat = null;
            HeldBottleResult = null;
            HeldPreformData = null;
            CurrentHeldKind = HeldItemKind.None;
            return res;
        }

        public void ClearHeldItem()
        {
            if (activeHeldVisual != null)
            {
                Destroy(activeHeldVisual);
                activeHeldVisual = null;
            }

            activeHeldPreformMat = null;
            HeldPreformData = null;
            HeldBottleResult = null;
            CurrentHeldKind = HeldItemKind.None;
            coolingWarningTriggered = false;
        }

        private void SpawnHeldPreformVisual(bool hot, HandSide side)
        {
            Transform anchor = side == HandSide.Left ? LeftHoldAnchor : RightHoldAnchor;
            if (anchor == null)
            {
                return;
            }

            if (HeldPreformTemplate != null)
            {
                activeHeldVisual = Instantiate(HeldPreformTemplate, anchor);
                activeHeldVisual.SetActive(true);
                Collider[] cols = activeHeldVisual.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++)
                {
                    Destroy(cols[i]);
                }

                SimulatorInteractable[] ints = activeHeldVisual.GetComponentsInChildren<SimulatorInteractable>(true);
                for (int i = 0; i < ints.Length; i++)
                {
                    Destroy(ints[i]);
                }

                activeHeldVisual.transform.localPosition = new Vector3(0f, -0.02f, 0.05f);
                activeHeldVisual.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
                activeHeldVisual.transform.localScale = Vector3.one * 0.82f;
            }
            else
            {
                activeHeldVisual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(activeHeldVisual.GetComponent<Collider>());
                activeHeldVisual.transform.SetParent(anchor, false);
                activeHeldVisual.transform.localPosition = new Vector3(0f, -0.02f, 0.05f);
                activeHeldVisual.transform.localScale = new Vector3(0.052f, 0.11f, 0.052f);
            }

            Renderer r = activeHeldVisual.GetComponentInChildren<Renderer>();
            if (r != null)
            {
                activeHeldPreformMat = r.material;
                activeHeldPreformMat.EnableKeyword("_EMISSION");
                Color baseCol = hot ? new Color(0.35f, 0.62f, 0.94f, 0.72f) : new Color(0.18f, 0.56f, 0.88f, 0.72f);
                if (activeHeldPreformMat.HasProperty(BaseColorId))
                {
                    activeHeldPreformMat.SetColor(BaseColorId, baseCol);
                }

                if (activeHeldPreformMat.HasProperty(ColorId))
                {
                    activeHeldPreformMat.SetColor(ColorId, baseCol);
                }
            }
        }

        private void ClearHover()
        {
            if (CurrentHoveredInteractable != null)
            {
                CurrentHoveredInteractable.SetHighlighted(false);
                CurrentHoveredInteractable = null;
            }
        }

        private static void ApplyColorToRenderers(Renderer[] renderers, Color color)
        {
            if (renderers == null)
            {
                return;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                {
                    continue;
                }

                Material mat = renderers[i].material;
                if (mat.HasProperty(BaseColorId))
                {
                    mat.SetColor(BaseColorId, color);
                }

                if (mat.HasProperty(ColorId))
                {
                    mat.SetColor(ColorId, color);
                }
            }
        }

        private static float NormalizeAngle(float angle)
        {
            while (angle > 180f)
            {
                angle -= 360f;
            }

            while (angle < -180f)
            {
                angle += 360f;
            }

            return angle;
        }
    }
}
