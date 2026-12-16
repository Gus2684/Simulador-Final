using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LeBaoSimulator
{
    public class SimulatorHudController : MonoBehaviour
    {
        public TMP_Text ModeBadgeText;
        public TMP_Text StepBadgeText;
        public TMP_Text StepTitleText;
        public TMP_Text StepInstructionText;
        public TMP_Text StepControlsText;
        public Image StepProgressFill;

        public TMP_Text ScoreSummaryText;
        public TMP_Text GlovesStatusText;
        public TMP_Text AudioStatusText;
        public GameObject TransferTimerPanel;
        public TMP_Text TransferTimerText;
        public Image TransferTimerBar;

        public GameObject ShiftClockPanel;
        public TMP_Text ShiftClockTimeText;
        public TMP_Text ShiftClockSubtitleText;

        public GameObject TutorialActionsRow;
        public Button NextTutorialStepButton;
        public TMP_Text NextTutorialStepButtonText;
        public Button SkipTutorialButton;

        public Image CrosshairImage;
        public Image LeftHandReticleBg;
        public TMP_Text LeftHandReticleText;
        public Image RightHandReticleBg;
        public TMP_Text RightHandReticleText;
        public GameObject CenterKeyEBadge;

        public GameObject InteractionPromptPanel;
        public TMP_Text InteractionTitleText;
        public TMP_Text InteractionHintText;
        public TMP_Text ControlsFooterText;

        public GameObject AlertBannerPanel;
        public TMP_Text AlertBannerText;

        public GameObject DiagnosticModalPanel;
        public TMP_Text DiagnosticTitleText;
        public TMP_Text DiagnosticBodyText;
        public TMP_Text DiagnosticTelemetryText;
        public Button DiagnosticContinueButton;

        public Button FaultDropdownToggleButton;
        public TMP_Text FaultDropdownToggleText;
        public GameObject FaultDropdownContent;

        public Button FaultLowPressureButton;
        public Button FaultPidMismatchButton;
        public Button FaultOverheatButton;
        public Button FaultNeckOverheatButton;
        public Button FaultBaseScorchButton;
        public Button FaultJamButton;
        public Button FaultRestoreButton;

        public event Action OnDiagnosticClosed;
        public event Action OnFaultLowPressureClicked;
        public event Action OnFaultPidMismatchClicked;
        public event Action OnFaultOverheatClicked;
        public event Action OnFaultNeckOverheatClicked;
        public event Action OnFaultBaseScorchClicked;
        public event Action OnFaultJamClicked;
        public event Action OnFaultRestoreClicked;
        public event Action OnSkipTutorialClicked;
        public event Action OnNextTutorialStepClicked;

        private float alertHideTimer;
        private bool isFaultDropdownOpen;

        private static readonly Color BidonPanelBg = new Color(0.26f, 0.72f, 0.96f, 0.28f);
        private static readonly Color BidonPanelBorder = new Color(0.68f, 0.93f, 1.0f, 0.80f);
        private static readonly Color BidonHeaderBg = new Color(0.30f, 0.76f, 0.98f, 0.44f);
        private static readonly Color BidonButtonBg = new Color(0.36f, 0.80f, 0.99f, 0.36f);
        private static readonly Color BidonButtonHighlight = new Color(0.52f, 0.89f, 1.0f, 0.56f);
        private static readonly Color BidonButtonPressed = new Color(0.20f, 0.64f, 0.90f, 0.52f);
        private static readonly Color BidonButtonBorder = new Color(0.74f, 0.95f, 1.0f, 0.76f);

        private void Start()
        {
            EnsureRuntimeUiUpgrades();
            BindAllButtons();

            if (AlertBannerPanel != null)
            {
                AlertBannerPanel.SetActive(false);
            }

            if (DiagnosticModalPanel != null)
            {
                DiagnosticModalPanel.SetActive(false);
            }

            if (TransferTimerPanel != null)
            {
                TransferTimerPanel.SetActive(false);
            }

            SetFaultDropdownOpen(false);
        }

        private void BindAllButtons()
        {
            if (DiagnosticContinueButton != null)
            {
                DiagnosticContinueButton.onClick.RemoveAllListeners();
                DiagnosticContinueButton.onClick.AddListener(() =>
                {
                    HideDiagnostic();
                    OnDiagnosticClosed?.Invoke();
                });
            }

            if (FaultDropdownToggleButton != null)
            {
                FaultDropdownToggleButton.onClick.RemoveAllListeners();
                FaultDropdownToggleButton.onClick.AddListener(() => SetFaultDropdownOpen(!isFaultDropdownOpen));
            }

            if (FaultLowPressureButton != null)
            {
                FaultLowPressureButton.onClick.RemoveAllListeners();
                FaultLowPressureButton.onClick.AddListener(() => OnFaultLowPressureClicked?.Invoke());
            }

            if (FaultPidMismatchButton != null)
            {
                FaultPidMismatchButton.onClick.RemoveAllListeners();
                FaultPidMismatchButton.onClick.AddListener(() => OnFaultPidMismatchClicked?.Invoke());
            }

            if (FaultOverheatButton != null)
            {
                FaultOverheatButton.onClick.RemoveAllListeners();
                FaultOverheatButton.onClick.AddListener(() => OnFaultOverheatClicked?.Invoke());
            }

            if (FaultNeckOverheatButton != null)
            {
                FaultNeckOverheatButton.onClick.RemoveAllListeners();
                FaultNeckOverheatButton.onClick.AddListener(() => OnFaultNeckOverheatClicked?.Invoke());
            }

            if (FaultBaseScorchButton != null)
            {
                FaultBaseScorchButton.onClick.RemoveAllListeners();
                FaultBaseScorchButton.onClick.AddListener(() => OnFaultBaseScorchClicked?.Invoke());
            }

            if (FaultJamButton != null)
            {
                FaultJamButton.onClick.RemoveAllListeners();
                FaultJamButton.onClick.AddListener(() => OnFaultJamClicked?.Invoke());
            }

            if (FaultRestoreButton != null)
            {
                FaultRestoreButton.onClick.RemoveAllListeners();
                FaultRestoreButton.onClick.AddListener(() => OnFaultRestoreClicked?.Invoke());
            }

            if (SkipTutorialButton != null)
            {
                SkipTutorialButton.onClick.RemoveAllListeners();
                SkipTutorialButton.onClick.AddListener(() => OnSkipTutorialClicked?.Invoke());
            }

            if (NextTutorialStepButton != null)
            {
                NextTutorialStepButton.onClick.RemoveAllListeners();
                NextTutorialStepButton.onClick.AddListener(() => OnNextTutorialStepClicked?.Invoke());
            }
        }

        private void Update()
        {
            if (alertHideTimer > 0f)
            {
                alertHideTimer -= Time.deltaTime;
                if (alertHideTimer <= 0f && AlertBannerPanel != null)
                {
                    AlertBannerPanel.SetActive(false);
                }
            }
        }

        public void SetFaultDropdownOpen(bool open)
        {
            isFaultDropdownOpen = open;
            if (FaultDropdownContent != null)
            {
                FaultDropdownContent.SetActive(open);
            }

            if (FaultDropdownToggleText != null)
            {
                FaultDropdownToggleText.text = open
                    ? "▼  SIMULACION FALLAS (Alt / 1-6)"
                    : "▲  SIMULACION FALLAS (Alt / 1-6)";
            }
        }

        public void RefreshHud(
            TutorialAndScoreManager tutorial,
            FirstPersonOperatorController player,
            IndustrialAudioManager audioManager,
            ShiftClockAndEventsManager clockManager,
            FaultZoneHighlighter faultHighlighter,
            string hoverTitle,
            string hoverHint)
        {
            if (clockManager != null)
            {
                if (ShiftClockTimeText != null)
                {
                    ShiftClockTimeText.text = $"<color=#66EEFF><b>{clockManager.GetFormattedTime()}</b></color>  <size=68%><color=#AADDFF>(x{clockManager.GetSpeedMultiplier()})</color></size>";
                }

                if (ShiftClockSubtitleText != null)
                {
                    ShiftClockSubtitleText.text = $"DIA {clockManager.CurrentDay}  |  {clockManager.GetShiftPeriodLabel()}";
                }
            }

            if (tutorial != null)
            {
                if (ModeBadgeText != null)
                {
                    ModeBadgeText.text = tutorial.CurrentMode == SimulationMode.GuidedTutorial
                        ? "TUTORIAL GUIADO [F]"
                        : "JORNADA NORMAL [F]";
                }

                if (StepBadgeText != null)
                {
                    StepBadgeText.text = tutorial.GetStepCounterLabel();
                }

                if (StepTitleText != null)
                {
                    StepTitleText.text = tutorial.GetCurrentStepTitle();
                }

                if (StepInstructionText != null)
                {
                    string instr = tutorial.GetCurrentStepInstruction();
                    if (tutorial.CurrentMode == SimulationMode.FreeEvaluation && faultHighlighter != null && faultHighlighter.HasAnyActiveFault)
                    {
                        instr += $"\n\n<color=#FF5544><b>FALLA ACTIVA EN PLANTA:</b></color>\n<color=#FFCC88>{faultHighlighter.GetActiveFaultSummary()}</color>";
                    }

                    StepInstructionText.text = instr;
                }

                if (StepControlsText != null)
                {
                    StepControlsText.text = tutorial.GetCurrentStepKeyControls();
                }

                if (StepProgressFill != null)
                {
                    StepProgressFill.fillAmount = tutorial.GetStepProgress01();
                }

                if (TutorialActionsRow != null)
                {
                    bool inTutorial = tutorial.CurrentMode == SimulationMode.GuidedTutorial;
                    if (TutorialActionsRow.activeSelf != inTutorial)
                    {
                        TutorialActionsRow.SetActive(inTutorial);
                    }

                    if (inTutorial && NextTutorialStepButtonText != null)
                    {
                        NextTutorialStepButtonText.text = tutorial.CurrentStep == TutorialStep.FaultTransferAndHumanErrors
                            ? "INICIAR JORNADA"
                            : "SIGUIENTE PASO";
                    }
                }

                if (ScoreSummaryText != null)
                {
                    string faultTag = faultHighlighter != null && faultHighlighter.HasAnyActiveFault
                        ? $"  |  <color=#FF4433><b>FALLAS: {faultHighlighter.ActiveFaultCount}</b></color>"
                        : "  |  <color=#44FF88><b>PLANTA OK</b></color>";

                    ScoreSummaryText.text =
                        $"<b>PRODUCCION DE JORNADA</b>{faultTag}\n" +
                        $"Bidones Hechos: <color=#44FF88><b>{tutorial.ApprovedBottlesCount}</b></color>   |   " +
                        $"Bidones Fallidos: <color=#FF5544><b>{tutorial.ScrapBottlesCount}</b></color>   (Total: {tutorial.TotalBottlesProduced})\n" +
                        $"Seg: <color=#55EEFF><b>{tutorial.SafetyScore}</b></color>  |  " +
                        $"Cal: <color=#44FF88><b>{tutorial.QualityScore}</b></color>  |  " +
                        $"Tiem: <color=#FFCC44><b>{tutorial.TimeScore}</b></color>";
                }
            }

            if (audioManager != null && AudioStatusText != null)
            {
                AudioStatusText.text = audioManager.IsMuted
                    ? "<color=#FF7766><b>AUDIO PLANTA: SILENCIADO [M]</b></color>"
                    : "<color=#55EEFF><b>AUDIO PLANTA: ACTIVO [M]</b></color>";
            }

            if (player != null)
            {
                if (GlovesStatusText != null)
                {
                    GlovesStatusText.text = player.ThermalGlovesEquipped
                        ? "<color=#44FF88><b>EPP GUANTES TERMICOS: EQUIPADOS [G]</b></color>"
                        : "<color=#FF6644><b>EPP GUANTES TERMICOS: SIN EQUIPAR [G]</b></color>";
                }

                bool carryingHot = player.CurrentHeldKind == HeldItemKind.HotPreform && player.HeldPreformData != null;
                if (TransferTimerPanel != null)
                {
                    TransferTimerPanel.SetActive(carryingHot);
                }

                if (carryingHot && TransferTimerText != null)
                {
                    float t = player.HeldPreformData.TransferElapsedSeconds;
                    float temp = player.HeldPreformData.AverageTemp;
                    string col = t <= 4.5f ? "#44FF88" : (t <= 6.0f ? "#FFCC33" : "#FF4433");
                    TransferTimerText.text = $"<color={col}><b>TRASPASO: {t:0.0}s | {temp:0.0} C</b></color>";
                    if (TransferTimerBar != null)
                    {
                        TransferTimerBar.fillAmount = Mathf.Clamp01(1f - (t / 8f));
                        TransferTimerBar.color = t <= 4.5f
                            ? new Color(0.22f, 0.88f, 0.42f, 1f)
                            : (t <= 6.0f ? new Color(0.95f, 0.72f, 0.15f, 1f) : new Color(0.95f, 0.22f, 0.18f, 1f));
                    }
                }

                UpdateReticleHandIndicators(player);

                if (ControlsFooterText != null)
                {
                    string crouchTag = player.IsCrouching ? " <color=#66EEFF><b>[AGACHADO]</b></color>" : string.Empty;
                    string cursorHint = player.IsCursorUnlocked
                        ? "<color=#FFDD55><b>CURSOR VISIBLE [Presione Alt para ocultar y volver]</b></color>"
                        : $"<b>WASD</b> Mover | <b>Ctrl</b> Agacharse{crouchTag} | <b>E</b> Controles | <b>Clic Izq/Der</b> Brazos | <b>G</b> Guantes | <b>Alt</b> Cursor";
                    ControlsFooterText.text = cursorHint;
                }
            }

            bool hasHover = !string.IsNullOrEmpty(hoverTitle);
            bool hoveringMachineControl = hasHover
                && player != null
                && player.CurrentHoveredInteractable != null
                && FirstPersonOperatorController.IsMachineControlInteractable(player.CurrentHoveredInteractable.Type);

            if (CenterKeyEBadge != null && CenterKeyEBadge.activeSelf != hoveringMachineControl)
            {
                CenterKeyEBadge.SetActive(hoveringMachineControl);
            }

            if (CrosshairImage != null)
            {
                CrosshairImage.color = hoveringMachineControl
                    ? new Color(1.0f, 0.84f, 0.20f, 1f)
                    : (hasHover ? new Color(0.22f, 0.96f, 0.78f, 1f) : new Color(1f, 1f, 1f, 0.85f));
                CrosshairImage.rectTransform.localScale = hasHover ? Vector3.one * 1.35f : Vector3.one;
            }

            if (InteractionPromptPanel != null)
            {
                InteractionPromptPanel.SetActive(hasHover);
            }

            if (hasHover)
            {
                if (InteractionTitleText != null)
                {
                    InteractionTitleText.text = hoverTitle;
                }

                if (InteractionHintText != null)
                {
                    InteractionHintText.text = hoverHint;
                }
            }
        }

        private void EnsureRuntimeUiUpgrades()
        {
            TMP_FontAsset font = ResolveUiFont();

            UpgradeFaultMenuToBidonDropdown(font);
            EnsureShiftClockPanel(font);
            EnsureTutorialButtons(font);
            EnsureCenterKeyEBadge(font);
            EnforceCleanNonOverlappingLayout();
        }

        private void EnforceCleanNonOverlappingLayout()
        {
            Transform scorePanelTf = ScoreSummaryText != null ? ScoreSummaryText.transform.parent : null;
            if (scorePanelTf != null && scorePanelTf != transform)
            {
                ApplyRectAnchors(scorePanelTf, new Vector2(0.012f, 0.835f), new Vector2(0.375f, 0.985f));
                ApplyRectAnchors(ScoreSummaryText.transform, new Vector2(0.03f, 0.40f), new Vector2(0.97f, 0.95f));
                ConfigureAutoSize(ScoreSummaryText, 12f, 18f);

                if (GlovesStatusText != null)
                {
                    ApplyRectAnchors(GlovesStatusText.transform, new Vector2(0.03f, 0.20f), new Vector2(0.97f, 0.40f));
                    ConfigureAutoSize(GlovesStatusText, 11f, 16f);
                }

                if (AudioStatusText != null)
                {
                    ApplyRectAnchors(AudioStatusText.transform, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.20f));
                    ConfigureAutoSize(AudioStatusText, 11f, 15f);
                }
            }

            if (TransferTimerPanel != null)
            {
                ApplyRectAnchors(TransferTimerPanel.transform, new Vector2(0.012f, 0.750f), new Vector2(0.375f, 0.822f));
                if (TransferTimerText != null)
                {
                    ConfigureAutoSize(TransferTimerText, 14f, 22f);
                }
            }

            if (ShiftClockPanel != null)
            {
                ApplyRectAnchors(ShiftClockPanel.transform, new Vector2(0.392f, 0.892f), new Vector2(0.648f, 0.985f));
                if (ShiftClockTimeText != null)
                {
                    ApplyRectAnchors(ShiftClockTimeText.transform, new Vector2(0.04f, 0.38f), new Vector2(0.96f, 0.95f));
                    ConfigureAutoSize(ShiftClockTimeText, 16f, 27f);
                }

                if (ShiftClockSubtitleText != null)
                {
                    ApplyRectAnchors(ShiftClockSubtitleText.transform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.36f));
                    ConfigureAutoSize(ShiftClockSubtitleText, 10f, 14f);
                }
            }

            if (AlertBannerPanel != null)
            {
                ApplyRectAnchors(AlertBannerPanel.transform, new Vector2(0.392f, 0.785f), new Vector2(0.648f, 0.878f));
                if (AlertBannerText != null)
                {
                    ConfigureAutoSize(AlertBannerText, 12f, 18f);
                }
            }

            Transform tutPanel = StepTitleText != null ? StepTitleText.transform.parent : null;
            if (tutPanel != null && tutPanel != transform)
            {
                ApplyRectAnchors(tutPanel, new Vector2(0.670f, 0.310f), new Vector2(0.988f, 0.985f));

                Transform headerBar = tutPanel.Find("TutorialHeaderBar");
                if (headerBar != null)
                {
                    ApplyRectAnchors(headerBar, new Vector2(0.025f, 0.895f), new Vector2(0.975f, 0.978f));
                    if (ModeBadgeText != null)
                    {
                        ApplyRectAnchors(ModeBadgeText.transform, new Vector2(0.03f, 0.06f), new Vector2(0.57f, 0.94f));
                        ConfigureAutoSize(ModeBadgeText, 11f, 16f);
                    }

                    if (StepBadgeText != null)
                    {
                        ApplyRectAnchors(StepBadgeText.transform, new Vector2(0.57f, 0.06f), new Vector2(0.97f, 0.94f));
                        ConfigureAutoSize(StepBadgeText, 12f, 17f);
                    }
                }
                else if (ModeBadgeText != null)
                {
                    ApplyRectAnchors(ModeBadgeText.transform, new Vector2(0.03f, 0.90f), new Vector2(0.97f, 0.975f));
                    ConfigureAutoSize(ModeBadgeText, 11f, 16f);
                }

                ApplyRectAnchors(StepTitleText.transform, new Vector2(0.035f, 0.790f), new Vector2(0.965f, 0.885f));
                ConfigureAutoSize(StepTitleText, 15f, 23f);

                Transform instrBox = tutPanel.Find("InstructionBox");
                if (instrBox != null)
                {
                    ApplyRectAnchors(instrBox, new Vector2(0.025f, 0.315f), new Vector2(0.975f, 0.780f));
                    if (instrBox.GetComponent<RectMask2D>() == null)
                    {
                        instrBox.gameObject.AddComponent<RectMask2D>();
                    }

                    if (StepInstructionText != null)
                    {
                        if (StepInstructionText.transform.parent != instrBox)
                        {
                            StepInstructionText.transform.SetParent(instrBox, false);
                        }

                        ApplyRectAnchors(StepInstructionText.transform, new Vector2(0.035f, 0.04f), new Vector2(0.965f, 0.96f));
                        ConfigureAutoSize(StepInstructionText, 11f, 18f);
                    }
                }
                else if (StepInstructionText != null)
                {
                    ApplyRectAnchors(StepInstructionText.transform, new Vector2(0.035f, 0.320f), new Vector2(0.965f, 0.775f));
                    ConfigureAutoSize(StepInstructionText, 11f, 18f);
                }

                Transform progBg = tutPanel.Find("ProgressBg");
                if (progBg != null)
                {
                    ApplyRectAnchors(progBg, new Vector2(0.035f, 0.268f), new Vector2(0.965f, 0.295f));
                }

                Transform keysBox = tutPanel.Find("KeysHintBox");
                if (keysBox != null)
                {
                    ApplyRectAnchors(keysBox, new Vector2(0.025f, 0.145f), new Vector2(0.975f, 0.248f));
                    if (StepControlsText != null)
                    {
                        ApplyRectAnchors(StepControlsText.transform, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f));
                        ConfigureAutoSize(StepControlsText, 11f, 15f);
                    }
                }

                if (TutorialActionsRow != null)
                {
                    ApplyRectAnchors(TutorialActionsRow.transform, new Vector2(0.025f, 0.022f), new Vector2(0.975f, 0.125f));
                }
            }

            if (FaultDropdownToggleButton != null)
            {
                ApplyRectAnchors(FaultDropdownToggleButton.transform, new Vector2(0.012f, 0.014f), new Vector2(0.242f, 0.068f));
                if (FaultDropdownToggleText != null)
                {
                    ConfigureAutoSize(FaultDropdownToggleText, 11f, 15f);
                }
            }

            if (FaultDropdownContent != null)
            {
                ApplyRectAnchors(FaultDropdownContent.transform, new Vector2(0.012f, 0.074f), new Vector2(0.242f, 0.455f));
            }

            if (ControlsFooterText != null && ControlsFooterText.transform.parent != null && ControlsFooterText.transform.parent != transform)
            {
                ApplyRectAnchors(ControlsFooterText.transform.parent, new Vector2(0.255f, 0.014f), new Vector2(0.988f, 0.068f));
                ConfigureAutoSize(ControlsFooterText, 11f, 16f);
            }

            if (InteractionPromptPanel != null)
            {
                ApplyRectAnchors(InteractionPromptPanel.transform, new Vector2(0.255f, 0.082f), new Vector2(0.655f, 0.182f));
                if (InteractionTitleText != null)
                {
                    ConfigureAutoSize(InteractionTitleText, 14f, 21f);
                }

                if (InteractionHintText != null)
                {
                    ConfigureAutoSize(InteractionHintText, 12f, 17f);
                }
            }
        }

        private static void ApplyRectAnchors(Transform tf, Vector2 min, Vector2 max)
        {
            if (tf == null)
            {
                return;
            }

            RectTransform rt = tf as RectTransform;
            if (rt == null)
            {
                rt = tf.GetComponent<RectTransform>();
            }

            if (rt == null)
            {
                return;
            }

            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void ConfigureAutoSize(TMP_Text txt, float minSize, float maxSize)
        {
            if (txt == null)
            {
                return;
            }

            txt.enableAutoSizing = true;
            txt.fontSizeMin = minSize;
            txt.fontSizeMax = maxSize;
            txt.extraPadding = true;
            txt.textWrappingMode = TextWrappingModes.Normal;
        }

        private void EnsureCenterKeyEBadge(TMP_FontAsset font)
        {
            if (CenterKeyEBadge != null || CrosshairImage == null || CrosshairImage.transform.parent == null)
            {
                return;
            }

            GameObject badge = new GameObject("CenterKeyEBadge");
            badge.transform.SetParent(CrosshairImage.transform.parent, false);
            RectTransform rt = badge.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -34f);
            rt.sizeDelta = new Vector2(44f, 30f);

            Image bg = badge.AddComponent<Image>();
            bg.color = new Color(0.95f, 0.72f, 0.12f, 0.95f);
            Outline o = badge.AddComponent<Outline>();
            o.effectColor = new Color(0.08f, 0.12f, 0.18f, 0.95f);
            o.effectDistance = new Vector2(1.5f, -1.5f);

            TMP_Text txt = CreateRuntimeText(badge.transform, "KeyLabel", font, 18f, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Color.black, true);
            txt.text = "[E]";

            badge.SetActive(false);
            CenterKeyEBadge = badge;
        }

        private void UpgradeFaultMenuToBidonDropdown(TMP_FontAsset font)
        {
            if (FaultDropdownToggleButton == null && FaultLowPressureButton != null)
            {
                Transform oldPanelTf = FaultLowPressureButton.transform.parent;
                if (oldPanelTf != null)
                {
                    GameObject toggleObj = CreateRuntimeBorderedPanel(
                        transform,
                        "FaultDropdownToggleButton",
                        new Vector2(0.012f, 0.014f),
                        new Vector2(0.242f, 0.068f),
                        BidonHeaderBg,
                        BidonButtonBorder);
                    FaultDropdownToggleButton = toggleObj.AddComponent<Button>();
                    ApplyBidonButtonColors(FaultDropdownToggleButton, BidonHeaderBg);

                    FaultDropdownToggleText = CreateRuntimeText(
                        toggleObj.transform,
                        "ToggleLabel",
                        font,
                        15f,
                        TextAlignmentOptions.Center,
                        new Vector2(0.04f, 0.05f),
                        new Vector2(0.96f, 0.95f),
                        Color.white,
                        true);
                    AddReadableShadow(FaultDropdownToggleText.gameObject);

                    ApplyRectAnchors(oldPanelTf, new Vector2(0.012f, 0.074f), new Vector2(0.242f, 0.365f));

                    Transform oldHeader = oldPanelTf.Find("FaultHeader");
                    if (oldHeader != null)
                    {
                        oldHeader.gameObject.SetActive(false);
                    }

                    FaultDropdownContent = oldPanelTf.gameObject;
                }
            }

            if (FaultDropdownContent != null)
            {
                if (FaultNeckOverheatButton == null)
                {
                    FaultNeckOverheatButton = CreateRuntimeButton(
                        FaultDropdownContent.transform,
                        "BtnFaultNeckOverheat",
                        "[5] Deformar Pico (PID A-D)",
                        font,
                        15f,
                        Vector2.zero,
                        Vector2.one,
                        BidonButtonBg,
                        out _);
                }

                if (FaultBaseScorchButton == null)
                {
                    FaultBaseScorchButton = CreateRuntimeButton(
                        FaultDropdownContent.transform,
                        "BtnFaultBaseScorch",
                        "[6] Quemar Base (PID I-L)",
                        font,
                        15f,
                        Vector2.zero,
                        Vector2.one,
                        BidonButtonBg,
                        out _);
                }

                Button[] orderedButtons =
                {
                    FaultLowPressureButton,
                    FaultPidMismatchButton,
                    FaultOverheatButton,
                    FaultNeckOverheatButton,
                    FaultBaseScorchButton,
                    FaultJamButton,
                    FaultRestoreButton
                };

                float slotStep = 0.96f / orderedButtons.Length;
                for (int i = 0; i < orderedButtons.Length; i++)
                {
                    if (orderedButtons[i] == null)
                    {
                        continue;
                    }

                    float yMax = 0.98f - i * slotStep;
                    float yMin = yMax - slotStep * 0.84f;
                    ApplyRectAnchors(orderedButtons[i].transform, new Vector2(0.04f, yMin), new Vector2(0.96f, yMax));
                }

                Image panelImg = FaultDropdownContent.GetComponent<Image>();
                if (panelImg != null)
                {
                    panelImg.color = BidonPanelBg;
                }

                Outline panelOutline = FaultDropdownContent.GetComponent<Outline>();
                if (panelOutline != null)
                {
                    panelOutline.effectColor = BidonPanelBorder;
                }
            }

            StyleAsBidonButton(FaultDropdownToggleButton, BidonHeaderBg);
            StyleAsBidonButton(FaultLowPressureButton, BidonButtonBg);
            StyleAsBidonButton(FaultPidMismatchButton, BidonButtonBg);
            StyleAsBidonButton(FaultOverheatButton, BidonButtonBg);
            StyleAsBidonButton(FaultNeckOverheatButton, BidonButtonBg);
            StyleAsBidonButton(FaultBaseScorchButton, BidonButtonBg);
            StyleAsBidonButton(FaultJamButton, BidonButtonBg);
            StyleAsBidonButton(FaultRestoreButton, BidonButtonBg);
        }

        private void EnsureShiftClockPanel(TMP_FontAsset font)
        {
            if (ShiftClockPanel != null)
            {
                return;
            }

            ShiftClockPanel = CreateRuntimeBorderedPanel(
                transform,
                "ShiftClockPanel",
                new Vector2(0.392f, 0.892f),
                new Vector2(0.648f, 0.985f),
                new Color(0.05f, 0.09f, 0.15f, 0.92f),
                new Color(0.32f, 0.82f, 0.98f, 0.78f));

            ShiftClockTimeText = CreateRuntimeText(
                ShiftClockPanel.transform,
                "ClockTimeText",
                font,
                28f,
                TextAlignmentOptions.Center,
                new Vector2(0.04f, 0.36f),
                new Vector2(0.96f, 0.96f),
                Color.white,
                true);

            ShiftClockSubtitleText = CreateRuntimeText(
                ShiftClockPanel.transform,
                "ClockSubtitleText",
                font,
                14f,
                TextAlignmentOptions.Center,
                new Vector2(0.04f, 0.04f),
                new Vector2(0.96f, 0.38f),
                new Color(0.75f, 0.90f, 1f, 0.95f),
                true);
        }

        private void EnsureTutorialButtons(TMP_FontAsset font)
        {
            if (SkipTutorialButton != null || StepInstructionText == null)
            {
                return;
            }

            Transform tutPanel = StepTitleText != null ? StepTitleText.transform.parent : null;
            if (tutPanel == null)
            {
                return;
            }

            GameObject rowObj = new GameObject("TutorialActionsRow");
            rowObj.transform.SetParent(tutPanel, false);
            RectTransform rowRt = rowObj.AddComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.025f, 0.022f);
            rowRt.anchorMax = new Vector2(0.975f, 0.125f);
            rowRt.offsetMin = Vector2.zero;
            rowRt.offsetMax = Vector2.zero;
            TutorialActionsRow = rowObj;

            NextTutorialStepButton = CreateRuntimeButton(
                rowObj.transform,
                "BtnNextTutorialStep",
                "SIGUIENTE PASO",
                font,
                15f,
                new Vector2(0.0f, 0.0f),
                new Vector2(0.485f, 1.0f),
                new Color(0.14f, 0.50f, 0.34f, 0.94f),
                out NextTutorialStepButtonText);

            SkipTutorialButton = CreateRuntimeButton(
                rowObj.transform,
                "BtnSkipTutorial",
                "SALTAR TUTORIAL",
                font,
                15f,
                new Vector2(0.515f, 0.0f),
                new Vector2(1.0f, 1.0f),
                new Color(0.68f, 0.22f, 0.18f, 0.94f),
                out _);
        }

        private static void StyleAsBidonButton(Button btn, Color baseColor)
        {
            if (btn == null)
            {
                return;
            }

            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = baseColor;
            }

            Outline outline = btn.GetComponent<Outline>();
            if (outline == null)
            {
                outline = btn.gameObject.AddComponent<Outline>();
            }

            outline.effectColor = BidonButtonBorder;
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            ApplyBidonButtonColors(btn, baseColor);

            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>(true);
            if (txt != null)
            {
                txt.color = Color.white;
                AddReadableShadow(txt.gameObject);
            }
        }

        private static void ApplyBidonButtonColors(Button btn, Color baseColor)
        {
            if (btn == null)
            {
                return;
            }

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            cb.pressedColor = new Color(0.78f, 0.88f, 0.96f, 1f);
            cb.selectedColor = Color.white;
            cb.colorMultiplier = 1f;
            btn.colors = cb;

            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = baseColor;
            }
        }

        private static void AddReadableShadow(GameObject obj)
        {
            if (obj == null || obj.GetComponent<Shadow>() != null)
            {
                return;
            }

            Shadow shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.02f, 0.12f, 0.22f, 0.85f);
            shadow.effectDistance = new Vector2(1.2f, -1.2f);
        }

        private TMP_FontAsset ResolveUiFont()
        {
            if (ScoreSummaryText != null && ScoreSummaryText.font != null)
            {
                return ScoreSummaryText.font;
            }

            if (StepTitleText != null && StepTitleText.font != null)
            {
                return StepTitleText.font;
            }

            return TMP_Settings.defaultFontAsset;
        }

        private static GameObject CreateRuntimeBorderedPanel(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color fillColor,
            Color borderColor)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.color = fillColor;
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Outline outline = obj.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(2f, -2f);
            return obj;
        }

        private static TMP_Text CreateRuntimeText(
            Transform parent,
            string name,
            TMP_FontAsset font,
            float fontSize,
            TextAlignmentOptions alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color,
            bool bold)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                tmp.font = font;
            }

            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.extraPadding = true;

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return tmp;
        }

        private static Button CreateRuntimeButton(
            Transform parent,
            string name,
            string label,
            TMP_FontAsset font,
            float fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color bgColor,
            out TMP_Text labelTxt)
        {
            GameObject btnObj = CreateRuntimeBorderedPanel(parent, name, anchorMin, anchorMax, bgColor, new Color(1f, 1f, 1f, 0.45f));
            Button btn = btnObj.AddComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.80f, 0.80f, 0.80f, 1f);
            btn.colors = colors;

            labelTxt = CreateRuntimeText(btnObj.transform, "Text", font, fontSize, TextAlignmentOptions.Center, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), Color.white, true);
            labelTxt.enableAutoSizing = true;
            labelTxt.fontSizeMin = 12f;
            labelTxt.fontSizeMax = fontSize;
            labelTxt.text = label;
            return btn;
        }

        private void UpdateReticleHandIndicators(FirstPersonOperatorController player)
        {
            UpdateSingleReticleIndicator(
                LeftHandReticleBg,
                LeftHandReticleText,
                "L",
                player.IsLeftHandBusy,
                player.CanHandInteractWithHovered(HandSide.Left));

            UpdateSingleReticleIndicator(
                RightHandReticleBg,
                RightHandReticleText,
                "R",
                player.IsRightHandBusy,
                player.CanHandInteractWithHovered(HandSide.Right));
        }

        private static void UpdateSingleReticleIndicator(Image bg, TMP_Text txt, string letter, bool isBusy, bool canInteract)
        {
            if (bg == null || txt == null)
            {
                return;
            }

            if (isBusy)
            {
                bg.color = new Color(0.95f, 0.54f, 0.08f, 0.94f);
                txt.color = Color.black;
                txt.text = letter;
            }
            else if (canInteract)
            {
                bg.color = new Color(0.16f, 0.86f, 0.68f, 0.94f);
                txt.color = Color.black;
                txt.text = letter;
            }
            else
            {
                bg.color = new Color(0.08f, 0.12f, 0.18f, 0.62f);
                txt.color = new Color(0.75f, 0.80f, 0.86f, 0.85f);
                txt.text = letter;
            }
        }

        public void ShowAlert(string message, float durationSeconds)
        {
            if (AlertBannerPanel == null || AlertBannerText == null)
            {
                return;
            }

            AlertBannerPanel.SetActive(true);
            AlertBannerText.text = message;
            alertHideTimer = durationSeconds;
        }

        public void ShowDiagnostic(BottleInspectionResult result, bool classifiedAsApproved, TutorialAndScoreManager tutorial)
        {
            if (DiagnosticModalPanel == null || result == null)
            {
                return;
            }

            bool matched = result.IsApproved == classifiedAsApproved;
            string verdictColor = result.IsApproved ? "#44FF88" : "#FF5544";
            string classLine = matched
                ? "<color=#44FF88><b>Clasificación del operario: CORRECTA</b></color>"
                : "<color=#FFAA33><b>Clasificación del operario: INCORRECTA (-35 pts calidad)</b></color>";

            if (DiagnosticTitleText != null)
            {
                DiagnosticTitleText.text = $"<color={verdictColor}><b>{result.Title}</b></color>";
            }

            if (DiagnosticBodyText != null)
            {
                DiagnosticBodyText.text =
                    $"{classLine}\n\n" +
                    $"<b>Causa Raíz:</b>\n{result.RootCause}\n\n" +
                    $"<b>Acción Correctiva:</b>\n{result.CorrectiveAction}";
            }

            if (DiagnosticTelemetryText != null)
            {
                string eppTxt = result.HandledWithoutGloves ? "<color=#FF5544>SIN GUANTES (-20)</color>" : "<color=#44FF88>OK (+5)</color>";
                DiagnosticTelemetryText.text =
                    $"Cuello: <b>{result.NeckTemp:0.0} C</b>  |  Cuerpo: <b>{result.BodyTemp:0.0} C</b>  |  Base: <b>{result.BaseTemp:0.0} C</b>\n" +
                    $"Diferencia PID Sup/Inf: <b>{result.PidZoneSpread:0.1} C</b>  |  Traspaso: <b>{result.TransferSeconds:0.1} s</b>\n" +
                    $"Presión Baja: <b>{result.LowPressureMpa:0.2} MPa</b>  |  Alta: <b>{result.HighPressureMpa:0.2} MPa</b>  |  EPP: <b>{eppTxt}</b>\n" +
                    $"Jornada -> Hechos: <b>{tutorial.ApprovedBottlesCount}</b> | Fallidos: <b>{tutorial.ScrapBottlesCount}</b> | Calidad: <b>{tutorial.QualityScore}</b>";
            }

            DiagnosticModalPanel.SetActive(true);
        }

        public void HideDiagnostic()
        {
            if (DiagnosticModalPanel != null)
            {
                DiagnosticModalPanel.SetActive(false);
            }
        }
    }
}
