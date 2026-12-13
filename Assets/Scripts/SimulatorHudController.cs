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

        public Image CrosshairImage;
        public Image LeftHandReticleBg;
        public TMP_Text LeftHandReticleText;
        public Image RightHandReticleBg;
        public TMP_Text RightHandReticleText;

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

        public Button FaultLowPressureButton;
        public Button FaultPidMismatchButton;
        public Button FaultOverheatButton;
        public Button FaultJamButton;
        public Button FaultRestoreButton;

        public event Action OnDiagnosticClosed;
        public event Action OnFaultLowPressureClicked;
        public event Action OnFaultPidMismatchClicked;
        public event Action OnFaultOverheatClicked;
        public event Action OnFaultJamClicked;
        public event Action OnFaultRestoreClicked;

        private float alertHideTimer;

        private void Start()
        {
            if (DiagnosticContinueButton != null)
            {
                DiagnosticContinueButton.onClick.AddListener(() =>
                {
                    HideDiagnostic();
                    OnDiagnosticClosed?.Invoke();
                });
            }

            if (FaultLowPressureButton != null)
            {
                FaultLowPressureButton.onClick.AddListener(() => OnFaultLowPressureClicked?.Invoke());
            }

            if (FaultPidMismatchButton != null)
            {
                FaultPidMismatchButton.onClick.AddListener(() => OnFaultPidMismatchClicked?.Invoke());
            }

            if (FaultOverheatButton != null)
            {
                FaultOverheatButton.onClick.AddListener(() => OnFaultOverheatClicked?.Invoke());
            }

            if (FaultJamButton != null)
            {
                FaultJamButton.onClick.AddListener(() => OnFaultJamClicked?.Invoke());
            }

            if (FaultRestoreButton != null)
            {
                FaultRestoreButton.onClick.AddListener(() => OnFaultRestoreClicked?.Invoke());
            }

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

        public void RefreshHud(
            TutorialAndScoreManager tutorial,
            FirstPersonOperatorController player,
            IndustrialAudioManager audioManager,
            string hoverTitle,
            string hoverHint)
        {
            if (tutorial != null)
            {
                if (ModeBadgeText != null)
                {
                    ModeBadgeText.text = tutorial.CurrentMode == SimulationMode.GuidedTutorial
                        ? "TUTORIAL GUIADO [F]"
                        : "EVALUACION LIBRE [F]";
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
                    StepInstructionText.text = tutorial.GetCurrentStepInstruction();
                }

                if (StepControlsText != null)
                {
                    StepControlsText.text = tutorial.GetCurrentStepKeyControls();
                }

                if (StepProgressFill != null)
                {
                    StepProgressFill.fillAmount = tutorial.GetStepProgress01();
                }

                if (ScoreSummaryText != null)
                {
                    ScoreSummaryText.text =
                        $"<b>PUNTAJE INDUSTRIAL</b>\n" +
                        $"Seguridad: <color=#55EEFF><b>{tutorial.SafetyScore}</b></color>  |  " +
                        $"Calidad: <color=#44FF88><b>{tutorial.QualityScore}</b></color>  |  " +
                        $"Tiempo: <color=#FFCC44><b>{tutorial.TimeScore}</b></color>\n" +
                        $"Bidones: <b>{tutorial.TotalBottlesProduced}</b> (Aptos: {tutorial.ApprovedBottlesCount} / Descarte: {tutorial.ScrapBottlesCount})";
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
                    string cursorHint = player.IsCursorUnlocked
                        ? "<color=#FFDD55><b>CURSOR LIBRE [Tab o ESC para volver]</b></color>"
                        : "<b>WASD</b> Mover | <b>Clic Izq</b> Mano L | <b>Clic Der</b> Mano R | <b>G</b> Guantes | <b>M</b> Audio | <b>F</b> Modo | <b>Tab</b> Cursor";
                    ControlsFooterText.text = cursorHint;
                }
            }

            bool hasHover = !string.IsNullOrEmpty(hoverTitle);
            if (CrosshairImage != null)
            {
                CrosshairImage.color = hasHover
                    ? new Color(0.22f, 0.96f, 0.78f, 1f)
                    : new Color(1f, 1f, 1f, 0.85f);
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
                    $"Puntaje Acumulado -> Seguridad: <b>{tutorial.SafetyScore}</b> | Calidad: <b>{tutorial.QualityScore}</b> | Tiempo: <b>{tutorial.TimeScore}</b>";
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
