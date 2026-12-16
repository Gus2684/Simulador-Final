using System.Collections.Generic;
using UnityEngine;

namespace LeBaoSimulator
{
    public class SimulatorGameManager : MonoBehaviour
    {
        public OvenThermalSystem OvenSystem;
        public BlowMoldingController BlowMolder;
        public QualityEvaluator QualityEvaluator;
        public FirstPersonOperatorController OperatorController;
        public TutorialAndScoreManager TutorialManager;
        public SimulatorHudController HudController;
        public IndustrialAudioManager AudioManager;
        public TemperatureConfigPanel TemperaturePanel;
        public TutorialArrowIndicator TutorialArrow;
        public FaultZoneHighlighter FaultHighlighter;
        public ShiftClockAndEventsManager ShiftClockManager;

        public Transform PpeStationTarget;
        public Transform PneumaticTarget;
        public Transform OvenPidPanelTarget;
        public Transform ApprovedBinDropPoint;
        public Transform ScrapBinDropPoint;
        public Transform CooledPreformDropPoint;

        private const int MaxVisibleBottlesPerStation = 9;
        private const int MaxVisibleCooledPreforms = 12;

        private int approvedVisualCount;
        private int scrapVisualCount;
        private int cooledPreformCount;
        private int discardedPreformCount;
        private bool nextPidFaultIsOverheat;

        private readonly Queue<GameObject> approvedBinVisuals = new Queue<GameObject>();
        private readonly Queue<GameObject> scrapBinVisuals = new Queue<GameObject>();
        private readonly Queue<GameObject> cooledPreformVisuals = new Queue<GameObject>();

        private void Awake()
        {
            TMPro.TMP_FontAsset font = HudController != null && HudController.ScoreSummaryText != null
                ? HudController.ScoreSummaryText.font
                : TMPro.TMP_Settings.defaultFontAsset;

            EnsureMissingSceneReferencesAtRuntime(font);

            if (BlowMolder != null)
            {
                BlowMolder.ConfigureServices(QualityEvaluator, AudioManager);
            }

            if (TemperaturePanel != null)
            {
                TemperaturePanel.Initialize(OvenSystem, AudioManager);
            }

            if (FaultHighlighter == null)
            {
                FaultHighlighter = GetComponent<FaultZoneHighlighter>() ?? gameObject.AddComponent<FaultZoneHighlighter>();
            }

            if (ShiftClockManager == null)
            {
                ShiftClockManager = GetComponent<ShiftClockAndEventsManager>() ?? gameObject.AddComponent<ShiftClockAndEventsManager>();
            }

            FaultHighlighter.Configure(
                OvenSystem,
                BlowMolder,
                OperatorController,
                PpeStationTarget,
                PneumaticTarget,
                OvenPidPanelTarget,
                font);

            ShiftClockManager.Configure(
                OvenSystem,
                BlowMolder,
                OperatorController,
                TutorialManager,
                FaultHighlighter);
        }

        private void EnsureMissingSceneReferencesAtRuntime(TMPro.TMP_FontAsset font)
        {
            if (AudioManager == null)
            {
                AudioManager = GetComponent<IndustrialAudioManager>() ?? FindAnyObjectByType<IndustrialAudioManager>();
                if (AudioManager == null)
                {
                    AudioManager = gameObject.AddComponent<IndustrialAudioManager>();
                }
            }

            if (TutorialArrow == null)
            {
                TutorialArrow = GetComponent<TutorialArrowIndicator>() ?? FindAnyObjectByType<TutorialArrowIndicator>();
                if (TutorialArrow == null)
                {
                    TutorialArrow = gameObject.AddComponent<TutorialArrowIndicator>();
                }
            }

            Camera playerCam = OperatorController != null && OperatorController.PlayerCamera != null
                ? OperatorController.PlayerCamera
                : Camera.main;
            Transform hudRoot = HudController != null ? HudController.transform : null;
            TutorialArrow.ConfigureRuntimeUi(playerCam, hudRoot, font);

            if (TemperaturePanel == null)
            {
                TemperaturePanel = FindAnyObjectByType<TemperatureConfigPanel>();
                if (TemperaturePanel == null && hudRoot != null)
                {
                    TemperaturePanel = TemperatureConfigPanel.CreateRuntimeModal(hudRoot, font);
                }
            }

            if (PneumaticTarget == null)
            {
                GameObject valveObj = GameObject.Find("Valvula_Reguladora_Neumatica");
                if (valveObj != null)
                {
                    PneumaticTarget = valveObj.transform;
                }
            }

            if (OvenPidPanelTarget == null)
            {
                GameObject pidF = GameObject.Find("PID_Zona_F");
                if (pidF != null)
                {
                    OvenPidPanelTarget = pidF.transform;
                }
                else if (OvenSystem != null && OvenSystem.GeneralTempScreen != null)
                {
                    OvenPidPanelTarget = OvenSystem.GeneralTempScreen.transform;
                }
            }

            for (int i = 0; i < 12; i++)
            {
                char letter = (char)('A' + i);
                GameObject zoneObj = GameObject.Find($"PID_Zona_{letter}");
                if (zoneObj != null)
                {
                    if (zoneObj.GetComponent<Collider>() == null)
                    {
                        EnsureRuntimeTightCollider(zoneObj, new Vector3(0.085f, 0.045f, 0.085f));
                    }

                    if (zoneObj.GetComponent<SimulatorInteractable>() == null)
                    {
                        SimulatorInteractable pi = zoneObj.AddComponent<SimulatorInteractable>();
                        pi.Type = InteractableType.PidPanel;
                        pi.ZoneIndex = i;
                        pi.DisplayName = $"Controlador PID Zona {letter}";
                        pi.ActionHint = "[E] Abrir panel 2D de temperaturas (12 zonas)";
                    }
                }
            }

            if (OvenSystem != null)
            {
                if (OvenSystem.Knob1Pivot != null)
                {
                    EnsureRuntimeTightCollider(OvenSystem.Knob1Pivot.gameObject, new Vector3(0.11f, 0.11f, 0.11f));
                }

                if (OvenSystem.Knob2Pivot != null)
                {
                    EnsureRuntimeTightCollider(OvenSystem.Knob2Pivot.gameObject, new Vector3(0.11f, 0.11f, 0.11f));
                }
            }

            if (BlowMolder != null)
            {
                if (BlowMolder.Bf541AutoKeyTransform != null)
                {
                    EnsureRuntimeTightCollider(BlowMolder.Bf541AutoKeyTransform.gameObject, new Vector3(0.065f, 0.065f, 0.065f));
                }

                if (BlowMolder.LeftGreenButton != null)
                {
                    EnsureRuntimeTightCollider(BlowMolder.LeftGreenButton.gameObject, new Vector3(0.13f, 0.13f, 0.13f));
                }

                if (BlowMolder.RightGreenButton != null)
                {
                    EnsureRuntimeTightCollider(BlowMolder.RightGreenButton.gameObject, new Vector3(0.13f, 0.13f, 0.13f));
                }

                if (BlowMolder.EmergencyStopButton != null)
                {
                    EnsureRuntimeTightCollider(BlowMolder.EmergencyStopButton.gameObject, new Vector3(0.13f, 0.13f, 0.13f));
                }
            }

            if (BlowMolder != null && BlowMolder.Bf541AutoKeyTransform == null)
            {
                GameObject ctrl0 = GameObject.Find("BF541_Tecla_Ctrl_0");
                if (ctrl0 != null)
                {
                    BlowMolder.Bf541AutoKeyTransform = ctrl0.transform;
                }
            }

            if (OperatorController != null && BlowMolder != null)
            {
                if (OperatorController.LeftGreenButtonTarget == null)
                {
                    OperatorController.LeftGreenButtonTarget = BlowMolder.LeftGreenButton;
                }

                if (OperatorController.RightGreenButtonTarget == null)
                {
                    OperatorController.RightGreenButtonTarget = BlowMolder.RightGreenButton;
                }
            }

            if (PpeStationTarget == null)
            {
                GameObject existingPpe = GameObject.Find("Estacion_Guantes_EPP");
                if (existingPpe != null)
                {
                    PpeStationTarget = existingPpe.transform;
                }
                else
                {
                    PpeStationTarget = CreateRuntimePpeStation(font);
                }
            }

            if (CooledPreformDropPoint == null)
            {
                GameObject existingCooled = GameObject.Find("Estacion_Preformas_Enfriadas");
                if (existingCooled != null)
                {
                    Transform existingDrop = existingCooled.transform.Find("CooledPreformDropPoint");
                    CooledPreformDropPoint = existingDrop != null ? existingDrop : existingCooled.transform;
                }
                else
                {
                    CooledPreformDropPoint = CreateRuntimeCooledPreformStation(font);
                }
            }
        }

        private Transform CreateRuntimeCooledPreformStation(TMPro.TMP_FontAsset font)
        {
            GameObject station = new GameObject("Estacion_Preformas_Enfriadas");
            station.transform.position = new Vector3(2.10f, 0f, 1.68f);

            GameObject mesa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesa.name = "Mesa";
            mesa.transform.SetParent(station.transform, false);
            mesa.transform.localPosition = new Vector3(0f, 0.38f, 0f);
            mesa.transform.localScale = new Vector3(0.76f, 0.76f, 0.64f);
            Destroy(mesa.GetComponent<Collider>());

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material coolMat = new Material(shader);
            Color tealCol = new Color(0.11f, 0.39f, 0.52f, 1f);
            if (coolMat.HasProperty("_BaseColor"))
            {
                coolMat.SetColor("_BaseColor", tealCol);
            }

            if (coolMat.HasProperty("_Color"))
            {
                coolMat.SetColor("_Color", tealCol);
            }

            mesa.GetComponent<Renderer>().sharedMaterial = coolMat;

            BoxCollider col = station.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.48f, 0f);
            col.size = new Vector3(0.76f, 1.02f, 0.64f);

            SimulatorInteractable inter = station.AddComponent<SimulatorInteractable>();
            inter.Type = InteractableType.CooledPreformBin;
            inter.DisplayName = "Bandeja de Preformas Enfriadas";
            inter.ActionHint = "[Clic Izq/Der] Depositar preforma enfriada o retirada del molde";

            GameObject dropObj = new GameObject("CooledPreformDropPoint");
            dropObj.transform.SetParent(station.transform, false);
            dropObj.transform.localPosition = new Vector3(0f, 0.78f, 0f);

            GameObject labelCanvasObj = new GameObject("WorldLabel");
            labelCanvasObj.transform.SetParent(station.transform, false);
            labelCanvasObj.transform.localPosition = new Vector3(0f, 1.02f, 0.28f);
            labelCanvasObj.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            labelCanvasObj.transform.localScale = Vector3.one * 0.0012f;

            Canvas c = labelCanvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform rt = labelCanvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(640f, 235f);

            GameObject bgObj = new GameObject("Bg");
            bgObj.transform.SetParent(labelCanvasObj.transform, false);
            UnityEngine.UI.Image bgImg = bgObj.AddComponent<UnityEngine.UI.Image>();
            bgImg.color = new Color(0.05f, 0.22f, 0.32f, 0.96f);
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(bgObj.transform, false);
            TMPro.TextMeshProUGUI tmp = txtObj.AddComponent<TMPro.TextMeshProUGUI>();
            if (font != null)
            {
                tmp.font = font;
            }

            tmp.fontSize = 44f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 22f;
            tmp.fontSizeMax = 48f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = TMPro.FontStyles.Bold;
            tmp.text = "PREFORMAS ENFRIADAS\n[Clic] Depositar";
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0.05f, 0.05f);
            txtRt.anchorMax = new Vector2(0.95f, 0.95f);
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            return dropObj.transform;
        }

        private Transform CreateRuntimePpeStation(TMPro.TMP_FontAsset font)
        {
            GameObject station = new GameObject("Estacion_Guantes_EPP");
            station.transform.position = new Vector3(-1.55f, 0f, 1.48f);

            GameObject mesa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesa.name = "Mesa";
            mesa.transform.SetParent(station.transform, false);
            mesa.transform.localPosition = new Vector3(0f, 0.41f, 0f);
            mesa.transform.localScale = new Vector3(0.56f, 0.82f, 0.48f);
            Destroy(mesa.GetComponent<Collider>());

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material amberMat = new Material(shader);
            Color amber = new Color(0.88f, 0.52f, 0.08f, 1f);
            if (amberMat.HasProperty("_BaseColor"))
            {
                amberMat.SetColor("_BaseColor", amber);
            }

            if (amberMat.HasProperty("_Color"))
            {
                amberMat.SetColor("_Color", amber);
            }

            mesa.GetComponent<Renderer>().sharedMaterial = amberMat;

            BoxCollider col = station.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.51f, 0f);
            col.size = new Vector3(0.56f, 1.07f, 0.48f);

            SimulatorInteractable inter = station.AddComponent<SimulatorInteractable>();
            inter.Type = InteractableType.PpeGloveStation;
            inter.DisplayName = "Estación EPP: Guantes Térmicos";
            inter.ActionHint = "[E] o tecla [G] para equipar guantes térmicos";

            GameObject labelCanvasObj = new GameObject("WorldLabel");
            labelCanvasObj.transform.SetParent(station.transform, false);
            labelCanvasObj.transform.localPosition = new Vector3(0f, 1.06f, 0.22f);
            labelCanvasObj.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            labelCanvasObj.transform.localScale = Vector3.one * 0.0012f;

            Canvas c = labelCanvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform rt = labelCanvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(633f, 233f);

            GameObject bgObj = new GameObject("Bg");
            bgObj.transform.SetParent(labelCanvasObj.transform, false);
            UnityEngine.UI.Image bgImg = bgObj.AddComponent<UnityEngine.UI.Image>();
            bgImg.color = new Color(0.36f, 0.20f, 0.04f, 0.96f);
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(bgObj.transform, false);
            TMPro.TextMeshProUGUI tmp = txtObj.AddComponent<TMPro.TextMeshProUGUI>();
            if (font != null)
            {
                tmp.font = font;
            }

            tmp.fontSize = 46f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 24f;
            tmp.fontSizeMax = 52f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = TMPro.FontStyles.Bold;
            tmp.text = "GUANTES EPP\n[G] o [E]";
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0.05f, 0.05f);
            txtRt.anchorMax = new Vector2(0.95f, 0.95f);
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            return station.transform;
        }

        private static void EnsureRuntimeTightCollider(GameObject target, Vector3 minLocalSize)
        {
            if (target == null)
            {
                return;
            }

            BoxCollider col = target.GetComponent<BoxCollider>();
            if (col == null)
            {
                col = target.AddComponent<BoxCollider>();
            }

            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            bool hasBounds = false;
            Bounds worldBounds = default;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r.GetComponentInParent<Canvas>() != null)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    worldBounds = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    worldBounds.Encapsulate(r.bounds);
                }
            }

            if (hasBounds)
            {
                Vector3 localCenter = target.transform.InverseTransformPoint(worldBounds.center);
                Vector3 localSize = target.transform.InverseTransformVector(worldBounds.size);
                col.center = localCenter;
                col.size = new Vector3(
                    Mathf.Max(Mathf.Abs(localSize.x), minLocalSize.x),
                    Mathf.Max(Mathf.Abs(localSize.y), minLocalSize.y),
                    Mathf.Max(Mathf.Abs(localSize.z), minLocalSize.z));
            }
            else
            {
                col.size = new Vector3(
                    Mathf.Max(col.size.x, minLocalSize.x),
                    Mathf.Max(col.size.y, minLocalSize.y),
                    Mathf.Max(col.size.z, minLocalSize.z));
            }
        }

        private void OnEnable()
        {
            if (OperatorController != null)
            {
                OperatorController.OnInteractRequested += HandlePlayerInteract;
                OperatorController.OnGreenButtonHoldStarted += HandleGreenButtonHoldStarted;
                OperatorController.OnGreenButtonHoldEnded += HandleGreenButtonHoldEnded;
                OperatorController.OnGlovesToggled += HandleGlovesToggled;
                OperatorController.OnModeToggleRequested += HandleModeToggle;
                OperatorController.OnAudioMuteRequested += HandleAudioMuteToggle;
                OperatorController.OnFaultShortcutPressed += HandleFaultShortcut;
                OperatorController.OnOverTransferCoolingWarning += HandleTransferCoolingWarning;
                OperatorController.OnHandExtendedFeedback += HandleHandExtendedFeedback;
            }

            if (OvenSystem != null)
            {
                OvenSystem.OnOvenAlert += HandleAlert;
                OvenSystem.OnPreformJammed += HandlePreformJammed;
            }

            if (BlowMolder != null)
            {
                BlowMolder.OnMachineAlert += HandleAlert;
                BlowMolder.OnBimanualViolation += HandleBimanualViolation;
                BlowMolder.OnCycleFinished += HandleCycleFinished;
                BlowMolder.OnBlowoutOccurred += HandleBlowoutOccurred;
            }

            if (HudController != null)
            {
                HudController.OnDiagnosticClosed += HandleDiagnosticClosed;
                HudController.OnFaultLowPressureClicked += InjectLowPressureFault;
                HudController.OnFaultPidMismatchClicked += InjectPidSpreadFault;
                HudController.OnFaultOverheatClicked += InjectPidOverheatFault;
                HudController.OnFaultNeckOverheatClicked += InjectNeckOverheatFault;
                HudController.OnFaultBaseScorchClicked += InjectBaseScorchFault;
                HudController.OnFaultJamClicked += InjectJamFault;
                HudController.OnFaultRestoreClicked += RestoreAllOptimal;
                HudController.OnSkipTutorialClicked += HandleSkipTutorialClicked;
                HudController.OnNextTutorialStepClicked += HandleNextTutorialStepClicked;
            }

            if (TutorialManager != null)
            {
                TutorialManager.OnTutorialStepEntered += HandleTutorialStepEntered;
                TutorialManager.OnTutorialSkippedOrCompleted += HandleTutorialSkippedOrCompleted;
            }

            if (ShiftClockManager != null)
            {
                ShiftClockManager.OnShiftIncidentTriggered += HandleShiftIncidentTriggered;
            }

            if (TemperaturePanel != null)
            {
                TemperaturePanel.OnPanelClosed += HandleTemperaturePanelClosed;
            }
        }

        private void OnDisable()
        {
            if (OperatorController != null)
            {
                OperatorController.OnInteractRequested -= HandlePlayerInteract;
                OperatorController.OnGreenButtonHoldStarted -= HandleGreenButtonHoldStarted;
                OperatorController.OnGreenButtonHoldEnded -= HandleGreenButtonHoldEnded;
                OperatorController.OnGlovesToggled -= HandleGlovesToggled;
                OperatorController.OnModeToggleRequested -= HandleModeToggle;
                OperatorController.OnAudioMuteRequested -= HandleAudioMuteToggle;
                OperatorController.OnFaultShortcutPressed -= HandleFaultShortcut;
                OperatorController.OnOverTransferCoolingWarning -= HandleTransferCoolingWarning;
                OperatorController.OnHandExtendedFeedback -= HandleHandExtendedFeedback;
            }

            if (OvenSystem != null)
            {
                OvenSystem.OnOvenAlert -= HandleAlert;
                OvenSystem.OnPreformJammed -= HandlePreformJammed;
            }

            if (BlowMolder != null)
            {
                BlowMolder.OnMachineAlert -= HandleAlert;
                BlowMolder.OnBimanualViolation -= HandleBimanualViolation;
                BlowMolder.OnCycleFinished -= HandleCycleFinished;
                BlowMolder.OnBlowoutOccurred -= HandleBlowoutOccurred;
            }

            if (HudController != null)
            {
                HudController.OnDiagnosticClosed -= HandleDiagnosticClosed;
                HudController.OnFaultLowPressureClicked -= InjectLowPressureFault;
                HudController.OnFaultPidMismatchClicked -= InjectPidSpreadFault;
                HudController.OnFaultOverheatClicked -= InjectPidOverheatFault;
                HudController.OnFaultNeckOverheatClicked -= InjectNeckOverheatFault;
                HudController.OnFaultBaseScorchClicked -= InjectBaseScorchFault;
                HudController.OnFaultJamClicked -= InjectJamFault;
                HudController.OnFaultRestoreClicked -= RestoreAllOptimal;
                HudController.OnSkipTutorialClicked -= HandleSkipTutorialClicked;
                HudController.OnNextTutorialStepClicked -= HandleNextTutorialStepClicked;
            }

            if (TutorialManager != null)
            {
                TutorialManager.OnTutorialStepEntered -= HandleTutorialStepEntered;
                TutorialManager.OnTutorialSkippedOrCompleted -= HandleTutorialSkippedOrCompleted;
            }

            if (ShiftClockManager != null)
            {
                ShiftClockManager.OnShiftIncidentTriggered -= HandleShiftIncidentTriggered;
            }

            if (TemperaturePanel != null)
            {
                TemperaturePanel.OnPanelClosed -= HandleTemperaturePanelClosed;
            }
        }

        private void Update()
        {
            if (AudioManager != null && OvenSystem != null)
            {
                AudioManager.SetOvenThermalActivity(OvenSystem.HeatersEnabled, OvenSystem.GetAveragePv());
            }

            if (TutorialManager != null)
            {
                TutorialManager.EvaluateTutorialProgress(OperatorController, OvenSystem, BlowMolder);
            }

            UpdateTutorialArrowTarget();

            if (HudController != null)
            {
                BuildHoverText(OperatorController != null ? OperatorController.CurrentHoveredInteractable : null, out string title, out string hint);
                HudController.RefreshHud(TutorialManager, OperatorController, AudioManager, ShiftClockManager, FaultHighlighter, title, hint);
            }
        }

        private void UpdateTutorialArrowTarget()
        {
            if (TutorialArrow == null || TutorialManager == null || OperatorController == null)
            {
                return;
            }

            if (TutorialManager.CurrentMode != SimulationMode.GuidedTutorial || OperatorController.IsModalPaused)
            {
                TutorialArrow.Hide();
                return;
            }

            switch (TutorialManager.CurrentStep)
            {
                case TutorialStep.EquipPpe:
                    if (PpeStationTarget != null)
                    {
                        TutorialArrow.SetTarget(
                            PpeStationTarget.position + Vector3.up * 0.45f,
                            "ESTACION GUANTES EPP",
                            0.62f,
                            "PRESIONA [G] o [E] AQUI",
                            new Vector3(0.64f, 0.90f, 0.56f));
                    }
                    else
                    {
                        TutorialArrow.Hide();
                    }

                    break;

                case TutorialStep.PneumaticCheck:
                    if (BlowMolder != null && BlowMolder.IsEmergencyStopPressed && BlowMolder.EmergencyStopButton != null)
                    {
                        TutorialArrow.SetTarget(
                            BlowMolder.EmergencyStopButton.position,
                            "BOTON STOP EMERGENCIA",
                            0.28f,
                            "APUNTA Y PRESIONA [E]",
                            new Vector3(0.20f, 0.20f, 0.20f));
                    }
                    else if (PneumaticTarget != null)
                    {
                        TutorialArrow.SetTarget(
                            PneumaticTarget.position,
                            "VALVULA NEUMATICA",
                            0.36f,
                            "APUNTA Y PRESIONA [E]",
                            new Vector3(0.32f, 0.36f, 0.28f));
                    }

                    break;

                case TutorialStep.OvenPowerAndPid:
                    if (OvenSystem != null && !OvenSystem.HeatersEnabled && OvenSystem.Knob1Pivot != null)
                    {
                        TutorialArrow.SetTarget(
                            OvenSystem.Knob1Pivot.position,
                            "PERILLA 1 (CALEFACTORES)",
                            0.28f,
                            "APUNTA Y PRESIONA [E]",
                            new Vector3(0.18f, 0.18f, 0.18f));
                    }
                    else if (OvenPidPanelTarget != null)
                    {
                        TutorialArrow.SetTarget(
                            OvenPidPanelTarget.position,
                            "PANEL PID HORNO",
                            0.34f,
                            "APUNTA Y PRESIONA [E]",
                            new Vector3(0.66f, 0.48f, 0.18f));
                    }

                    break;

                case TutorialStep.WaitThermalAndLoad:
                    if (OvenSystem != null && !OvenSystem.ConveyorEnabled && OvenSystem.Knob2Pivot != null)
                    {
                        TutorialArrow.SetTarget(
                            OvenSystem.Knob2Pivot.position,
                            "PERILLA 2 (CADENA HORNO)",
                            0.28f,
                            "APUNTA Y PRESIONA [E]",
                            new Vector3(0.18f, 0.18f, 0.18f));
                    }
                    else if (OvenSystem != null && OvenSystem.GeneralTempScreen != null)
                    {
                        TutorialArrow.SetTarget(
                            OvenSystem.GeneralTempScreen.transform.position,
                            "ESPERANDO PV = SV",
                            0.30f,
                            "CALENTANDO PREFORMAS...",
                            new Vector3(0.28f, 0.22f, 0.16f));
                    }

                    break;

                case TutorialStep.ThermalTransfer:
                    if (OperatorController.CurrentHeldKind == HeldItemKind.HotPreform)
                    {
                        if (BlowMolder != null)
                        {
                            TutorialArrow.SetTarget(
                                BlowMolder.GetMoldCavityWorldPosition(),
                                "CAVIDAD MOLDE L-BS511",
                                0.42f,
                                "CLIC IZQ o DER AQUI",
                                new Vector3(0.46f, 0.52f, 0.46f));
                        }
                    }
                    else if (OvenSystem != null)
                    {
                        Transform readySpindle = OvenSystem.GetBestReadySpindleTransform();
                        if (readySpindle != null)
                        {
                            TutorialArrow.SetTarget(
                                readySpindle.position,
                                "PREFORMA CALIENTE",
                                0.34f,
                                "CLIC IZQ o DER PARA TOMAR",
                                new Vector3(0.22f, 0.32f, 0.22f));
                        }
                    }

                    break;

                case TutorialStep.BimanualCycle:
                    if (BlowMolder != null)
                    {
                        if (!BlowMolder.IsAutoMode && BlowMolder.Bf541AutoKeyTransform != null)
                        {
                            TutorialArrow.SetTarget(
                                BlowMolder.Bf541AutoKeyTransform.position,
                                "TECLA AUTO (Ctrl_0)",
                                0.26f,
                                "APUNTA Y PRESIONA [E]",
                                new Vector3(0.16f, 0.16f, 0.14f));
                        }
                        else if (BlowMolder.CurrentStage == BlowCycleStage.Idle)
                        {
                            if (BlowMolder.IsLeftGreenHeld && !BlowMolder.IsRightGreenHeld && BlowMolder.RightGreenButton != null)
                            {
                                TutorialArrow.SetTarget(
                                    BlowMolder.RightGreenButton.position,
                                    "BOTON VERDE DERECHO",
                                    0.26f,
                                    "MANTEN CLIC DER AQUI",
                                    new Vector3(0.18f, 0.18f, 0.18f));
                            }
                            else if (BlowMolder.IsRightGreenHeld && !BlowMolder.IsLeftGreenHeld && BlowMolder.LeftGreenButton != null)
                            {
                                TutorialArrow.SetTarget(
                                    BlowMolder.LeftGreenButton.position,
                                    "BOTON VERDE IZQUIERDO",
                                    0.26f,
                                    "MANTEN CLIC IZQ AQUI",
                                    new Vector3(0.18f, 0.18f, 0.18f));
                            }
                            else if (BlowMolder.LeftGreenButton != null && BlowMolder.RightGreenButton != null)
                            {
                                Vector3 mid = (BlowMolder.LeftGreenButton.position + BlowMolder.RightGreenButton.position) * 0.5f;
                                TutorialArrow.SetTarget(
                                    mid,
                                    "BOTONES VERDES BIMANUAL",
                                    0.30f,
                                    "MANTEN CLIC IZQ + CLIC DER",
                                    new Vector3(0.48f, 0.20f, 0.20f));
                            }
                        }
                        else
                        {
                            TutorialArrow.Hide();
                        }
                    }

                    break;

                case TutorialStep.InspectAndClassify:
                    if (OperatorController.CurrentHeldKind == HeldItemKind.FinishedBottle && OperatorController.HeldBottleResult != null)
                    {
                        Transform dest = OperatorController.HeldBottleResult.IsApproved ? ApprovedBinDropPoint : ScrapBinDropPoint;
                        string lbl = OperatorController.HeldBottleResult.IsApproved ? "ESTACION APTO" : "ESTACION DESCARTE";
                        if (dest != null)
                        {
                            TutorialArrow.SetTarget(
                                dest.position,
                                lbl,
                                0.44f,
                                "CLIC IZQ o DER PARA DEPOSITAR",
                                new Vector3(0.76f, 0.56f, 0.68f));
                        }
                    }
                    else if (BlowMolder != null)
                    {
                        Transform bottleTf = BlowMolder.GetCurrentBottleTransform();
                        if (bottleTf != null)
                        {
                            TutorialArrow.SetTarget(
                                bottleTf.position,
                                "BIDON TERMINADO",
                                0.40f,
                                "CLIC IZQ o DER PARA RETIRAR",
                                new Vector3(0.36f, 0.52f, 0.36f));
                        }
                    }

                    break;

                case TutorialStep.FaultLowPressure:
                    if (PneumaticTarget != null)
                    {
                        TutorialArrow.SetTarget(
                            PneumaticTarget.position,
                            "FALLA: PRESION BAJA",
                            0.38f,
                            "APUNTA Y PRESIONA [E]",
                            new Vector3(0.36f, 0.40f, 0.30f));
                    }

                    break;

                case TutorialStep.FaultPidSpread:
                case TutorialStep.FaultPidOverheat:
                case TutorialStep.FaultUnderheatPearlescence:
                    if (OvenPidPanelTarget != null)
                    {
                        TutorialArrow.SetTarget(
                            OvenPidPanelTarget.position,
                            "FALLA: PANEL PID",
                            0.40f,
                            "APUNTA Y PRESIONA [E]",
                            new Vector3(0.70f, 0.52f, 0.20f));
                    }

                    break;

                case TutorialStep.FaultOvenJam:
                    if (OperatorController.CurrentHeldKind == HeldItemKind.HotPreform && ScrapBinDropPoint != null)
                    {
                        TutorialArrow.SetTarget(
                            ScrapBinDropPoint.position,
                            "ESTACION DESCARTE",
                            0.44f,
                            "CLIC IZQ o DER PARA DESCARTAR",
                            new Vector3(0.76f, 0.56f, 0.68f));
                    }
                    else if (OvenSystem != null)
                    {
                        Transform jamTf = OvenSystem.GetJammedSpindleTransform();
                        if (jamTf != null)
                        {
                            TutorialArrow.SetTarget(
                                jamTf.position,
                                "PREFORMA ATASCADA",
                                0.36f,
                                "CLIC IZQ o DER PARA RETIRAR",
                                new Vector3(0.24f, 0.34f, 0.24f));
                        }
                    }

                    break;

                case TutorialStep.FaultTransferAndHumanErrors:
                    TutorialArrow.Hide();
                    break;
            }
        }

        private void HandlePlayerInteract(SimulatorInteractable target, HandSide handSide, bool secondaryModifier)
        {
            if (target == null || OperatorController == null)
            {
                return;
            }

            switch (target.Type)
            {
                case InteractableType.PpeGloveStation:
                    OperatorController.EquipThermalGlovesIfNeeded();
                    break;

                case InteractableType.PidPanel:
                case InteractableType.PidButton:
                    OpenTemperaturePanel(target.ZoneIndex);
                    break;

                case InteractableType.OvenKnob:
                    AudioManager?.PlaySwitch();
                    if (target.SubIndex == 1)
                    {
                        OvenSystem?.ToggleHeaters();
                    }
                    else
                    {
                        OvenSystem?.ToggleConveyor();
                    }

                    break;

                case InteractableType.ColdPreformBin:
                    HandleColdPreformBinInteract(handSide);
                    break;

                case InteractableType.PreformSpindle:
                    HandleSpindleInteract(target.ZoneIndex, handSide, secondaryModifier);
                    break;

                case InteractableType.MoldStation:
                    HandleMoldInteract(handSide);
                    break;

                case InteractableType.BlownBottle:
                    HandleTakeFinishedBottle(handSide);
                    break;

                case InteractableType.EmergencyStopButton:
                    BlowMolder?.ToggleEmergencyStop();
                    break;

                case InteractableType.Bf541Key:
                    HandleBf541KeyInteract(target);
                    break;

                case InteractableType.PressureGauge:
                    HandlePressureGaugeInteract();
                    break;

                case InteractableType.PressureRegulator:
                    BlowMolder?.InspectOrAdjustPneumatics(true);
                    HudController?.ShowAlert("Regulador neumático calibrado: Baja 0.90 MPa | Alta 3.00 MPa.", 3.5f);
                    break;

                case InteractableType.ClassificationApprovedBin:
                    HandleClassifyBottle(true);
                    break;

                case InteractableType.ClassificationScrapBin:
                    HandleClassifyBottle(false);
                    break;

                case InteractableType.CooledPreformBin:
                    HandleCooledPreformBinInteract();
                    break;
            }
        }

        private void OpenTemperaturePanel(int zoneIndex)
        {
            if (TemperaturePanel == null)
            {
                return;
            }

            OperatorController.SetModalPaused(true);
            TemperaturePanel.Open(zoneIndex);
        }

        private void HandleTemperaturePanelClosed()
        {
            OperatorController?.SetModalPaused(false);
        }

        private void HandleGreenButtonHoldStarted(HandSide handSide, int buttonSubIndex)
        {
            BlowMolder?.SetGreenButtonHoldState(buttonSubIndex, true);
        }

        private void HandleGreenButtonHoldEnded(HandSide handSide, int buttonSubIndex)
        {
            BlowMolder?.SetGreenButtonHoldState(buttonSubIndex, false);
        }

        private void HandleHandExtendedFeedback()
        {
            AudioManager?.PlayHandExtend();
        }

        private void HandleColdPreformBinInteract(HandSide handSide)
        {
            if (OperatorController.CurrentHeldKind != HeldItemKind.None)
            {
                HudController?.ShowAlert("Ya sostiene una pieza. Colóquela antes de tomar una preforma fría.", 2.5f);
                return;
            }

            AudioManager?.PlayClick();
            OperatorController.HoldColdPreform(handSide);
            HudController?.ShowAlert("Preforma fría tomada. Colóquela en un husillo vacío ([Clic] recta, [R] torcida).", 3.0f);
        }

        private void HandleSpindleInteract(int spindleIndex, HandSide handSide, bool loadCrooked)
        {
            if (OvenSystem == null)
            {
                return;
            }

            if (OperatorController.CurrentHeldKind == HeldItemKind.ColdPreform)
            {
                if (OvenSystem.LoadColdPreformOntoSpindle(spindleIndex, loadCrooked))
                {
                    AudioManager?.PlayClick();
                    OperatorController.ClearHeldItem();
                }
                else
                {
                    HudController?.ShowAlert("Ese husillo ya tiene una preforma cargada.", 2.2f);
                }

                return;
            }

            if (OperatorController.CurrentHeldKind != HeldItemKind.None)
            {
                HudController?.ShowAlert("Coloque la pieza actual en el molde o en clasificación antes de tomar otra.", 2.5f);
                return;
            }

            PreformThermalData taken = OvenSystem.TakePreformFromSpindle(spindleIndex, out bool wasJammed);
            if (taken == null)
            {
                if (OvenSystem.LoadColdPreformOntoSpindle(spindleIndex, loadCrooked))
                {
                    AudioManager?.PlayClick();
                }

                return;
            }

            if (taken.AverageTemp >= 55f && !OperatorController.ThermalGlovesEquipped)
            {
                taken.HandledWithoutGloves = true;
                TutorialManager?.ApplySafetyPenalty(25);
                AudioManager?.PlayAlarm();
                OperatorController.TriggerCameraShake(0.35f);
                HudController?.ShowAlert("ALERTA DE QUEMADURA: Manipuló preforma caliente SIN GUANTES (-25 pts Seguridad). Presione [G].", 5.0f);
            }
            else
            {
                AudioManager?.PlayClick();
            }

            if (wasJammed)
            {
                HudController?.ShowAlert("Preforma atascada y quemada retirada del horno. Deséchela en DESCARTE.", 4.0f);
            }

            OperatorController.HoldHotPreform(taken, handSide);
        }

        private void HandleMoldInteract(HandSide handSide)
        {
            if (BlowMolder == null)
            {
                return;
            }

            if (BlowMolder.HasFinishedBottle && OperatorController.CurrentHeldKind == HeldItemKind.None)
            {
                HandleTakeFinishedBottle(handSide);
                return;
            }

            if (BlowMolder.HasLoadedPreform && !BlowMolder.HasFinishedBottle && OperatorController.CurrentHeldKind == HeldItemKind.None)
            {
                bool hasPlantFault = FaultHighlighter != null && FaultHighlighter.HasAnyActiveFault;
                if (BlowMolder.CanExtractLoadedPreform(hasPlantFault, out string blockReason))
                {
                    PreformThermalData extracted = BlowMolder.ExtractLoadedPreform();
                    if (extracted != null)
                    {
                        if (extracted.AverageTemp >= 55f && !OperatorController.ThermalGlovesEquipped)
                        {
                            extracted.HandledWithoutGloves = true;
                            TutorialManager?.ApplySafetyPenalty(25);
                            AudioManager?.PlayAlarm();
                            OperatorController.TriggerCameraShake(0.35f);
                            HudController?.ShowAlert("ALERTA DE QUEMADURA: Retiró una preforma caliente del molde SIN GUANTES (-25 pts). Presione [G].", 5.0f);
                        }
                        else
                        {
                            AudioManager?.PlayClick();
                            HudController?.ShowAlert($"Preforma retirada del molde ({blockReason}). Deposítela en PREFORMAS ENFRIADAS.", 4.5f);
                        }

                        OperatorController.HoldHotPreform(extracted, handSide);
                    }

                    return;
                }

                HudController?.ShowAlert("El molde ya contiene una preforma lista. Inicie el ciclo bimanual L+R (o retírela si ocurre una falla o se enfría).", 3.5f);
                return;
            }

            if (OperatorController.CurrentHeldKind == HeldItemKind.HotPreform || OperatorController.CurrentHeldKind == HeldItemKind.ColdPreform)
            {
                PreformThermalData data = OperatorController.HeldPreformData;
                if (BlowMolder.LoadPreformIntoMold(data))
                {
                    AudioManager?.PlaySwitch();
                    OperatorController.ReleaseHeldPreform();
                    HudController?.ShowAlert($"Preforma colocada en molde ({data.TransferElapsedSeconds:0.1}s, {data.AverageTemp:0.0} C). Inicie ciclo bimanual L+R.", 3.5f);
                }
            }
            else
            {
                HudController?.ShowAlert("Tome primero una preforma caliente del horno LeBao para cargarla en el molde.", 3.0f);
            }
        }

        private void HandleCooledPreformBinInteract()
        {
            if (OperatorController.CurrentHeldKind != HeldItemKind.HotPreform && OperatorController.CurrentHeldKind != HeldItemKind.ColdPreform)
            {
                HudController?.ShowAlert("Sostenga una preforma enfriada o retirada del molde para depositarla aquí.", 2.8f);
                return;
            }

            PreformThermalData data = OperatorController.HeldPreformData;
            if (data != null && data.IsBurned)
            {
                HudController?.ShowAlert("Esta preforma está quemada por atasco: descártela en la estación DESCARTE (roja).", 3.5f);
                return;
            }

            OperatorController.ReleaseHeldPreform();
            SpawnCooledPreformVisualInBin();
            AudioManager?.PlaySuccess();
            HudController?.ShowAlert($"Preforma enfriada depositada para reproceso (Total en bandeja: {cooledPreformCount}).", 3.2f);
        }

        private void SpawnCooledPreformVisualInBin()
        {
            int idx = cooledPreformCount++;
            if (CooledPreformDropPoint == null)
            {
                return;
            }

            while (cooledPreformVisuals.Count >= MaxVisibleCooledPreforms)
            {
                GameObject oldest = cooledPreformVisuals.Dequeue();
                if (oldest != null)
                {
                    Destroy(oldest);
                }
            }

            GameObject preformObj = CreateDisplayPreformVisual(CooledPreformDropPoint);
            int slot = idx % MaxVisibleCooledPreforms;
            int col = slot % 4;
            int row = (slot / 4) % 3;
            preformObj.transform.localPosition = new Vector3((col - 1.5f) * 0.15f, 0.07f, (row - 1f) * 0.15f);
            preformObj.transform.localRotation = Quaternion.Euler(90f, (idx * 29f) % 360f, 0f);
            preformObj.transform.localScale = Vector3.one * 0.85f;
            cooledPreformVisuals.Enqueue(preformObj);
        }

        private GameObject CreateDisplayPreformVisual(Transform parentAnchor)
        {
            GameObject preformObj;
            GameObject template = OperatorController != null ? OperatorController.HeldPreformTemplate : null;
            if (template == null && BlowMolder != null)
            {
                template = BlowMolder.SamplePreformReference;
            }

            if (template != null)
            {
                preformObj = Instantiate(template, parentAnchor);
                preformObj.SetActive(true);
                Collider[] cols = preformObj.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++)
                {
                    Destroy(cols[i]);
                }

                SimulatorInteractable[] ints = preformObj.GetComponentsInChildren<SimulatorInteractable>(true);
                for (int i = 0; i < ints.Length; i++)
                {
                    Destroy(ints[i]);
                }
            }
            else
            {
                preformObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(preformObj.GetComponent<Collider>());
                preformObj.transform.SetParent(parentAnchor, false);
                preformObj.transform.localScale = new Vector3(0.05f, 0.11f, 0.05f);
            }

            return preformObj;
        }

        private void HandleTakeFinishedBottle(HandSide handSide)
        {
            if (OperatorController.CurrentHeldKind != HeldItemKind.None)
            {
                HudController?.ShowAlert("Deposite primero la pieza actual.", 2.5f);
                return;
            }

            GameObject bottle = BlowMolder.TakeFinishedBottle(out BottleInspectionResult result);
            if (bottle == null)
            {
                return;
            }

            AudioManager?.PlayClick();
            OperatorController.HoldFinishedBottle(bottle, result, handSide);
            HudController?.ShowAlert("Bidón retirado del molde. Inspeccione y deposite en estación APTO o DESCARTE.", 4.0f);
        }

        private void HandleClassifyBottle(bool classifyAsApproved)
        {
            if (!classifyAsApproved && (OperatorController.CurrentHeldKind == HeldItemKind.HotPreform || OperatorController.CurrentHeldKind == HeldItemKind.ColdPreform))
            {
                bool wasBurned = OperatorController.HeldPreformData != null && OperatorController.HeldPreformData.IsBurned;
                OperatorController.ClearHeldItem();
                discardedPreformCount++;

                if (ScrapBinDropPoint != null)
                {
                    GameObject scrapPreform = CreateDisplayPreformVisual(ScrapBinDropPoint);
                    PlaceVisualInStationQueue(scrapPreform, false, true);
                }

                AudioManager?.PlaySuccess();
                if (wasBurned)
                {
                    TutorialManager?.RegisterBurnedScrapUnit();
                    HudController?.ShowAlert($"Preforma quemada descartada correctamente (Total descartes: {scrapVisualCount}).", 3.0f);
                }
                else
                {
                    HudController?.ShowAlert($"Preforma desechada en DESCARTE sin límite de espacio (Total descartes: {scrapVisualCount}).", 3.0f);
                }

                return;
            }

            if (OperatorController.CurrentHeldKind != HeldItemKind.FinishedBottle)
            {
                HudController?.ShowAlert("Sostenga un bidón terminado para clasificarlo en esta estación.", 2.5f);
                return;
            }

            BottleInspectionResult result = OperatorController.ReleaseHeldBottle(out GameObject bottleObj);
            if (result == null)
            {
                return;
            }

            PlaceVisualInStationQueue(bottleObj, classifyAsApproved, false);
            TutorialManager?.NotifyBottleClassified(result, classifyAsApproved);

            if (result.IsApproved == classifyAsApproved)
            {
                AudioManager?.PlaySuccess();
            }
            else
            {
                AudioManager?.PlayAlarm();
            }

            OperatorController.SetModalPaused(true);
            HudController?.ShowDiagnostic(result, classifyAsApproved, TutorialManager);
        }

        private void PlaceVisualInStationQueue(GameObject itemObj, bool approved, bool isPreform)
        {
            if (itemObj == null)
            {
                return;
            }

            Transform anchor = approved ? ApprovedBinDropPoint : ScrapBinDropPoint;
            Queue<GameObject> queue = approved ? approvedBinVisuals : scrapBinVisuals;
            int idx = approved ? approvedVisualCount++ : scrapVisualCount++;
            if (anchor == null)
            {
                Destroy(itemObj);
                return;
            }

            while (queue.Count >= MaxVisibleBottlesPerStation)
            {
                GameObject oldest = queue.Dequeue();
                if (oldest != null)
                {
                    Destroy(oldest);
                }
            }

            itemObj.transform.SetParent(anchor, false);
            int slot = idx % MaxVisibleBottlesPerStation;
            int col = slot % 3;
            int row = (slot / 3) % 3;
            if (isPreform)
            {
                itemObj.transform.localPosition = new Vector3((col - 1) * 0.24f, 0.08f, (row - 1) * 0.24f);
                itemObj.transform.localRotation = Quaternion.Euler(90f, (idx * 37f) % 360f, 0f);
                itemObj.transform.localScale = Vector3.one * 0.85f;
            }
            else
            {
                itemObj.transform.localPosition = new Vector3((col - 1) * 0.26f, 0.24f, (row - 1) * 0.26f);
                itemObj.transform.localRotation = Quaternion.identity;
                itemObj.transform.localScale = Vector3.one * 0.62f;
            }

            queue.Enqueue(itemObj);
        }

        private void HandleBf541KeyInteract(SimulatorInteractable target)
        {
            if (BlowMolder == null)
            {
                return;
            }

            if (target.Identifier == "CTRL")
            {
                BlowMolder.PressBf541CtrlKey(target.SubIndex);
            }
            else if (target.Identifier == "SET")
            {
                BlowMolder.PressBf541SetKey(target.ZoneIndex, target.SubIndex);
            }
            else if (target.Identifier == "MAN")
            {
                BlowMolder.PressBf541ManKey(target.ZoneIndex, target.SubIndex);
            }
        }

        private void HandlePressureGaugeInteract()
        {
            if (BlowMolder == null)
            {
                return;
            }

            BlowMolder.InspectOrAdjustPneumatics(false);
            string status = BlowMolder.ArePneumaticsValid()
                ? "NEUMATICA OK"
                : "FUERA DE RANGO (use Valvula Reguladora)";
            HudController?.ShowAlert($"Lectura Neumática: Baja {BlowMolder.LowPressureMpa:0.2} MPa | Alta {BlowMolder.HighPressureMpa:0.2} MPa -> {status}", 4.0f);
        }

        private void HandleGlovesToggled(bool equipped)
        {
            AudioManager?.PlaySwitch();
            HudController?.ShowAlert(
                equipped
                    ? "Guantes térmicos EPP equipados."
                    : "Guantes térmicos retirados. Precaución con preformas calientes.",
                2.5f);
        }

        private void HandleModeToggle()
        {
            AudioManager?.PlayClick();
            TutorialManager?.ToggleMode();
            string modeLabel = TutorialManager != null && TutorialManager.CurrentMode == SimulationMode.GuidedTutorial
                ? "Modo Tutorial Guiado activado."
                : "Jornada Normal activada: produzca bidones y atienda incidentes en planta.";
            HudController?.ShowAlert(modeLabel, 3.0f);
        }

        private void HandleSkipTutorialClicked()
        {
            AudioManager?.PlayClick();
            TutorialManager?.SkipTutorial();
        }

        private void HandleNextTutorialStepClicked()
        {
            AudioManager?.PlayClick();
            TutorialManager?.AdvanceCurrentStepManually();
        }

        private void HandleTutorialStepEntered(TutorialStep step)
        {
            if (TutorialManager == null || TutorialManager.CurrentMode != SimulationMode.GuidedTutorial)
            {
                return;
            }

            switch (step)
            {
                case TutorialStep.FaultLowPressure:
                    OvenSystem?.PrepareReadyForNormalShift();
                    FaultHighlighter?.ClearIncidentFlags();
                    BlowMolder?.InjectLowAirPressureFault();
                    TutorialManager.MarkStepFaultInjected();
                    HudController?.ShowAlert("TUTORIAL FALLA 1: Baja Presión Alta simulada (zona en ROJO). Calibre la Válvula Neumática.", 5.0f);
                    break;

                case TutorialStep.FaultPidSpread:
                    BlowMolder?.RestoreOptimalPneumatics();
                    FaultHighlighter?.ClearIncidentFlags();
                    OvenSystem?.InjectPidMiscalibration(false);
                    AudioManager?.PlayAlarm();
                    TutorialManager.MarkStepFaultInjected();
                    HudController?.ShowAlert("TUTORIAL FALLA 2: Descalibración PID simulada (zona en ROJO). Equilibre las 12 zonas en el Panel PID.", 5.0f);
                    break;

                case TutorialStep.FaultPidOverheat:
                    BlowMolder?.RestoreOptimalPneumatics();
                    FaultHighlighter?.ClearIncidentFlags();
                    OvenSystem?.InjectPidMiscalibration(true);
                    AudioManager?.PlayAlarm();
                    TutorialManager.MarkStepFaultInjected();
                    HudController?.ShowAlert("TUTORIAL FALLA 3: Sobrecalentamiento PID (>135 C) en ROJO. Baje la temperatura a 105-110 C.", 5.0f);
                    break;

                case TutorialStep.FaultUnderheatPearlescence:
                    BlowMolder?.RestoreOptimalPneumatics();
                    FaultHighlighter?.ClearIncidentFlags();
                    OvenSystem?.InjectPidUnderheatFault();
                    AudioManager?.PlayAlarm();
                    TutorialManager.MarkStepFaultInjected();
                    HudController?.ShowAlert("TUTORIAL FALLA 4: Subcalentamiento (<85 C) en ROJO. Suba el Panel PID a 105-110 C.", 5.0f);
                    break;

                case TutorialStep.FaultOvenJam:
                    BlowMolder?.RestoreOptimalPneumatics();
                    OvenSystem?.PrepareReadyForNormalShift();
                    FaultHighlighter?.ClearIncidentFlags();
                    OvenSystem?.TriggerJamOnFrontmostSpindle();
                    TutorialManager.MarkStepFaultInjected();
                    HudController?.ShowAlert("TUTORIAL FALLA 5: Atasco en Horno (zona en ROJO). Retire la preforma quemada y descártela.", 5.0f);
                    break;

                case TutorialStep.FaultTransferAndHumanErrors:
                    OvenSystem?.PrepareReadyForNormalShift();
                    BlowMolder?.RestoreOptimalPneumatics();
                    FaultHighlighter?.ClearIncidentFlags();
                    AudioManager?.PlaySuccess();
                    TutorialManager.MarkStepFaultInjected();
                    HudController?.ShowAlert("TUTORIAL FINAL: Revise las causas de demora/errores humanos y haga clic en INICIAR JORNADA (Alt para cursor).", 6.0f);
                    break;
            }
        }

        private void HandleTutorialSkippedOrCompleted()
        {
            OvenSystem?.PrepareReadyForNormalShift();
            BlowMolder?.RestoreOptimalPneumatics();
            BlowMolder?.SetAutoModeSilently(true);
            OperatorController?.EquipThermalGlovesIfNeeded();
            FaultHighlighter?.ClearIncidentFlags();
            ShiftClockManager?.ResetEventTimerForShiftStart();
            AudioManager?.PlaySuccess();

            if (OperatorController != null && !OperatorController.IsModalPaused)
            {
                OperatorController.SetCursorUnlocked(false);
            }

            HudController?.ShowAlert("JORNADA NORMAL INICIADA: Produzca bidones y corrija cualquier falla resaltada en ROJO.", 5.0f);
        }

        private void HandleShiftIncidentTriggered(string title, string alertMessage)
        {
            AudioManager?.PlayAlarm();
            HudController?.ShowAlert(alertMessage, 6.5f);
        }

        private void HandleAudioMuteToggle()
        {
            if (AudioManager == null)
            {
                return;
            }

            AudioManager.ToggleMute();
            HudController?.ShowAlert(
                AudioManager.IsMuted ? "Audio industrial silenciado [M]." : "Audio industrial activado [M].",
                2.0f);
        }

        private void HandleFaultShortcut(int shortcutIndex)
        {
            if (shortcutIndex == 1)
            {
                InjectLowPressureFault();
            }
            else if (shortcutIndex == 2)
            {
                if (nextPidFaultIsOverheat)
                {
                    InjectPidOverheatFault();
                }
                else
                {
                    InjectPidSpreadFault();
                }

                nextPidFaultIsOverheat = !nextPidFaultIsOverheat;
            }
            else if (shortcutIndex == 3)
            {
                InjectJamFault();
            }
            else if (shortcutIndex == 4)
            {
                RestoreAllOptimal();
            }
            else if (shortcutIndex == 5)
            {
                InjectNeckOverheatFault();
            }
            else if (shortcutIndex == 6)
            {
                InjectBaseScorchFault();
            }
        }

        private void InjectNeckOverheatFault()
        {
            OvenSystem?.InjectNeckOverheatFault();
            AudioManager?.PlayAlarm();
        }

        private void InjectBaseScorchFault()
        {
            OvenSystem?.InjectBaseScorchFault();
            AudioManager?.PlayAlarm();
        }

        private void InjectLowPressureFault()
        {
            BlowMolder?.InjectLowAirPressureFault();
        }

        private void InjectPidSpreadFault()
        {
            OvenSystem?.InjectPidMiscalibration(false);
            AudioManager?.PlayAlarm();
        }

        private void InjectPidOverheatFault()
        {
            OvenSystem?.InjectPidMiscalibration(true);
            AudioManager?.PlayAlarm();
        }

        private void InjectJamFault()
        {
            OvenSystem?.TriggerJamOnFrontmostSpindle();
        }

        private void RestoreAllOptimal()
        {
            OvenSystem?.RestoreOptimalThermalConditions();
            BlowMolder?.RestoreOptimalPneumatics();
            FaultHighlighter?.ClearIncidentFlags();
            AudioManager?.PlaySuccess();
            HudController?.ShowAlert("Condiciones óptimas restauradas (PID 108 C | Baja 0.90 MPa | Alta 3.00 MPa).", 3.5f);
        }

        private void HandleTransferCoolingWarning()
        {
            AudioManager?.PlayAlarm();
            HudController?.ShowAlert("DEMORA EN TRASPASO (>6s): La preforma sufre enfriamiento asimétrico. Colóquela de inmediato en el molde.", 4.0f);
        }

        private void HandlePreformJammed(int spindleIndex)
        {
            AudioManager?.PlayAlarm();
            TutorialManager?.ApplySafetyPenalty(10);
        }

        private void HandleBimanualViolation()
        {
            TutorialManager?.ApplySafetyPenalty(10);
        }

        private void HandleBlowoutOccurred()
        {
            OperatorController?.TriggerCameraShake(0.65f);
            TutorialManager?.ApplySafetyPenalty(10);
        }

        private void HandleCycleFinished(BottleInspectionResult result)
        {
            if (result != null && result.IsApproved)
            {
                AudioManager?.PlaySuccess();
                HudController?.ShowAlert("Ciclo finalizado: Retire el bidón del molde y clasifíquelo en estación APTO o DESCARTE.", 4.5f);
            }
            else
            {
                AudioManager?.PlayAlarm();
                HudController?.ShowAlert("Ciclo finalizado con posible defecto: Retire el bidón, inspecciónelo y clasifique en DESCARTE.", 4.5f);
            }
        }

        private void HandleDiagnosticClosed()
        {
            OperatorController?.SetModalPaused(false);
        }

        private void HandleAlert(string msg)
        {
            HudController?.ShowAlert(msg, 4.5f);
        }

        private void BuildHoverText(SimulatorInteractable target, out string title, out string hint)
        {
            title = string.Empty;
            hint = string.Empty;
            if (target == null)
            {
                return;
            }

            title = target.DisplayName;
            hint = target.ActionHint;

            if ((target.Type == InteractableType.PidButton || target.Type == InteractableType.PidPanel)
                && OvenSystem != null && target.ZoneIndex >= 0 && target.ZoneIndex < 12)
            {
                PidZoneRuntime z = OvenSystem.PidZones[target.ZoneIndex];
                if (z != null)
                {
                    title = $"PID Zona {z.ZoneLetter} (PV: {z.ProcessValue:0.0} C | SV: {z.SetValue:0.0} C)";
                    hint = "[E] Abrir Panel 2D de Configuración de Temperaturas (12 Zonas)";
                }
            }
            else if (target.Type == InteractableType.PreformSpindle && OvenSystem != null)
            {
                title = OvenSystem.GetSpindleTooltip(target.ZoneIndex);
                hint = OperatorController.CurrentHeldKind == HeldItemKind.ColdPreform
                    ? "[Clic Izq/Der] Cargar preforma recta | [R] Cargar torcida"
                    : "[Clic Izq] Tomar con Brazo Izq | [Clic Der] Tomar con Brazo Der";
            }
            else if (target.Type == InteractableType.BlowStartButton)
            {
                title = target.SubIndex == 0 ? "Botón Verde Izquierdo (Brazo L)" : "Botón Verde Derecho (Brazo R)";
                hint = "[Mantener Clic Izq + Clic Der] Arranque bimanual con ambos brazos";
            }
            else if (target.Type == InteractableType.PressureGauge && BlowMolder != null)
            {
                title = target.SubIndex == 0
                    ? $"Manómetro Baja Presión: {BlowMolder.LowPressureMpa:0.2} MPa (Óptimo 0.8-1.0)"
                    : $"Manómetro Alta Presión: {BlowMolder.HighPressureMpa:0.2} MPa (Óptimo 2.5-3.5)";
                hint = "[E] Verificar lectura de presión neumática";
            }
            else if (target.Type == InteractableType.PressureRegulator)
            {
                hint = "[E] Verificar y calibrar presiones (LP 0.90 / HP 3.00 MPa)";
            }
            else if (target.Type == InteractableType.OvenKnob && OvenSystem != null)
            {
                bool on = target.SubIndex == 1 ? OvenSystem.HeatersEnabled : OvenSystem.ConveyorEnabled;
                string state = on ? "ENCENDIDO" : "APAGADO";
                title = target.SubIndex == 1 ? $"Perilla 1 Calefactores IR [{state}]" : $"Perilla 2 Cadena Transportadora [{state}]";
                hint = target.SubIndex == 1
                    ? "[E] Encender / Apagar calefactores infrarrojos"
                    : "[E] Encender / Apagar cadena transportadora";
            }
            else if (target.Type == InteractableType.EmergencyStopButton)
            {
                hint = "[E] Activar o liberar Parada de Emergencia (STOP)";
            }
            else if (target.Type == InteractableType.Bf541Key)
            {
                hint = "[E] Pulsar tecla del controlador BF541";
            }
            else if (target.Type == InteractableType.PpeGloveStation)
            {
                hint = "[E] o tecla [G] para equipar guantes térmicos EPP";
            }
            else if (target.Type == InteractableType.CooledPreformBin)
            {
                title = $"Bandeja de Preformas Enfriadas ({cooledPreformCount} depositadas - Ilimitado)";
                hint = OperatorController.CurrentHeldKind == HeldItemKind.HotPreform || OperatorController.CurrentHeldKind == HeldItemKind.ColdPreform
                    ? "[Clic Izq/Der] Depositar preforma enfriada para reproceso"
                    : "Capacidad ilimitada para dejar preformas enfriadas o retiradas";
            }
            else if (target.Type == InteractableType.ClassificationScrapBin)
            {
                title = $"Estación DESCARTE ({scrapVisualCount} desechados - Capacidad Ilimitada)";
                hint = "[Clic Izq/Der] Desechar bidón defectuoso o cualquier preforma";
            }
            else if (target.Type == InteractableType.ClassificationApprovedBin)
            {
                title = $"Estación APTO ({approvedVisualCount} conformes - Capacidad Ilimitada)";
                hint = "[Clic Izq/Der] Depositar bidón conforme para diagnóstico";
            }
            else if (target.Type == InteractableType.MoldStation && BlowMolder != null)
            {
                if (BlowMolder.HasFinishedBottle)
                {
                    title = "Molde L-BS511 [Bidón Terminado]";
                    hint = "[Clic Izq/Der] Retirar bidón terminado del molde";
                }
                else if (BlowMolder.HasLoadedPreform && OperatorController.CurrentHeldKind == HeldItemKind.None)
                {
                    bool hasPlantFault = FaultHighlighter != null && FaultHighlighter.HasAnyActiveFault;
                    if (BlowMolder.CanExtractLoadedPreform(hasPlantFault, out string reason))
                    {
                        title = $"Molde L-BS511 [Preforma bloqueada: {reason}]";
                        hint = "[Clic Izq/Der] Retirar preforma del molde y llevar a Preformas Enfriadas";
                    }
                    else
                    {
                        PreformThermalData snap = BlowMolder.GetLoadedPreformSnapshot();
                        float temp = snap != null ? snap.AverageTemp : 105f;
                        title = $"Molde L-BS511 [Preforma cargada: {temp:0.0} C]";
                        hint = "Inicie ciclo bimanual con Botones Verdes L+R";
                    }
                }
            }
        }
    }
}
