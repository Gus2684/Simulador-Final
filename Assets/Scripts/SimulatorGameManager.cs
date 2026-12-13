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

        public Transform PpeStationTarget;
        public Transform PneumaticTarget;
        public Transform OvenPidPanelTarget;
        public Transform ApprovedBinDropPoint;
        public Transform ScrapBinDropPoint;

        private int approvedVisualCount;
        private int scrapVisualCount;
        private bool nextPidFaultIsOverheat;

        private void Awake()
        {
            if (BlowMolder != null)
            {
                BlowMolder.ConfigureServices(QualityEvaluator, AudioManager);
            }

            if (TemperaturePanel != null)
            {
                TemperaturePanel.Initialize(OvenSystem, AudioManager);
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
                HudController.OnFaultJamClicked += InjectJamFault;
                HudController.OnFaultRestoreClicked += RestoreAllOptimal;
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
                HudController.OnFaultJamClicked -= InjectJamFault;
                HudController.OnFaultRestoreClicked -= RestoreAllOptimal;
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
                HudController.RefreshHud(TutorialManager, OperatorController, AudioManager, title, hint);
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
                        TutorialArrow.SetTarget(PpeStationTarget.position, "GUANTES [G]", 0.42f);
                    }
                    else
                    {
                        TutorialArrow.Hide();
                    }

                    break;

                case TutorialStep.PneumaticCheck:
                    if (BlowMolder != null && BlowMolder.IsEmergencyStopPressed && BlowMolder.EmergencyStopButton != null)
                    {
                        TutorialArrow.SetTarget(BlowMolder.EmergencyStopButton.position, "LIBERAR STOP", 0.24f);
                    }
                    else if (PneumaticTarget != null)
                    {
                        TutorialArrow.SetTarget(PneumaticTarget.position, "NEUMATICA", 0.30f);
                    }

                    break;

                case TutorialStep.OvenPowerAndPid:
                    if (OvenSystem != null && !OvenSystem.HeatersEnabled && OvenSystem.Knob1Pivot != null)
                    {
                        TutorialArrow.SetTarget(OvenSystem.Knob1Pivot.position, "PERILLA 1 (IR)", 0.24f);
                    }
                    else if (OvenPidPanelTarget != null)
                    {
                        TutorialArrow.SetTarget(OvenPidPanelTarget.position, "PANEL PID", 0.28f);
                    }

                    break;

                case TutorialStep.WaitThermalAndLoad:
                    if (OvenSystem != null && !OvenSystem.ConveyorEnabled && OvenSystem.Knob2Pivot != null)
                    {
                        TutorialArrow.SetTarget(OvenSystem.Knob2Pivot.position, "PERILLA 2", 0.24f);
                    }
                    else if (OvenSystem != null && OvenSystem.GeneralTempScreen != null)
                    {
                        TutorialArrow.SetTarget(OvenSystem.GeneralTempScreen.transform.position, "ESPERAR PV=SV", 0.26f);
                    }

                    break;

                case TutorialStep.ThermalTransfer:
                    if (OperatorController.CurrentHeldKind == HeldItemKind.HotPreform)
                    {
                        if (BlowMolder != null)
                        {
                            TutorialArrow.SetTarget(BlowMolder.GetMoldCavityWorldPosition(), "MOLDE L-BS511", 0.36f);
                        }
                    }
                    else if (OvenSystem != null)
                    {
                        Transform readySpindle = OvenSystem.GetBestReadySpindleTransform();
                        if (readySpindle != null)
                        {
                            TutorialArrow.SetTarget(readySpindle.position, "PREFORMA LISTA", 0.28f);
                        }
                    }

                    break;

                case TutorialStep.BimanualCycle:
                    if (BlowMolder != null)
                    {
                        if (!BlowMolder.IsAutoMode && BlowMolder.Bf541AutoKeyTransform != null)
                        {
                            TutorialArrow.SetTarget(BlowMolder.Bf541AutoKeyTransform.position, "MODO AUTO", 0.22f);
                        }
                        else if (BlowMolder.CurrentStage == BlowCycleStage.Idle)
                        {
                            if (BlowMolder.IsLeftGreenHeld && !BlowMolder.IsRightGreenHeld && BlowMolder.RightGreenButton != null)
                            {
                                TutorialArrow.SetTarget(BlowMolder.RightGreenButton.position, "CLIC DER", 0.22f);
                            }
                            else if (BlowMolder.IsRightGreenHeld && !BlowMolder.IsLeftGreenHeld && BlowMolder.LeftGreenButton != null)
                            {
                                TutorialArrow.SetTarget(BlowMolder.LeftGreenButton.position, "CLIC IZQ", 0.22f);
                            }
                            else if (BlowMolder.LeftGreenButton != null && BlowMolder.RightGreenButton != null)
                            {
                                Vector3 mid = (BlowMolder.LeftGreenButton.position + BlowMolder.RightGreenButton.position) * 0.5f;
                                TutorialArrow.SetTarget(mid, "BIMANUAL L+R", 0.26f);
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
                            TutorialArrow.SetTarget(dest.position, lbl, 0.42f);
                        }
                    }
                    else if (BlowMolder != null)
                    {
                        Transform bottleTf = BlowMolder.GetCurrentBottleTransform();
                        if (bottleTf != null)
                        {
                            TutorialArrow.SetTarget(bottleTf.position, "RETIRAR BIDON", 0.36f);
                        }
                    }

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

            if (OperatorController.CurrentHeldKind == HeldItemKind.HotPreform || OperatorController.CurrentHeldKind == HeldItemKind.ColdPreform)
            {
                PreformThermalData data = OperatorController.HeldPreformData;
                if (BlowMolder.LoadPreformIntoMold(data))
                {
                    AudioManager?.PlaySwitch();
                    OperatorController.ReleaseHeldPreform();
                    OvenSystem?.ReplenishEmptySpindles();
                    HudController?.ShowAlert($"Preforma colocada en molde ({data.TransferElapsedSeconds:0.1}s, {data.AverageTemp:0.0} C). Inicie ciclo bimanual L+R.", 3.5f);
                }
            }
            else
            {
                HudController?.ShowAlert("Tome primero una preforma caliente del horno LeBao para cargarla en el molde.", 3.0f);
            }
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
            if (OperatorController.CurrentHeldKind == HeldItemKind.HotPreform && OperatorController.HeldPreformData != null && OperatorController.HeldPreformData.IsBurned)
            {
                if (!classifyAsApproved)
                {
                    AudioManager?.PlaySuccess();
                    OperatorController.ClearHeldItem();
                    HudController?.ShowAlert("Preforma quemada descartada correctamente.", 3.0f);
                    return;
                }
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

            PlaceClassifiedBottleInStation(bottleObj, classifyAsApproved);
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

        private void PlaceClassifiedBottleInStation(GameObject bottleObj, bool approved)
        {
            if (bottleObj == null)
            {
                return;
            }

            Transform anchor = approved ? ApprovedBinDropPoint : ScrapBinDropPoint;
            int idx = approved ? approvedVisualCount++ : scrapVisualCount++;
            if (anchor == null)
            {
                Destroy(bottleObj);
                return;
            }

            bottleObj.transform.SetParent(anchor, false);
            int col = idx % 3;
            int row = (idx / 3) % 3;
            bottleObj.transform.localPosition = new Vector3((col - 1) * 0.28f, 0.25f, (row - 1) * 0.28f);
            bottleObj.transform.localRotation = Quaternion.identity;
            bottleObj.transform.localScale = Vector3.one * 0.65f;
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
                : "Modo Evaluación Libre activado.";
            HudController?.ShowAlert(modeLabel, 2.5f);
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
            OvenSystem?.TriggerJamOnSpindle(1);
        }

        private void RestoreAllOptimal()
        {
            OvenSystem?.RestoreOptimalThermalConditions();
            BlowMolder?.RestoreOptimalPneumatics();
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
                    hint = "[Clic Izq/Der] Abrir Panel 2D de Configuración de Temperaturas (12 Zonas)";
                }
            }
            else if (target.Type == InteractableType.PreformSpindle && OvenSystem != null)
            {
                title = OvenSystem.GetSpindleTooltip(target.ZoneIndex);
                hint = OperatorController.CurrentHeldKind == HeldItemKind.ColdPreform
                    ? "[Clic Izq/Der] Cargar preforma recta | [R] Cargar torcida"
                    : "[Clic Izq] Tomar con Mano Izq | [Clic Der] Tomar con Mano Der";
            }
            else if (target.Type == InteractableType.BlowStartButton)
            {
                title = target.SubIndex == 0 ? "Botón Verde Izquierdo (Mano L)" : "Botón Verde Derecho (Mano R)";
                hint = "Mantener Clic Izq en Izq + Clic Der en Der (o ambos clics frente al tablero)";
            }
            else if (target.Type == InteractableType.PressureGauge && BlowMolder != null)
            {
                title = target.SubIndex == 0
                    ? $"Manómetro Baja Presión: {BlowMolder.LowPressureMpa:0.2} MPa (Óptimo 0.8-1.0)"
                    : $"Manómetro Alta Presión: {BlowMolder.HighPressureMpa:0.2} MPa (Óptimo 2.5-3.5)";
            }
            else if (target.Type == InteractableType.OvenKnob && OvenSystem != null)
            {
                bool on = target.SubIndex == 1 ? OvenSystem.HeatersEnabled : OvenSystem.ConveyorEnabled;
                string state = on ? "ENCENDIDO" : "APAGADO";
                title = target.SubIndex == 1 ? $"Perilla 1 Calefactores IR [{state}]" : $"Perilla 2 Cadena Transportadora [{state}]";
            }
        }
    }
}
