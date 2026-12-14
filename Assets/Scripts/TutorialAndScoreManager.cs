using System;
using UnityEngine;

namespace LeBaoSimulator
{
    public class TutorialAndScoreManager : MonoBehaviour
    {
        public const int TotalTutorialSteps = 13;

        public SimulationMode CurrentMode { get; private set; } = SimulationMode.GuidedTutorial;
        public TutorialStep CurrentStep { get; private set; } = TutorialStep.EquipPpe;
        public bool TutorialCompleted { get; private set; }

        public int SafetyScore { get; private set; } = 100;
        public int QualityScore { get; private set; } = 100;
        public int TimeScore { get; private set; } = 100;
        public int TotalBottlesProduced { get; private set; }
        public int ApprovedBottlesCount { get; private set; }
        public int ScrapBottlesCount { get; private set; }
        public int CorrectClassifications { get; private set; }

        public event Action<TutorialStep> OnTutorialStepEntered;
        public event Action OnTutorialSkippedOrCompleted;

        private int cumulativeQualityPoints;
        private int cumulativeTimePoints;
        private bool faultReadyToEvaluate;
        private float stepEnteredTime;

        public bool IsInFaultTourStep => CurrentMode == SimulationMode.GuidedTutorial && (int)CurrentStep >= (int)TutorialStep.FaultLowPressure;

        public void ToggleMode()
        {
            if (CurrentMode == SimulationMode.GuidedTutorial)
            {
                SkipTutorial();
            }
            else
            {
                CurrentMode = SimulationMode.GuidedTutorial;
                if (TutorialCompleted)
                {
                    SetStep(TutorialStep.EquipPpe);
                }
            }
        }

        public void SkipTutorial()
        {
            if (CurrentMode == SimulationMode.FreeEvaluation)
            {
                return;
            }

            CurrentMode = SimulationMode.FreeEvaluation;
            TutorialCompleted = true;
            OnTutorialSkippedOrCompleted?.Invoke();
        }

        public void AdvanceCurrentStepManually()
        {
            if (CurrentMode != SimulationMode.GuidedTutorial)
            {
                return;
            }

            int next = (int)CurrentStep + 1;
            if (next >= TotalTutorialSteps)
            {
                SkipTutorial();
                return;
            }

            SetStep((TutorialStep)next);
        }

        public void MarkStepFaultInjected()
        {
            faultReadyToEvaluate = true;
            stepEnteredTime = Time.time;
        }

        private void SetStep(TutorialStep nextStep)
        {
            if (CurrentStep == nextStep && CurrentMode == SimulationMode.GuidedTutorial)
            {
                return;
            }

            CurrentStep = nextStep;
            faultReadyToEvaluate = false;
            stepEnteredTime = Time.time;
            OnTutorialStepEntered?.Invoke(CurrentStep);
        }

        public void EvaluateTutorialProgress(
            FirstPersonOperatorController player,
            OvenThermalSystem oven,
            BlowMoldingController blowMolder)
        {
            if (CurrentMode != SimulationMode.GuidedTutorial || player == null || oven == null || blowMolder == null)
            {
                return;
            }

            switch (CurrentStep)
            {
                case TutorialStep.EquipPpe:
                    if (player.ThermalGlovesEquipped)
                    {
                        SetStep(TutorialStep.PneumaticCheck);
                    }

                    break;

                case TutorialStep.PneumaticCheck:
                    if (blowMolder.PneumaticChecked && blowMolder.ArePneumaticsValid())
                    {
                        SetStep(TutorialStep.OvenPowerAndPid);
                    }

                    break;

                case TutorialStep.OvenPowerAndPid:
                    if (oven.HeatersEnabled)
                    {
                        SetStep(TutorialStep.WaitThermalAndLoad);
                    }

                    break;

                case TutorialStep.WaitThermalAndLoad:
                    if (oven.HeatersEnabled && oven.ConveyorEnabled && oven.IsThermallyStabilized() && oven.HasAnyReadyHotPreform())
                    {
                        SetStep(TutorialStep.ThermalTransfer);
                    }

                    break;

                case TutorialStep.ThermalTransfer:
                    if (blowMolder.HasLoadedPreform)
                    {
                        SetStep(TutorialStep.BimanualCycle);
                    }

                    break;

                case TutorialStep.BimanualCycle:
                    if (blowMolder.HasFinishedBottle || player.CurrentHeldKind == HeldItemKind.FinishedBottle)
                    {
                        SetStep(TutorialStep.InspectAndClassify);
                    }

                    break;

                case TutorialStep.FaultLowPressure:
                    if (faultReadyToEvaluate && Time.time - stepEnteredTime > 0.6f && blowMolder.ArePneumaticsValid())
                    {
                        SetStep(TutorialStep.FaultPidSpread);
                    }

                    break;

                case TutorialStep.FaultPidSpread:
                    if (faultReadyToEvaluate && Time.time - stepEnteredTime > 0.6f && oven.ArePidSetpointsOptimal())
                    {
                        SetStep(TutorialStep.FaultPidOverheat);
                    }

                    break;

                case TutorialStep.FaultPidOverheat:
                    if (faultReadyToEvaluate && Time.time - stepEnteredTime > 0.6f && !oven.HasOverheatFault() && oven.ArePidSetpointsOptimal())
                    {
                        SetStep(TutorialStep.FaultUnderheatPearlescence);
                    }

                    break;

                case TutorialStep.FaultUnderheatPearlescence:
                    if (faultReadyToEvaluate && Time.time - stepEnteredTime > 0.6f && oven.HeatersEnabled && !oven.HasUnderheatFault() && oven.ArePidSetpointsOptimal())
                    {
                        SetStep(TutorialStep.FaultOvenJam);
                    }

                    break;

                case TutorialStep.FaultOvenJam:
                    bool holdingBurned = player.CurrentHeldKind == HeldItemKind.HotPreform
                        && player.HeldPreformData != null
                        && player.HeldPreformData.IsBurned;
                    if (faultReadyToEvaluate && Time.time - stepEnteredTime > 0.6f && !oven.HasActiveJam && !holdingBurned)
                    {
                        SetStep(TutorialStep.FaultTransferAndHumanErrors);
                    }

                    break;
            }
        }

        public void NotifyBottleClassified(BottleInspectionResult result, bool classifiedAsApproved)
        {
            TotalBottlesProduced++;
            bool correctClassification = result.IsApproved == classifiedAsApproved;

            if (result.IsApproved && classifiedAsApproved)
            {
                ApprovedBottlesCount++;
            }
            else
            {
                ScrapBottlesCount++;
            }

            if (correctClassification)
            {
                CorrectClassifications++;
            }

            int bottleQualityContribution = correctClassification
                ? result.QualityPoints
                : Mathf.Max(0, result.QualityPoints - 35);

            cumulativeQualityPoints += bottleQualityContribution;
            cumulativeTimePoints += result.TimePoints;

            QualityScore = Mathf.Clamp(Mathf.RoundToInt((float)cumulativeQualityPoints / TotalBottlesProduced), 0, 100);
            TimeScore = Mathf.Clamp(Mathf.RoundToInt((float)cumulativeTimePoints / TotalBottlesProduced), 0, 100);
            SafetyScore = Mathf.Clamp(SafetyScore + result.SafetyDelta, 0, 100);

            if (CurrentMode == SimulationMode.GuidedTutorial && CurrentStep == TutorialStep.InspectAndClassify)
            {
                SetStep(TutorialStep.FaultLowPressure);
            }
        }

        public void RegisterBurnedScrapUnit()
        {
            if (CurrentMode == SimulationMode.FreeEvaluation)
            {
                TotalBottlesProduced++;
                ScrapBottlesCount++;
            }
        }

        public void ApplySafetyPenalty(int penaltyPoints)
        {
            SafetyScore = Mathf.Clamp(SafetyScore - Mathf.Abs(penaltyPoints), 0, 100);
        }

        public string GetStepCounterLabel()
        {
            if (CurrentMode == SimulationMode.FreeEvaluation)
            {
                return "JORNADA ACTIVA";
            }

            return $"PASO {(int)CurrentStep + 1} DE {TotalTutorialSteps}";
        }

        public string GetCurrentStepTitle()
        {
            if (CurrentMode == SimulationMode.FreeEvaluation)
            {
                return "JORNADA NORMAL DE PRODUCCION";
            }

            switch (CurrentStep)
            {
                case TutorialStep.EquipPpe:
                    return "SEGURIDAD Y EPP";
                case TutorialStep.PneumaticCheck:
                    return "REVISION NEUMATICA";
                case TutorialStep.OvenPowerAndPid:
                    return "ENCENDIDO Y SETEO PID";
                case TutorialStep.WaitThermalAndLoad:
                    return "ESTABILIZACION PV = SV";
                case TutorialStep.ThermalTransfer:
                    return "TRASPASO TERMICO (<5s)";
                case TutorialStep.BimanualCycle:
                    return "CICLO BIMANUAL L-BS511";
                case TutorialStep.InspectAndClassify:
                    return "INSPECCION Y CLASIFICACION";
                case TutorialStep.FaultLowPressure:
                    return "FALLA 1: BAJA PRESION ALTA";
                case TutorialStep.FaultPidSpread:
                    return "FALLA 2: PID DESCALIBRADO";
                case TutorialStep.FaultPidOverheat:
                    return "FALLA 3: SOBRECALENTAMIENTO";
                case TutorialStep.FaultUnderheatPearlescence:
                    return "FALLA 4: SUBCALENTAMIENTO";
                case TutorialStep.FaultOvenJam:
                    return "FALLA 5: ATASCO EN HORNO";
                case TutorialStep.FaultTransferAndHumanErrors:
                    return "FALLA 6: DEMORA Y ERROR HUMANO";
                default:
                    return "SIMULADOR LEBAO";
            }
        }

        public string GetCurrentStepInstruction()
        {
            if (CurrentMode == SimulationMode.FreeEvaluation)
            {
                return "Produzca bidones de 5 galones de forma continua. Use <b>[E]</b> en controles/perillas/PID y <b>[Clic Izq/Der]</b> con sus brazos para preformas, botones verdes y bidones. Corrija toda falla marcada en <color=#FF6655><b>ROJO</b></color>.";
            }

            switch (CurrentStep)
            {
                case TutorialStep.EquipPpe:
                    return "Siga la flecha luminosa hacia la estación de Guantes EPP y presione <b>[E]</b> (o <b>[G]</b> en cualquier momento) para equipar protección térmica.";
                case TutorialStep.PneumaticCheck:
                    return "Siga la flecha luminosa hacia la Válvula Neumática o manómetros de la L-BS511 y presione <b>[E]</b> para verificar/calibrar presión (Baja: 0.8-1.0 MPa, Alta: 2.5-3.5 MPa).";
                case TutorialStep.OvenPowerAndPid:
                    return "Apunte a la <b>Perilla 1</b> (señalada por la flecha) y presione <b>[E]</b> para encender los Calefactores IR. También puede apuntar a cualquier PID y presionar <b>[E]</b> para abrir el panel 2D.";
                case TutorialStep.WaitThermalAndLoad:
                    return "Apunte a la <b>Perilla 2</b> (señalada por la flecha) y presione <b>[E]</b> para encender la cadena transportadora; luego aguarde a que PV alcance SV (~105-110 C).";
                case TutorialStep.ThermalTransfer:
                    return "Use <b>[Clic Izq]</b> (brazo izq) o <b>[Clic Der]</b> (brazo der) sobre la preforma caliente señalada para agarrarla, y haga clic dentro del molde L-BS511 en menos de 5 segundos.";
                case TutorialStep.BimanualCycle:
                    return "Apunte a la tecla <b>AUTO (Ctrl_0)</b> señalada y presione <b>[E]</b>. Luego mantenga <b>[Clic Izq + Clic Der]</b> frente a los Botones Verdes para bajar ambos brazos a la vez.";
                case TutorialStep.InspectAndClassify:
                    return "Haga <b>[Clic Izq/Der]</b> sobre el bidón terminado en el molde para retirarlo, inspecciónelo y deposítelo con clic en la estación APTO o DESCARTE señalada.";
                case TutorialStep.FaultLowPressure:
                    return "<color=#FF7766><b>POR QUE OCURRE:</b></color> Si el aire de alta presión cae por debajo de 2.2 MPa (fuga o compresor), el PET no alcanza a copiar hombros ni nervaduras del molde.\n<color=#55EEFF><b>SOLUCION:</b></color> Vaya a la Válvula Neumática marcada en ROJO y presione <b>[E]</b> para calibrar.";
                case TutorialStep.FaultPidSpread:
                    return "<color=#FF7766><b>POR QUE OCURRE:</b></color> Un desbalance >16 C entre zonas superiores (A-D) e inferiores (I-L) hace fluir el plástico desparejo, descentrando la base y debilitando paredes.\n<color=#55EEFF><b>SOLUCION:</b></color> Apunte al Panel PID (en ROJO), presione <b>[E]</b> y aplique el perfil óptimo (105 C).";
                case TutorialStep.FaultPidOverheat:
                    return "<color=#FF7766><b>POR QUE OCURRE:</b></color> Superar 125 C cristaliza térmicamente el PET, quitándole elasticidad y provocando un reventón explosivo al inyectar alta presión.\n<color=#55EEFF><b>SOLUCION:</b></color> Apunte al Panel PID (en ROJO), presione <b>[E]</b> y reduzca a 105-110 C.";
                case TutorialStep.FaultUnderheatPearlescence:
                    return "<color=#FF7766><b>POR QUE OCURRE:</b></color> Estirar una preforma fría (<95 C) o sin estabilizar PV=SV provoca microfisuras blancas opacas llamadas blanqueamiento (Pearlescence).\n<color=#55EEFF><b>SOLUCION:</b></color> Apunte al Panel PID (en ROJO), presione <b>[E]</b> y restaure 105-110 C.";
                case TutorialStep.FaultOvenJam:
                    return "<color=#FF7766><b>POR QUE OCURRE:</b></color> Cargar una preforma torcida traba la cadena; al quedar detenida bajo las lámparas IR encendidas se carboniza (>145 C).\n<color=#55EEFF><b>SOLUCION:</b></color> Con guantes [G], retire la preforma atascada (en ROJO) con <b>[Clic Izq/Der]</b> y descártela en DESCARTE.";
                case TutorialStep.FaultTransferAndHumanErrors:
                    return "<color=#FF7766><b>POR QUE OCURREN:</b></color> Tardar >6s en el traspaso enfría asimétricamente la preforma (deformación lateral); operar sin guantes causa quemaduras; soltar el ciclo bimanual (<0.8s) bloquea el arranque.\n<color=#44FF88><b>LISTO:</b></color> Presione [Alt] y haga clic en <b>INICIAR JORNADA</b> para comenzar la jornada normal.";
                default:
                    return string.Empty;
            }
        }

        public string GetCurrentStepKeyControls()
        {
            if (CurrentMode == SimulationMode.FreeEvaluation)
            {
                return "[E] Controles/Máquina  |  [Clic Izq/Der] Brazos  |  [Alt] Cursor";
            }

            switch (CurrentStep)
            {
                case TutorialStep.EquipPpe:
                    return "[G] Equipar Guantes  |  [E] Estación EPP";
                case TutorialStep.PneumaticCheck:
                    return "[E] Manómetros / Válvula Neumática";
                case TutorialStep.OvenPowerAndPid:
                    return "[E] Perilla 1 (Encender) y Panel PID 2D";
                case TutorialStep.WaitThermalAndLoad:
                    return "[E] Perilla 2 (Cadena Husillos)";
                case TutorialStep.ThermalTransfer:
                    return "[Clic Izq] Brazo Izq  |  [Clic Der] Brazo Der";
                case TutorialStep.BimanualCycle:
                    return "[E] Modo AUTO  |  [Clic Izq + Der] Botones Verdes";
                case TutorialStep.InspectAndClassify:
                    return "[Clic Izq/Der] Retirar Bidón y Clasificar";
                case TutorialStep.FaultLowPressure:
                    return "[E] Válvula Neumática (Zona Roja)";
                case TutorialStep.FaultPidSpread:
                case TutorialStep.FaultPidOverheat:
                case TutorialStep.FaultUnderheatPearlescence:
                    return "[E] Cualquier PID (Zona Roja) -> Perfil Óptimo";
                case TutorialStep.FaultOvenJam:
                    return "[Clic Izq/Der] Retirar Preforma en Rojo -> DESCARTE";
                case TutorialStep.FaultTransferAndHumanErrors:
                    return "[Alt] Cursor -> Clic en INICIAR JORNADA";
                default:
                    return "[WASD] Mover | [E] Controles | [Clic] Brazos | [Alt] Cursor";
            }
        }

        public float GetStepProgress01()
        {
            if (CurrentMode == SimulationMode.FreeEvaluation)
            {
                return 1f;
            }

            return ((int)CurrentStep + 1f) / TotalTutorialSteps;
        }
    }
}
