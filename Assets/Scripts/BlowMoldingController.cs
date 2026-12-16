using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace LeBaoSimulator
{
    public class BlowMoldingController : MonoBehaviour
    {
        public Transform FixedMoldHalf;
        public Transform MovingMoldHalf;
        public Transform StretchNozzleHead;
        public Transform HighPressureNeedlePivot;
        public Transform LowPressureNeedlePivot;
        public TMP_Text Bf541LcdText;
        public Transform Bf541AutoKeyTransform;
        public Transform LeftGreenButton;
        public Transform RightGreenButton;
        public Transform EmergencyStopButton;
        public GameObject SampleBottleReference;
        public GameObject SamplePreformReference;

        public float LowPressureMpa = 0.90f;
        public float HighPressureMpa = 3.00f;
        public float PreBlowDuration = 0.9f;
        public float HighBlowDuration = 1.4f;
        public float ExhaustDuration = 0.9f;
        public float BimanualWindowSeconds = 0.8f;
        public float StretchRodWorldStroke = 0.22f;

        public bool IsAutoMode { get; private set; }
        public bool IsEmergencyStopPressed { get; private set; }
        public bool PneumaticChecked { get; private set; }
        public BlowCycleStage CurrentStage { get; private set; } = BlowCycleStage.Idle;
        public bool HasLoadedPreform => loadedPreformData != null;
        public bool HasFinishedBottle => currentBottleObject != null;
        public bool IsLeftGreenHeld => leftGreenHeld;
        public bool IsRightGreenHeld => rightGreenHeld;
        public BottleInspectionResult LastInspectionResult { get; private set; }

        public event Action<string> OnMachineAlert;
        public event Action OnBimanualViolation;
        public event Action<BottleInspectionResult> OnCycleFinished;
        public event Action OnBlowoutOccurred;

        private QualityEvaluator qualityEvaluator;
        private IndustrialAudioManager audioManager;

        private Vector3 movingMoldOpenWorldPos;
        private Vector3 nozzleHomeWorldPos;
        private Vector3 leftBtnHomeLocalPos;
        private Vector3 rightBtnHomeLocalPos;
        private Vector3 stopBtnHomeLocalPos;

        private float displayedLowPressure;
        private float displayedHighPressure;
        private bool leftGreenHeld;
        private bool rightGreenHeld;
        private float leftReleaseTimestamp = -10f;
        private float rightReleaseTimestamp = -10f;
        private bool leftAwaitingPair;
        private bool rightAwaitingPair;

        private int selectedParamIndex;
        private string activeAlarmMessage = string.Empty;

        private PreformThermalData loadedPreformData;
        private GameObject moldPreformVisual;
        private GameObject currentBottleObject;
        private Coroutine activeCycleCoroutine;
        private float lcdRefreshTimer;
        private float moldClosedFactor;
        private float nozzleDescendFactor;

        public void ConfigureServices(QualityEvaluator evaluator, IndustrialAudioManager audio)
        {
            qualityEvaluator = evaluator;
            audioManager = audio;
        }

        private void Start()
        {
            if (MovingMoldHalf != null)
            {
                movingMoldOpenWorldPos = MovingMoldHalf.position;
            }

            if (StretchNozzleHead != null)
            {
                nozzleHomeWorldPos = StretchNozzleHead.position;
            }

            if (LeftGreenButton != null)
            {
                leftBtnHomeLocalPos = LeftGreenButton.localPosition;
            }

            if (RightGreenButton != null)
            {
                rightBtnHomeLocalPos = RightGreenButton.localPosition;
            }

            if (EmergencyStopButton != null)
            {
                stopBtnHomeLocalPos = EmergencyStopButton.localPosition;
            }

            displayedLowPressure = LowPressureMpa;
            displayedHighPressure = HighPressureMpa;
            UpdateGaugeNeedles(1f);
            UpdateLcdDisplay();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            SanitizeCycleStage();
            UpdateBimanualTimeout();
            UpdateLoadedPreformCooling(dt);
            UpdateGaugeNeedles(dt * 8f);
            UpdateButtonVisuals(dt);

            lcdRefreshTimer += dt;
            if (lcdRefreshTimer >= 0.12f)
            {
                lcdRefreshTimer = 0f;
                UpdateLcdDisplay();
            }
        }

        private void SanitizeCycleStage()
        {
            if (activeCycleCoroutine != null)
            {
                return;
            }

            if (IsEmergencyStopPressed)
            {
                return;
            }

            if (currentBottleObject != null)
            {
                if (CurrentStage != BlowCycleStage.CycleComplete)
                {
                    CurrentStage = BlowCycleStage.CycleComplete;
                    UpdateLcdDisplay();
                }

                return;
            }

            if (CurrentStage != BlowCycleStage.Idle)
            {
                if (moldClosedFactor > 0.01f || nozzleDescendFactor > 0.01f)
                {
                    SetNozzleFactor(0f);
                    SetMoldFactor(0f);
                }

                CurrentStage = BlowCycleStage.Idle;
                UpdateLcdDisplay();
            }
        }

        private void UpdateLoadedPreformCooling(float dt)
        {
            if (loadedPreformData == null || HasFinishedBottle)
            {
                return;
            }

            if (CurrentStage != BlowCycleStage.Idle && CurrentStage != BlowCycleStage.EmergencyStopped)
            {
                return;
            }

            float coolRate = 1.6f * dt;
            loadedPreformData.NeckTemp = Mathf.Max(24f, loadedPreformData.NeckTemp - coolRate * 1.1f);
            loadedPreformData.BodyTemp = Mathf.Max(24f, loadedPreformData.BodyTemp - coolRate * 0.95f);
            loadedPreformData.BaseTemp = Mathf.Max(24f, loadedPreformData.BaseTemp - coolRate);
            loadedPreformData.TransferElapsedSeconds += dt * 0.5f;
            loadedPreformData.IsHot = loadedPreformData.AverageTemp >= 55f;
        }

        private void UpdateBimanualTimeout()
        {
            float now = Time.time;
            if (!leftGreenHeld && leftAwaitingPair && now - leftReleaseTimestamp > BimanualWindowSeconds)
            {
                leftAwaitingPair = false;
                TriggerBimanualViolation();
            }

            if (!rightGreenHeld && rightAwaitingPair && now - rightReleaseTimestamp > BimanualWindowSeconds)
            {
                rightAwaitingPair = false;
                TriggerBimanualViolation();
            }
        }

        private void TriggerBimanualViolation()
        {
            activeAlarmMessage = "ERR BIMANUAL (<0.8s)";
            audioManager?.PlayAlarm();
            OnBimanualViolation?.Invoke();
            OnMachineAlert?.Invoke("ALERTA SEGURIDAD BIMANUAL: Mantenga Clic Izq en Boton_Verde_Izq y presione Clic Der en Boton_Verde_Der simultáneamente.");
            UpdateLcdDisplay();
        }

        private void UpdateGaugeNeedles(float lerpFactor)
        {
            float targetLow = IsEmergencyStopPressed ? 0f : LowPressureMpa;
            float targetHigh = IsEmergencyStopPressed ? 0f : HighPressureMpa;

            if (CurrentStage == BlowCycleStage.PreBlow)
            {
                targetLow *= 0.86f;
            }
            else if (CurrentStage == BlowCycleStage.HighPressureBlow)
            {
                targetHigh *= 0.88f;
            }
            else if (CurrentStage == BlowCycleStage.Exhaust)
            {
                targetHigh *= 0.72f;
                targetLow *= 0.90f;
            }

            displayedLowPressure = Mathf.Lerp(displayedLowPressure, targetLow, Mathf.Clamp01(lerpFactor));
            displayedHighPressure = Mathf.Lerp(displayedHighPressure, targetHigh, Mathf.Clamp01(lerpFactor));

            ApplyGaugeRotation(LowPressureNeedlePivot, displayedLowPressure, 2.5f);
            ApplyGaugeRotation(HighPressureNeedlePivot, displayedHighPressure, 4.0f);
        }

        private static void ApplyGaugeRotation(Transform pivot, float valueMpa, float maxMpa)
        {
            if (pivot == null)
            {
                return;
            }

            float normalized = Mathf.Clamp01(valueMpa / maxMpa);
            float worldZAngle = Mathf.Lerp(-135f, 135f, normalized);
            pivot.rotation = Quaternion.Euler(0f, 0f, worldZAngle);
        }

        private void UpdateButtonVisuals(float dt)
        {
            if (EmergencyStopButton != null)
            {
                Vector3 target = IsEmergencyStopPressed
                    ? stopBtnHomeLocalPos + new Vector3(0f, 0.015f, 0f)
                    : stopBtnHomeLocalPos;
                EmergencyStopButton.localPosition = Vector3.Lerp(EmergencyStopButton.localPosition, target, dt * 14f);
            }

            if (LeftGreenButton != null)
            {
                Vector3 target = leftGreenHeld ? leftBtnHomeLocalPos + new Vector3(0f, 0.014f, 0f) : leftBtnHomeLocalPos;
                LeftGreenButton.localPosition = Vector3.Lerp(LeftGreenButton.localPosition, target, dt * 18f);
            }

            if (RightGreenButton != null)
            {
                Vector3 target = rightGreenHeld ? rightBtnHomeLocalPos + new Vector3(0f, 0.014f, 0f) : rightBtnHomeLocalPos;
                RightGreenButton.localPosition = Vector3.Lerp(RightGreenButton.localPosition, target, dt * 18f);
            }
        }

        public bool LoadPreformIntoMold(PreformThermalData data)
        {
            SanitizeCycleStage();

            if (IsEmergencyStopPressed)
            {
                OnMachineAlert?.Invoke("PARADA DE EMERGENCIA ACTIVA: Libere Boton_STOP_Emergencia antes de cargar una preforma.");
                return false;
            }

            if (CurrentStage != BlowCycleStage.Idle)
            {
                OnMachineAlert?.Invoke("No puede cargar preforma mientras la sopladora está en ciclo o con bidón en molde.");
                return false;
            }

            if (HasLoadedPreform || HasFinishedBottle)
            {
                OnMachineAlert?.Invoke("El molde ya contiene una pieza. Retire el bidón o reinicie antes de cargar otra.");
                return false;
            }

            loadedPreformData = data.Clone();
            SpawnMoldPreformVisual();
            activeAlarmMessage = string.Empty;
            UpdateLcdDisplay();
            return true;
        }

        private void SpawnMoldPreformVisual()
        {
            if (moldPreformVisual != null)
            {
                Destroy(moldPreformVisual);
            }

            Vector3 cavityCenter = GetMoldCavityWorldPosition();
            if (SamplePreformReference != null)
            {
                moldPreformVisual = Instantiate(SamplePreformReference);
                moldPreformVisual.name = "Molde_Preforma_Cargada";
                moldPreformVisual.SetActive(true);
                RemoveCollidersAndInteractables(moldPreformVisual);
                moldPreformVisual.transform.position = cavityCenter + new Vector3(0f, 0.08f, 0f);
                moldPreformVisual.transform.rotation = Quaternion.identity;
            }
            else
            {
                moldPreformVisual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                moldPreformVisual.name = "Molde_Preforma_Cargada";
                RemoveCollidersAndInteractables(moldPreformVisual);
                moldPreformVisual.transform.position = cavityCenter;
                moldPreformVisual.transform.localScale = new Vector3(0.06f, 0.14f, 0.06f);
            }
        }

        public GameObject TakeFinishedBottle(out BottleInspectionResult result)
        {
            result = LastInspectionResult;
            if (currentBottleObject == null || activeCycleCoroutine != null)
            {
                return null;
            }

            GameObject bottle = currentBottleObject;
            currentBottleObject = null;
            loadedPreformData = null;
            CurrentStage = BlowCycleStage.Idle;
            UpdateLcdDisplay();
            return bottle;
        }

        public Transform GetCurrentBottleTransform()
        {
            return currentBottleObject != null ? currentBottleObject.transform : null;
        }

        public bool IsBlockedByError(out string reason)
        {
            if (IsEmergencyStopPressed || CurrentStage == BlowCycleStage.EmergencyStopped)
            {
                reason = "Parada de Emergencia (STOP) activa";
                return true;
            }

            if (!ArePneumaticsValid())
            {
                reason = $"Presión neumática fuera de rango (LP {LowPressureMpa:0.2} / HP {HighPressureMpa:0.2} MPa)";
                return true;
            }

            if (!IsAutoMode)
            {
                reason = "Controlador BF541 en modo MANUAL";
                return true;
            }

            if (!string.IsNullOrEmpty(activeAlarmMessage))
            {
                reason = activeAlarmMessage;
                return true;
            }

            reason = string.Empty;
            return false;
        }

        public bool CanExtractLoadedPreform(bool hasExternalPlantFault, out string reason)
        {
            reason = string.Empty;
            if (!HasLoadedPreform || HasFinishedBottle)
            {
                return false;
            }

            if (CurrentStage != BlowCycleStage.Idle && CurrentStage != BlowCycleStage.EmergencyStopped)
            {
                return false;
            }

            if (IsBlockedByError(out reason))
            {
                return true;
            }

            if (hasExternalPlantFault)
            {
                reason = "Falla activa en planta";
                return true;
            }

            if (loadedPreformData.AverageTemp < 95f || loadedPreformData.TransferElapsedSeconds > 6.0f)
            {
                reason = $"Preforma enfriada ({loadedPreformData.AverageTemp:0.0} C)";
                return true;
            }

            return false;
        }

        public PreformThermalData ExtractLoadedPreform()
        {
            if (!HasLoadedPreform || HasFinishedBottle)
            {
                return null;
            }

            if (CurrentStage != BlowCycleStage.Idle && CurrentStage != BlowCycleStage.EmergencyStopped)
            {
                return null;
            }

            if (moldClosedFactor > 0.01f || nozzleDescendFactor > 0.01f)
            {
                SetNozzleFactor(0f);
                SetMoldFactor(0f);
            }

            PreformThermalData extracted = loadedPreformData.Clone();
            loadedPreformData = null;

            if (moldPreformVisual != null)
            {
                Destroy(moldPreformVisual);
                moldPreformVisual = null;
            }

            UpdateLcdDisplay();
            return extracted;
        }

        public PreformThermalData GetLoadedPreformSnapshot()
        {
            return loadedPreformData;
        }

        public void SetGreenButtonHoldState(int buttonSubIndex, bool isHeld)
        {
            bool isLeftButton = buttonSubIndex == 0;
            float now = Time.time;

            if (isHeld)
            {
                audioManager?.PlayClick();

                if (IsEmergencyStopPressed)
                {
                    activeAlarmMessage = "STOP EMERGENCIA";
                    audioManager?.PlayAlarm();
                    OnMachineAlert?.Invoke("PARADA DE EMERGENCIA ACTIVA: Libere Boton_STOP_Emergencia y presione CLEAR.");
                    UpdateLcdDisplay();
                    return;
                }

                if (CurrentStage != BlowCycleStage.Idle)
                {
                    return;
                }

                if (isLeftButton)
                {
                    leftGreenHeld = true;
                    if (rightGreenHeld || (rightAwaitingPair && now - rightReleaseTimestamp <= BimanualWindowSeconds))
                    {
                        leftAwaitingPair = false;
                        rightAwaitingPair = false;
                        TryStartAutomaticCycle();
                    }
                    else
                    {
                        leftAwaitingPair = true;
                    }
                }
                else
                {
                    rightGreenHeld = true;
                    if (leftGreenHeld || (leftAwaitingPair && now - leftReleaseTimestamp <= BimanualWindowSeconds))
                    {
                        leftAwaitingPair = false;
                        rightAwaitingPair = false;
                        TryStartAutomaticCycle();
                    }
                    else
                    {
                        rightAwaitingPair = true;
                    }
                }
            }
            else
            {
                if (isLeftButton)
                {
                    leftGreenHeld = false;
                    if (leftAwaitingPair)
                    {
                        leftReleaseTimestamp = now;
                    }
                }
                else
                {
                    rightGreenHeld = false;
                    if (rightAwaitingPair)
                    {
                        rightReleaseTimestamp = now;
                    }
                }
            }
        }

        private void TryStartAutomaticCycle()
        {
            if (!IsAutoMode)
            {
                activeAlarmMessage = "PONER EN AUTO";
                audioManager?.PlayAlarm();
                OnMachineAlert?.Invoke("BF541 en modo MANUAL: Presione Ctrl_0 en el controlador BF541 para activar modo AUTO.");
                UpdateLcdDisplay();
                return;
            }

            if (!HasLoadedPreform)
            {
                activeAlarmMessage = "SIN PREFORMA";
                audioManager?.PlayAlarm();
                OnMachineAlert?.Invoke("MOLDE VACIO: Cargue una preforma caliente del horno dentro del molde antes de iniciar.");
                UpdateLcdDisplay();
                return;
            }

            if (LowPressureMpa < 0.55f)
            {
                activeAlarmMessage = "BAJA PRESION CRIT";
                audioManager?.PlayAlarm();
                OnMachineAlert?.Invoke($"PRESION BAJA INSUFICIENTE ({LowPressureMpa:0.00} MPa): Se requiere 0.80-1.00 MPa para cierre neumático.");
                UpdateLcdDisplay();
                return;
            }

            if (!IsLowPressureInRange())
            {
                OnMachineAlert?.Invoke($"Advertencia: Baja presión fuera de rango óptimo ({LowPressureMpa:0.00} MPa; óptimo 0.80-1.00 MPa).");
            }
            else if (!IsHighPressureInRange())
            {
                OnMachineAlert?.Invoke($"Advertencia: Alta presión baja ({HighPressureMpa:0.00} MPa; óptimo 2.50-3.50 MPa) - Posible soplado incompleto.");
            }

            activeAlarmMessage = string.Empty;
            activeCycleCoroutine = StartCoroutine(ExecuteBlowCycleRoutine());
        }

        private IEnumerator ExecuteBlowCycleRoutine()
        {
            CurrentStage = BlowCycleStage.MoldClosing;
            UpdateLcdDisplay();
            audioManager?.PlayMoldClose();
            yield return AnimateMold(0f, 1f, 1.15f);

            CurrentStage = BlowCycleStage.SealingAndStretching;
            UpdateLcdDisplay();
            audioManager?.PlayStretchActuator();
            yield return AnimateNozzle(0f, 1f, 0.95f);

            CurrentStage = BlowCycleStage.PreBlow;
            UpdateLcdDisplay();
            audioManager?.PlayPreBlow();
            yield return new WaitForSeconds(PreBlowDuration);

            CurrentStage = BlowCycleStage.HighPressureBlow;
            UpdateLcdDisplay();
            audioManager?.PlayHighBlow();

            BottleInspectionResult evaluation = qualityEvaluator != null
                ? qualityEvaluator.Evaluate(loadedPreformData, LowPressureMpa, HighPressureMpa)
                : new BottleInspectionResult
                {
                    DefectType = BottleDefectType.Approved,
                    IsApproved = true,
                    Title = "Bidón Apto"
                };

            LastInspectionResult = evaluation;

            if (evaluation.DefectType == BottleDefectType.CrystallizationBlowout)
            {
                yield return new WaitForSeconds(HighBlowDuration * 0.45f);
                activeAlarmMessage = "REVENTON PET!";
                audioManager?.PlayBlowout();
                OnBlowoutOccurred?.Invoke();
                OnMachineAlert?.Invoke("REVENTON EN MOLDE: Temperatura excesiva (>125 C) provocó cristalización y rotura durante el soplado.");
                yield return new WaitForSeconds(HighBlowDuration * 0.55f);
            }
            else
            {
                yield return new WaitForSeconds(HighBlowDuration);
            }

            SpawnEvaluatedBottleInMold(evaluation);

            CurrentStage = BlowCycleStage.Exhaust;
            UpdateLcdDisplay();
            audioManager?.PlayExhaust();
            yield return AnimateNozzle(1f, 0f, ExhaustDuration);

            CurrentStage = BlowCycleStage.MoldOpening;
            UpdateLcdDisplay();
            audioManager?.PlayMoldOpen();
            yield return AnimateMold(1f, 0f, 1.15f);

            activeCycleCoroutine = null;
            if (currentBottleObject != null)
            {
                Collider bottleCol = currentBottleObject.GetComponent<Collider>();
                if (bottleCol != null)
                {
                    bottleCol.enabled = true;
                }

                CurrentStage = BlowCycleStage.CycleComplete;
            }
            else
            {
                CurrentStage = BlowCycleStage.Idle;
            }

            UpdateLcdDisplay();
            OnCycleFinished?.Invoke(evaluation);
        }

        private void SpawnEvaluatedBottleInMold(BottleInspectionResult evaluation)
        {
            if (moldPreformVisual != null)
            {
                Destroy(moldPreformVisual);
                moldPreformVisual = null;
            }

            if (currentBottleObject != null)
            {
                Destroy(currentBottleObject);
                currentBottleObject = null;
            }

            Vector3 cavityCenter = GetMoldCavityWorldPosition();
            if (SampleBottleReference != null)
            {
                currentBottleObject = Instantiate(SampleBottleReference);
                currentBottleObject.name = "Bidon_Producido";
                currentBottleObject.SetActive(true);
                RemoveCollidersAndInteractables(currentBottleObject);

                currentBottleObject.transform.rotation = SampleBottleReference.transform.rotation;
                currentBottleObject.transform.localScale = SampleBottleReference.transform.lossyScale;

                Renderer[] renderers = currentBottleObject.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    Bounds b = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                    {
                        b.Encapsulate(renderers[i].bounds);
                    }

                    Vector3 offset = currentBottleObject.transform.position - b.center;
                    currentBottleObject.transform.position = cavityCenter + offset;
                }
                else
                {
                    currentBottleObject.transform.position = cavityCenter;
                }
            }
            else
            {
                currentBottleObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                currentBottleObject.name = "Bidon_Producido";
                RemoveCollidersAndInteractables(currentBottleObject);
                currentBottleObject.transform.position = cavityCenter;
                currentBottleObject.transform.localScale = new Vector3(0.24f, 0.24f, 0.24f);
            }

            if (qualityEvaluator != null)
            {
                qualityEvaluator.ApplyVisualDefects(currentBottleObject, evaluation);
            }

            BoxCollider col = currentBottleObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.32f, 0.52f, 0.32f);
            col.enabled = false;
            SimulatorInteractable interactable = currentBottleObject.AddComponent<SimulatorInteractable>();
            interactable.Type = InteractableType.BlownBottle;
            interactable.DisplayName = "Bidón 5 Galones Terminado";
            interactable.ActionHint = "[Clic Izq/Der] Retirar bidón del molde para inspeccionar";
        }

        private IEnumerator AnimateMold(float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                SetMoldFactor(Mathf.Lerp(from, to, t));
                yield return null;
            }

            SetMoldFactor(to);
        }

        private void SetMoldFactor(float closedFactor)
        {
            moldClosedFactor = Mathf.Clamp01(closedFactor);
            if (MovingMoldHalf != null && FixedMoldHalf != null)
            {
                MovingMoldHalf.position = Vector3.Lerp(movingMoldOpenWorldPos, FixedMoldHalf.position, moldClosedFactor);
            }
        }

        private IEnumerator AnimateNozzle(float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                SetNozzleFactor(Mathf.Lerp(from, to, t));
                yield return null;
            }

            SetNozzleFactor(to);
        }

        private void SetNozzleFactor(float descendFactor)
        {
            nozzleDescendFactor = Mathf.Clamp01(descendFactor);
            if (StretchNozzleHead != null)
            {
                StretchNozzleHead.position = nozzleHomeWorldPos + Vector3.down * (StretchRodWorldStroke * nozzleDescendFactor);
            }
        }

        public void ToggleEmergencyStop()
        {
            IsEmergencyStopPressed = !IsEmergencyStopPressed;
            audioManager?.PlaySwitch();

            if (IsEmergencyStopPressed)
            {
                if (activeCycleCoroutine != null)
                {
                    StopCoroutine(activeCycleCoroutine);
                    activeCycleCoroutine = null;
                }

                CurrentStage = BlowCycleStage.EmergencyStopped;
                activeAlarmMessage = "PARADA EMERGENCIA";
                audioManager?.PlayAlarm();
                OnMachineAlert?.Invoke("PARADA DE EMERGENCIA ACTIVADA: Presión neumática venteada y ciclo detenido.");
            }
            else
            {
                activeAlarmMessage = "LIBERADO - CLEAR";
                OnMachineAlert?.Invoke("STOP liberado. Presione Ctrl_1 (CLEAR) o Ctrl_2 (RESET) en BF541 para restablecer.");
            }

            UpdateLcdDisplay();
        }

        public void PressBf541CtrlKey(int ctrlIndex)
        {
            audioManager?.PlayClick();

            if (ctrlIndex == 0)
            {
                if (IsEmergencyStopPressed)
                {
                    OnMachineAlert?.Invoke("Libere el botón STOP de emergencia antes de cambiar a modo AUTO.");
                    return;
                }

                IsAutoMode = !IsAutoMode;
                activeAlarmMessage = string.Empty;
            }
            else if (ctrlIndex == 1)
            {
                activeAlarmMessage = string.Empty;
                if (!IsEmergencyStopPressed && CurrentStage == BlowCycleStage.EmergencyStopped)
                {
                    CurrentStage = BlowCycleStage.Idle;
                }
            }
            else if (ctrlIndex == 2)
            {
                if (activeCycleCoroutine != null)
                {
                    StopCoroutine(activeCycleCoroutine);
                    activeCycleCoroutine = null;
                }

                SetMoldFactor(0f);
                SetNozzleFactor(0f);
                activeAlarmMessage = string.Empty;
                if (!IsEmergencyStopPressed)
                {
                    CurrentStage = HasFinishedBottle ? BlowCycleStage.CycleComplete : BlowCycleStage.Idle;
                }
            }

            UpdateLcdDisplay();
        }

        public void PressBf541SetKey(int row, int col)
        {
            audioManager?.PlayClick();
            if (row == 0)
            {
                selectedParamIndex = col % 3;
            }
            else if (row == 1)
            {
                AdjustSelectedParameter(0.1f);
            }
            else
            {
                AdjustSelectedParameter(-0.1f);
            }

            UpdateLcdDisplay();
        }

        public void PressBf541ManKey(int row, int col)
        {
            audioManager?.PlayClick();
            if (IsAutoMode)
            {
                OnMachineAlert?.Invoke("Teclas manuales bloqueadas en modo AUTO. Cambie con Ctrl_0 a MANUAL para jog.");
                return;
            }

            if (IsEmergencyStopPressed)
            {
                OnMachineAlert?.Invoke("Libere STOP de emergencia para operar en manual.");
                return;
            }

            if (row == 0)
            {
                float target = col == 0 ? 1f : 0f;
                SetMoldFactor(target);
                audioManager?.PlayMoldClose();
            }
            else if (row == 1)
            {
                float target = col == 0 ? 1f : 0f;
                SetNozzleFactor(target);
                audioManager?.PlayStretchActuator();
            }
            else
            {
                audioManager?.PlayPreBlow();
            }

            UpdateLcdDisplay();
        }

        private void AdjustSelectedParameter(float delta)
        {
            if (selectedParamIndex == 0)
            {
                PreBlowDuration = Mathf.Clamp(PreBlowDuration + delta, 0.4f, 2.5f);
            }
            else if (selectedParamIndex == 1)
            {
                HighBlowDuration = Mathf.Clamp(HighBlowDuration + delta, 0.6f, 3.0f);
            }
            else
            {
                ExhaustDuration = Mathf.Clamp(ExhaustDuration + delta, 0.4f, 2.0f);
            }
        }

        public void InspectOrAdjustPneumatics(bool restoreOptimal)
        {
            PneumaticChecked = true;
            if (restoreOptimal)
            {
                LowPressureMpa = 0.90f;
                HighPressureMpa = 3.00f;
                audioManager?.PlaySwitch();
            }
            else
            {
                audioManager?.PlayClick();
            }

            UpdateLcdDisplay();
        }

        public void InjectLowAirPressureFault()
        {
            HighPressureMpa = 1.65f;
            LowPressureMpa = 0.72f;
            activeAlarmMessage = "PRESION ALTA BAJA";
            audioManager?.PlayExhaust();
            OnMachineAlert?.Invoke("FALLA SIMULADA: Caída de aire comprimido (Alta: 1.65 MPa < 2.2 MPa). El bidón saldrá sin definición.");
            UpdateLcdDisplay();
        }

        public void RestoreOptimalPneumatics()
        {
            LowPressureMpa = 0.90f;
            HighPressureMpa = 3.00f;
            IsEmergencyStopPressed = false;
            activeAlarmMessage = string.Empty;
            if (CurrentStage == BlowCycleStage.EmergencyStopped)
            {
                CurrentStage = BlowCycleStage.Idle;
            }

            UpdateLcdDisplay();
        }

        public void ForceManualModeForIncident()
        {
            IsAutoMode = false;
            activeAlarmMessage = "MODO MANUAL (ERR)";
            UpdateLcdDisplay();
        }

        public void TriggerEmergencyStopForIncident()
        {
            if (!IsEmergencyStopPressed)
            {
                ToggleEmergencyStop();
            }
        }

        public void SetAutoModeSilently(bool autoMode)
        {
            IsAutoMode = autoMode;
            UpdateLcdDisplay();
        }

        public bool IsLowPressureInRange()
        {
            return LowPressureMpa >= 0.8f && LowPressureMpa <= 1.0f;
        }

        public bool IsHighPressureInRange()
        {
            return HighPressureMpa >= 2.5f && HighPressureMpa <= 3.5f;
        }

        public bool ArePneumaticsValid()
        {
            return IsLowPressureInRange() && IsHighPressureInRange() && !IsEmergencyStopPressed;
        }

        public Vector3 GetMoldCavityWorldPosition()
        {
            if (FixedMoldHalf != null)
            {
                return FixedMoldHalf.position;
            }

            return transform.position + new Vector3(0f, 0.72f, 0.24f);
        }

        private void UpdateLcdDisplay()
        {
            if (Bf541LcdText == null)
            {
                return;
            }

            string modeStr = IsAutoMode ? "<color=#44FF88>AUTO</color>" : "<color=#FFCC33>MANUAL</color>";
            string stageStr = GetStageLabel();
            string alarmLine = string.IsNullOrEmpty(activeAlarmMessage)
                ? (HasLoadedPreform ? "<color=#55EEFF>PREFORMA: OK</color>" : "<color=#DDDDDD>MOLDE: VACIO</color>")
                : $"<color=#FF5544>ALM: {activeAlarmMessage}</color>";

            Bf541LcdText.text =
                $"<b>BF541 L-BS511 [{modeStr}]</b>\n" +
                $"<b>ETAPA: {stageStr}</b>\n" +
                $"<b>LP:{displayedLowPressure:0.00}  HP:{displayedHighPressure:0.00} MPa</b>\n" +
                $"PB:{PreBlowDuration:0.0}s HB:{HighBlowDuration:0.0}s EX:{ExhaustDuration:0.0}s\n" +
                $"<b>{alarmLine}</b>";
        }

        private string GetStageLabel()
        {
            switch (CurrentStage)
            {
                case BlowCycleStage.Idle:
                    return "LISTO";
                case BlowCycleStage.MoldClosing:
                    return "CIERRE MOLDE";
                case BlowCycleStage.SealingAndStretching:
                    return "SELLADO/ESTIRADO";
                case BlowCycleStage.PreBlow:
                    return "PRE-SOPLADO";
                case BlowCycleStage.HighPressureBlow:
                    return "SOPLADO ALTA";
                case BlowCycleStage.Exhaust:
                    return "ESCAPE AIRE";
                case BlowCycleStage.MoldOpening:
                    return "APERTURA MOLDE";
                case BlowCycleStage.CycleComplete:
                    return "BIDON LISTO";
                case BlowCycleStage.EmergencyStopped:
                    return "STOP EMERG.";
                default:
                    return "LISTO";
            }
        }

        private static void RemoveCollidersAndInteractables(GameObject root)
        {
            Collider[] cols = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                Destroy(cols[i]);
            }

            SimulatorInteractable[] ints = root.GetComponentsInChildren<SimulatorInteractable>(true);
            for (int i = 0; i < ints.Length; i++)
            {
                Destroy(ints[i]);
            }
        }
    }
}
