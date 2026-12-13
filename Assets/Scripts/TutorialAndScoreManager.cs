using UnityEngine;

namespace LeBaoSimulator
{
    public class TutorialAndScoreManager : MonoBehaviour
    {
        public SimulationMode CurrentMode { get; private set; } = SimulationMode.GuidedTutorial;
        public TutorialStep CurrentStep { get; private set; } = TutorialStep.EquipPpe;

        public int SafetyScore { get; private set; } = 100;
        public int QualityScore { get; private set; } = 100;
        public int TimeScore { get; private set; } = 100;
        public int TotalBottlesProduced { get; private set; }
        public int ApprovedBottlesCount { get; private set; }
        public int ScrapBottlesCount { get; private set; }
        public int CorrectClassifications { get; private set; }

        private int cumulativeQualityPoints;
        private int cumulativeTimePoints;

        public void ToggleMode()
        {
            CurrentMode = CurrentMode == SimulationMode.GuidedTutorial
                ? SimulationMode.FreeEvaluation
                : SimulationMode.GuidedTutorial;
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
                        CurrentStep = TutorialStep.PneumaticCheck;
                    }

                    break;

                case TutorialStep.PneumaticCheck:
                    if (blowMolder.PneumaticChecked && blowMolder.ArePneumaticsValid())
                    {
                        CurrentStep = TutorialStep.OvenPowerAndPid;
                    }

                    break;

                case TutorialStep.OvenPowerAndPid:
                    if (oven.HeatersEnabled)
                    {
                        CurrentStep = TutorialStep.WaitThermalAndLoad;
                    }

                    break;

                case TutorialStep.WaitThermalAndLoad:
                    if (oven.HeatersEnabled && oven.ConveyorEnabled && oven.IsThermallyStabilized() && oven.HasAnyReadyHotPreform())
                    {
                        CurrentStep = TutorialStep.ThermalTransfer;
                    }

                    break;

                case TutorialStep.ThermalTransfer:
                    if (blowMolder.HasLoadedPreform)
                    {
                        CurrentStep = TutorialStep.BimanualCycle;
                    }

                    break;

                case TutorialStep.BimanualCycle:
                    if (blowMolder.HasFinishedBottle || player.CurrentHeldKind == HeldItemKind.FinishedBottle)
                    {
                        CurrentStep = TutorialStep.InspectAndClassify;
                    }

                    break;
            }
        }

        public void NotifyBottleClassified(BottleInspectionResult result, bool classifiedAsApproved)
        {
            TotalBottlesProduced++;
            bool correctClassification = result.IsApproved == classifiedAsApproved;

            if (result.IsApproved)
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
                CurrentStep = TutorialStep.ThermalTransfer;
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
                return "EVALUACION LIBRE";
            }

            return $"PASO {(int)CurrentStep + 1} DE 7";
        }

        public string GetCurrentStepTitle()
        {
            if (CurrentMode == SimulationMode.FreeEvaluation)
            {
                return "OPERACION AUTONOMA";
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
                default:
                    return "SIMULADOR LEBAO";
            }
        }

        public string GetCurrentStepInstruction()
        {
            if (CurrentMode == SimulationMode.FreeEvaluation)
            {
                return "Ejecute el proceso completo de forma autónoma: EPP, verificación neumática, ajuste PID (clic en cualquier PID), traspaso <5s, arranque bimanual (Clic Izq + Clic Der) y clasificación.";
            }

            switch (CurrentStep)
            {
                case TutorialStep.EquipPpe:
                    return "Presione [G] o haga clic en la estación de Guantes EPP señalada por la flecha 3D para equipar protección térmica.";
                case TutorialStep.PneumaticCheck:
                    return "Verifique los manómetros o la válvula neumática de la L-BS511 (Baja: 0.8-1.0 MPa, Alta: 2.5-3.5 MPa y STOP liberado).";
                case TutorialStep.OvenPowerAndPid:
                    return "Active Perilla 1 (Calefactores IR). Puede hacer clic en cualquier controlador PID (A-L) para abrir el panel 2D de temperaturas.";
                case TutorialStep.WaitThermalAndLoad:
                    return "Active Perilla 2 (Cadena transportadora) y espere a que PV alcance SV (~105-110 C) y caliente la preforma.";
                case TutorialStep.ThermalTransfer:
                    return "Agarre una preforma caliente del horno con Clic Izq o Der y colóquela dentro de la cavidad del molde L-BS511 en menos de 5 segundos.";
                case TutorialStep.BimanualCycle:
                    return "Active modo AUTO (Ctrl_0 en BF541). Luego mantenga Clic Izq en Boton_Verde_Izq y presione Clic Der en Boton_Verde_Der (o ambos clics frente al panel).";
                case TutorialStep.InspectAndClassify:
                    return "Retire el bidón terminado del molde, observe su transparencia/forma y deposítelo en estación APTO o DESCARTE.";
                default:
                    return string.Empty;
            }
        }

        public string GetCurrentStepKeyControls()
        {
            switch (CurrentStep)
            {
                case TutorialStep.EquipPpe:
                    return "[G] Equipar Guantes  |  [Clic Izq/Der] Estación EPP";
                case TutorialStep.PneumaticCheck:
                    return "[Clic Izq/Der] Manómetros / Válvula Aire";
                case TutorialStep.OvenPowerAndPid:
                    return "[Clic Izq/Der] Perilla 1 y Panel PID 2D";
                case TutorialStep.WaitThermalAndLoad:
                    return "[Clic Izq/Der] Perilla 2 (Cadena Husillos)";
                case TutorialStep.ThermalTransfer:
                    return "[Clic Izq] Mano Izq  |  [Clic Der] Mano Der";
                case TutorialStep.BimanualCycle:
                    return "[Clic Izq + Clic Der] Botones Verdes Simultáneos";
                case TutorialStep.InspectAndClassify:
                    return "[Clic Izq/Der] Tomar Bidón y Clasificar";
                default:
                    return "[WASD] Mover | [M] Audio | [F] Modo | [Tab] Cursor";
            }
        }

        public float GetStepProgress01()
        {
            if (CurrentMode == SimulationMode.FreeEvaluation)
            {
                return 1f;
            }

            return ((int)CurrentStep + 1) / 7f;
        }
    }
}
