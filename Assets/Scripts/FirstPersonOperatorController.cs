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
        public float InteractionRange = 3.8f;
        public float HandExtendSpeed = 16f;
        public float HandRetractSpeed = 13f;

        public bool ThermalGlovesEquipped { get; private set; }
        public bool IsCursorUnlocked { get; private set; }
        public bool IsModalPaused { get; private set; }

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
        private Vector3 handsDefaultLocalPos;
        private Vector3 cameraDefaultLocalPos;
        private Vector3 leftRestLocalPos;
        private Vector3 rightRestLocalPos;
        private Quaternion leftRestLocalRot;
        private Quaternion rightRestLocalRot;

        private bool leftExtending;
        private bool rightExtending;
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
            if (HandsPivot != null)
            {
                handsDefaultLocalPos = HandsPivot.localPosition;
            }

            if (PlayerCamera != null)
            {
                cameraDefaultLocalPos = PlayerCamera.transform.localPosition;
                cameraPitch = NormalizeAngle(PlayerCamera.transform.localEulerAngles.x);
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
                    if (kb.tabKey.wasPressedThisFrame)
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
            Controller.Move((moveDir * MoveSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);

            if (moveDir.sqrMagnitude > 0.05f)
            {
                bobTimer += Time.deltaTime * 8.5f;
            }
        }

        private void HandleDualHandInput(Keyboard kb, Mouse mouse)
        {
            if (PlayerCamera == null)
            {
                return;
            }

            Ray ray = new Ray(PlayerCamera.transform.position, PlayerCamera.transform.forward);
            SimulatorInteractable hitInteractable = null;
            Vector3 hitPoint = ray.origin + ray.direction * 0.95f;
            bool hasRayHit = false;

            if (Physics.Raycast(ray, out RaycastHit hit, InteractionRange, ~0, QueryTriggerInteraction.Collide))
            {
                hasRayHit = true;
                hitPoint = hit.point;
                hitInteractable = hit.collider.GetComponentInParent<SimulatorInteractable>();
            }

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

            if (leftDown)
            {
                TriggerHandAction(HandSide.Left, hitInteractable, hasRayHit, hitPoint, false);
            }

            if (rightDown)
            {
                TriggerHandAction(HandSide.Right, hitInteractable, hasRayHit, hitPoint, false);
            }

            if (ePressed && hitInteractable != null)
            {
                HandSide preferred = !IsLeftHandBusy ? HandSide.Left : HandSide.Right;
                TriggerHandAction(preferred, hitInteractable, hasRayHit, hitPoint, false);
            }

            if (rPressed && hitInteractable != null)
            {
                HandSide preferred = !IsLeftHandBusy ? HandSide.Left : HandSide.Right;
                TriggerHandAction(preferred, hitInteractable, hasRayHit, hitPoint, true);
            }

            if (leftUp || !leftHeld)
            {
                ReleaseHandHold(HandSide.Left);
            }

            if (rightUp || !rightHeld)
            {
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

        private void TriggerHandAction(
            HandSide side,
            SimulatorInteractable target,
            bool hasHit,
            Vector3 hitPoint,
            bool crookedModifier)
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

            Vector3 reachPoint = hasHit ? hitPoint : PlayerCamera.transform.position + PlayerCamera.transform.forward * 0.88f;
            StartHandPulse(side, reachPoint);

            if (target != null)
            {
                OnInteractRequested?.Invoke(target, side, crookedModifier);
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
                leftPulseTimer = 0.24f;
                leftExtending = true;
            }
            else
            {
                rightWorldReachTarget = worldPoint;
                rightPulseTimer = 0.24f;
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
                if (leftPulseTimer <= 0f && leftLockedButtonSubIndex < 0)
                {
                    leftExtending = false;
                }
            }

            if (rightPulseTimer > 0f)
            {
                rightPulseTimer -= dt;
                if (rightPulseTimer <= 0f && rightLockedButtonSubIndex < 0)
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

        private void UpdateCameraShake(float dt)
        {
            if (PlayerCamera == null)
            {
                return;
            }

            if (cameraShakeTimer > 0f)
            {
                cameraShakeTimer -= dt;
                Vector3 offset = UnityEngine.Random.insideUnitSphere * (0.045f * Mathf.Clamp01(cameraShakeTimer * 2f));
                PlayerCamera.transform.localPosition = cameraDefaultLocalPos + offset;
            }
            else
            {
                PlayerCamera.transform.localPosition = Vector3.Lerp(PlayerCamera.transform.localPosition, cameraDefaultLocalPos, dt * 14f);
            }
        }

        public bool CanHandInteractWithHovered(HandSide side)
        {
            if (CurrentHoveredInteractable == null)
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
