using System;
using System.Collections.Generic;
using UnityEngine;

namespace LeBaoSimulator
{
    public class ShiftClockAndEventsManager : MonoBehaviour
    {
        public int StartHour = 8;
        public int StartMinute = 0;

        [Tooltip("Minutos simulados por cada segundo real (1.0 = reloj x60: 1 min simulado por segundo real).")]
        public float SimulatedMinutesPerRealSecond = 1.0f;

        [Tooltip("Segundos reales de gracia al iniciar Jornada Normal antes del primer incidente.")]
        public float InitialEventGraceSeconds = 18f;

        public float MinSecondsBetweenEvents = 26f;
        public float MaxSecondsBetweenEvents = 42f;

        public float TotalSimulatedMinutes { get; private set; }
        public int CurrentDay { get; private set; } = 1;
        public int CurrentHour => Mathf.FloorToInt(TotalSimulatedMinutes / 60f) % 24;
        public int CurrentMinute => Mathf.FloorToInt(TotalSimulatedMinutes) % 60;
        public int EventsTriggeredCount { get; private set; }
        public string LastEventTitle { get; private set; } = string.Empty;

        public event Action<string, string> OnShiftIncidentTriggered;

        private OvenThermalSystem ovenSystem;
        private BlowMoldingController blowMolder;
        private FirstPersonOperatorController operatorController;
        private TutorialAndScoreManager tutorialManager;
        private FaultZoneHighlighter faultHighlighter;

        private float nextEventCountdown;
        private bool wasInNormalShift;
        private readonly List<int> eventBag = new List<int>();
        private int lastEventId = -1;

        private void Awake()
        {
            TotalSimulatedMinutes = StartHour * 60f + StartMinute;
            nextEventCountdown = InitialEventGraceSeconds;
        }

        public void Configure(
            OvenThermalSystem oven,
            BlowMoldingController blow,
            FirstPersonOperatorController player,
            TutorialAndScoreManager tutorial,
            FaultZoneHighlighter highlighter)
        {
            ovenSystem = oven;
            blowMolder = blow;
            operatorController = player;
            tutorialManager = tutorial;
            faultHighlighter = highlighter;
        }

        public void ResetEventTimerForShiftStart()
        {
            nextEventCountdown = InitialEventGraceSeconds;
        }

        private void Update()
        {
            bool isPaused = operatorController != null && operatorController.IsModalPaused;
            if (!isPaused)
            {
                float prevDay = Mathf.Floor(TotalSimulatedMinutes / 1440f);
                TotalSimulatedMinutes += Time.deltaTime * SimulatedMinutesPerRealSecond;
                float newDay = Mathf.Floor(TotalSimulatedMinutes / 1440f);
                if (newDay > prevDay)
                {
                    CurrentDay++;
                }
            }

            if (tutorialManager == null)
            {
                return;
            }

            bool inNormalShift = tutorialManager.CurrentMode == SimulationMode.FreeEvaluation;
            if (inNormalShift && !wasInNormalShift)
            {
                nextEventCountdown = InitialEventGraceSeconds;
            }

            wasInNormalShift = inNormalShift;

            if (!inNormalShift || isPaused)
            {
                return;
            }

            bool hasActiveFault = faultHighlighter != null && faultHighlighter.HasAnyActiveFault;
            bool isBlowCycleRunning = blowMolder != null
                && blowMolder.CurrentStage != BlowCycleStage.Idle
                && blowMolder.CurrentStage != BlowCycleStage.CycleComplete;

            if (hasActiveFault || isBlowCycleRunning)
            {
                return;
            }

            nextEventCountdown -= Time.deltaTime;
            if (nextEventCountdown <= 0f)
            {
                TriggerRandomShiftIncident();
                nextEventCountdown = UnityEngine.Random.Range(MinSecondsBetweenEvents, MaxSecondsBetweenEvents);
            }
        }

        private void TriggerRandomShiftIncident()
        {
            if (eventBag.Count == 0)
            {
                RefillEventBag();
            }

            int pickIndex = UnityEngine.Random.Range(0, eventBag.Count);
            int eventId = eventBag[pickIndex];
            if (eventId == lastEventId && eventBag.Count > 1)
            {
                pickIndex = (pickIndex + 1) % eventBag.Count;
                eventId = eventBag[pickIndex];
            }

            eventBag.RemoveAt(pickIndex);
            lastEventId = eventId;
            EventsTriggeredCount++;

            switch (eventId)
            {
                case 0:
                    if (ovenSystem != null)
                    {
                        ovenSystem.InjectPidMiscalibration(true);
                        EmitIncident(
                            "CAMBIO DE TEMPERATURA (SOBRECALENTAMIENTO)",
                            "INCIDENTE JORNADA: Fluctuación eléctrica elevó el Horno (>135 C). Revise la zona roja del Panel PID y baje a 105-110 C.");
                    }

                    break;

                case 1:
                    if (ovenSystem != null)
                    {
                        ovenSystem.InjectPidUnderheatFault();
                        EmitIncident(
                            "CAMBIO DE TEMPERATURA (BAJA TEMP.)",
                            "INCIDENTE JORNADA: Baja tensión en lámparas IR enfrió el Horno (<85 C). Abra el Panel PID resaltado en rojo y suba a ~108 C.");
                    }

                    break;

                case 2:
                    if (ovenSystem != null)
                    {
                        ovenSystem.InjectPidMiscalibration(false);
                        EmitIncident(
                            "DESBALANCE TERMICO PID",
                            "INCIDENTE JORNADA: Deriva térmica entre zonas superiores e inferiores del Horno. Equilibre las 12 zonas PID (zona roja).");
                    }

                    break;

                case 3:
                    if (blowMolder != null)
                    {
                        blowMolder.InjectLowAirPressureFault();
                        EmitIncident(
                            "CAIDA DE PRESION NEUMATICA",
                            "INCIDENTE JORNADA: Cayó la presión de aire comprimido (<2.0 MPa). Calibre la Válvula Reguladora resaltada en rojo.");
                    }

                    break;

                case 4:
                    if (ovenSystem != null)
                    {
                        int spindleIdx = ovenSystem.TriggerJamOnFrontmostSpindle();
                        EmitIncident(
                            "ERROR HUMANO: PREFORMA TORCIDA",
                            $"ERROR HUMANO: Auxiliar cargó mal una preforma en el Husillo #{spindleIdx + 1} (zona frontal) causando atasco. Retire la pieza en rojo y descártela.");
                    }

                    break;

                case 5:
                    if (operatorController != null)
                    {
                        operatorController.ForceUnequipGlovesForIncident();
                        faultHighlighter?.FlagGlovesIncident(true);
                        EmitIncident(
                            "ERROR HUMANO / EPP: SIN GUANTES",
                            "ERROR HUMANO (EPP): Guante térmico dañado/retirado durante el turno. Reequipe protección [G] o en Estación EPP (en rojo).");
                    }

                    break;

                case 6:
                    if (blowMolder != null)
                    {
                        blowMolder.ForceManualModeForIncident();
                        faultHighlighter?.FlagManualModeIncident(true);
                        EmitIncident(
                            "ERROR HUMANO: BF541 EN MANUAL",
                            "ERROR HUMANO: Un auxiliar dejó el controlador BF541 en modo MANUAL. Presione Ctrl_0 (en rojo) para volver a AUTO.");
                    }

                    break;

                case 7:
                    if (blowMolder != null)
                    {
                        blowMolder.TriggerEmergencyStopForIncident();
                        EmitIncident(
                            "ERROR HUMANO: STOP ACCIDENTAL",
                            "ERROR HUMANO: Se golpeó la Parada de Emergencia (STOP). Libere el botón STOP en rojo y presione CLEAR (Ctrl_1).");
                    }

                    break;

                case 8:
                    if (ovenSystem != null)
                    {
                        ovenSystem.ForceSetConveyor(false);
                        faultHighlighter?.FlagConveyorOffIncident(true);
                        EmitIncident(
                            "ERROR HUMANO: CADENA DETENIDA",
                            "ERROR HUMANO: Se apagó por descuido la Perilla 2 (Cadena del horno). Reactívela en la zona resaltada en rojo.");
                    }

                    break;

                case 9:
                    if (ovenSystem != null)
                    {
                        ovenSystem.InjectNeckOverheatFault();
                        EmitIncident(
                            "FALLA TERMICA: DEFORMACION DE PICO (A-D)",
                            "INCIDENTE JORNADA: Lámparas superiores A-D superaron 124 C; riesgo de ablandar y deformar el pico. Baje zonas A-D a 102-108 C.");
                    }

                    break;

                case 10:
                    if (ovenSystem != null)
                    {
                        ovenSystem.InjectBaseScorchFault();
                        EmitIncident(
                            "FALLA TERMICA: BASE QUEMADA (I-L)",
                            "INCIDENTE JORNADA: Lámparas inferiores I-L superaron 126 C; riesgo de base quemada/cristalizada. Baje zonas I-L a 102-108 C.");
                    }

                    break;
            }
        }

        private void EmitIncident(string title, string alertMessage)
        {
            LastEventTitle = title;
            OnShiftIncidentTriggered?.Invoke(title, alertMessage);
        }

        private void RefillEventBag()
        {
            eventBag.Clear();
            for (int i = 0; i < 11; i++)
            {
                eventBag.Add(i);
            }
        }

        public string GetFormattedTime()
        {
            return $"{CurrentHour:00}:{CurrentMinute:00}";
        }

        public string GetShiftPeriodLabel()
        {
            int h = CurrentHour;
            if (h >= 6 && h < 14)
            {
                return "TURNO MAÑANA (06-14h)";
            }

            if (h >= 14 && h < 22)
            {
                return "TURNO TARDE (14-22h)";
            }

            return "TURNO NOCHE (22-06h)";
        }

        public int GetSpeedMultiplier()
        {
            return Mathf.Max(1, Mathf.RoundToInt(SimulatedMinutesPerRealSecond * 60f));
        }
    }
}
