using System;
using TMPro;
using UnityEngine;

namespace LeBaoSimulator
{
    [Serializable]
    public class PidZoneRuntime
    {
        public string ZoneLetter;
        public float SetValue = 108f;
        public float ProcessValue = 24f;
        public float StepSize = 2f;
        public TMP_Text ScreenText;
    }

    [Serializable]
    public class SpindleRuntime
    {
        public Transform SpindleTransform;
        public GameObject PreformObject;
        public Renderer PreformRenderer;
        public bool HasPreform = true;
        public PreformThermalData ThermalData = new PreformThermalData();
        public Quaternion DefaultPreformLocalRotation;
        public Vector3 DefaultPreformLocalPosition;
        public float JamTimer;
        public float PathProgress;
        public float EmptyElapsed;
        public Material RuntimePreformMaterial;
    }

    public class OvenThermalSystem : MonoBehaviour
    {
        public float AmbientTemperature = 24f;
        public float HeatingInertiaRate = 0.28f;
        public float CoolingInertiaRate = 0.08f;
        public float PreformHeatTransferRate = 0.35f;
        public float SpindleRotationSpeed = 140f;
        public float ConveyorLoopSpeed = 0.058f;

        public PidZoneRuntime[] PidZones = new PidZoneRuntime[12];
        public TMP_Text GeneralTempScreen;
        public Renderer PilotLight1Renderer;
        public Renderer PilotLight2Renderer;
        public Transform Knob1Pivot;
        public Transform Knob2Pivot;
        public Renderer[] IrLampRenderers = new Renderer[14];
        public SpindleRuntime[] Spindles = new SpindleRuntime[7];

        public bool HeatersEnabled { get; private set; }
        public bool ConveyorEnabled { get; private set; }
        public bool HasActiveJam { get; private set; }
        public int JammedSpindleIndex { get; private set; } = -1;
        public bool UserAdjustedPid { get; private set; }

        public event Action<string> OnOvenAlert;
        public event Action<int> OnPreformJammed;

        private Quaternion knob1BaseLocalRot;
        private Quaternion knob2BaseLocalRot;
        private float knob1Angle;
        private float knob2Angle;
        private Material pilot1Mat;
        private Material pilot2Mat;
        private Material[] lampMaterials;
        private float uiRefreshTimer;
        private Vector3[] conveyorLoopPoints;
        private float[] conveyorSegmentLengths;
        private float conveyorTotalLength;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            InitializeDefaults();
        }

        private void Start()
        {
            CacheInitialTransformsAndMaterials();
            UpdateAllDisplays();
            UpdatePilotLights();
            UpdateIrLamps();
        }

        private void InitializeDefaults()
        {
            if (PidZones == null || PidZones.Length != 12)
            {
                PidZones = new PidZoneRuntime[12];
            }

            float[] defaultSetValues =
            {
                108f, 108f, 108f, 108f,
                110f, 110f, 110f, 110f,
                106f, 106f, 106f, 106f
            };

            for (int i = 0; i < 12; i++)
            {
                if (PidZones[i] == null)
                {
                    PidZones[i] = new PidZoneRuntime();
                }

                PidZones[i].ZoneLetter = ((char)('A' + i)).ToString();
                if (PidZones[i].SetValue < 40f)
                {
                    PidZones[i].SetValue = defaultSetValues[i];
                }

                PidZones[i].ProcessValue = AmbientTemperature;
                PidZones[i].StepSize = 2f;
            }
        }

        private void CacheInitialTransformsAndMaterials()
        {
            if (Knob1Pivot != null)
            {
                knob1BaseLocalRot = Knob1Pivot.localRotation;
            }

            if (Knob2Pivot != null)
            {
                knob2BaseLocalRot = Knob2Pivot.localRotation;
            }

            if (PilotLight1Renderer != null)
            {
                pilot1Mat = PilotLight1Renderer.material;
                pilot1Mat.EnableKeyword("_EMISSION");
            }

            if (PilotLight2Renderer != null)
            {
                pilot2Mat = PilotLight2Renderer.material;
                pilot2Mat.EnableKeyword("_EMISSION");
            }

            if (IrLampRenderers != null)
            {
                lampMaterials = new Material[IrLampRenderers.Length];
                for (int i = 0; i < IrLampRenderers.Length; i++)
                {
                    if (IrLampRenderers[i] != null)
                    {
                        lampMaterials[i] = IrLampRenderers[i].material;
                        lampMaterials[i].EnableKeyword("_EMISSION");
                    }
                }
            }

            if (Spindles != null)
            {
                for (int i = 0; i < Spindles.Length; i++)
                {
                    SpindleRuntime spindle = Spindles[i];
                    if (spindle == null)
                    {
                        continue;
                    }

                    if (spindle.ThermalData == null)
                    {
                        spindle.ThermalData = new PreformThermalData();
                    }

                    spindle.ThermalData.ResetToAmbient(AmbientTemperature);
                    if (spindle.PreformObject != null)
                    {
                        spindle.DefaultPreformLocalRotation = spindle.PreformObject.transform.localRotation;
                        spindle.DefaultPreformLocalPosition = spindle.PreformObject.transform.localPosition;
                        spindle.PreformRenderer = spindle.PreformObject.GetComponentInChildren<Renderer>();
                        if (spindle.PreformRenderer != null)
                        {
                            spindle.RuntimePreformMaterial = spindle.PreformRenderer.material;
                            spindle.RuntimePreformMaterial.EnableKeyword("_EMISSION");
                        }
                    }
                }
            }

            BuildConveyorLoopPath();
        }

        private void BuildConveyorLoopPath()
        {
            if (Spindles == null || Spindles.Length < 7)
            {
                return;
            }

            for (int i = 0; i < 7; i++)
            {
                if (Spindles[i] == null || Spindles[i].SpindleTransform == null)
                {
                    return;
                }
            }

            Vector3 p1 = Spindles[0].SpindleTransform.localPosition;
            Vector3 p2 = Spindles[1].SpindleTransform.localPosition;
            Vector3 p3 = Spindles[2].SpindleTransform.localPosition;
            Vector3 p4 = Spindles[3].SpindleTransform.localPosition;
            Vector3 p5 = Spindles[4].SpindleTransform.localPosition;
            Vector3 p6 = Spindles[5].SpindleTransform.localPosition;
            Vector3 p7 = Spindles[6].SpindleTransform.localPosition;

            Vector3 backApex = new Vector3((p5.x + p7.x) * 0.5f, Mathf.Max(p5.y, p7.y) + 0.055f, (p5.z + p7.z) * 0.5f);

            conveyorLoopPoints = new[]
            {
                p3,
                p6,
                p7,
                backApex,
                p5,
                p4,
                p1,
                p2
            };

            int pointCount = conveyorLoopPoints.Length;
            conveyorSegmentLengths = new float[pointCount];
            conveyorTotalLength = 0f;
            for (int i = 0; i < pointCount; i++)
            {
                Vector3 a = conveyorLoopPoints[i];
                Vector3 b = conveyorLoopPoints[(i + 1) % pointCount];
                float len = Vector3.Distance(a, b);
                conveyorSegmentLengths[i] = len;
                conveyorTotalLength += len;
            }

            int[] spindleToWaypoint = { 6, 7, 0, 5, 4, 1, 2 };
            for (int i = 0; i < 7; i++)
            {
                int wpIndex = spindleToWaypoint[i];
                float distToWp = 0f;
                for (int s = 0; s < wpIndex; s++)
                {
                    distToWp += conveyorSegmentLengths[s];
                }

                Spindles[i].PathProgress = conveyorTotalLength > 0.001f ? distToWp / conveyorTotalLength : i / 7f;
            }
        }

        private Vector3 EvaluateConveyorPath(float normalizedProgress)
        {
            if (conveyorLoopPoints == null || conveyorLoopPoints.Length < 2 || conveyorTotalLength <= 0.001f)
            {
                return Vector3.zero;
            }

            float wrapped = normalizedProgress - Mathf.Floor(normalizedProgress);
            float targetDist = wrapped * conveyorTotalLength;
            float accum = 0f;
            int count = conveyorLoopPoints.Length;

            for (int i = 0; i < count; i++)
            {
                float segLen = conveyorSegmentLengths[i];
                if (targetDist <= accum + segLen || i == count - 1)
                {
                    float localT = segLen > 0.0001f ? Mathf.Clamp01((targetDist - accum) / segLen) : 0f;
                    return Vector3.Lerp(conveyorLoopPoints[i], conveyorLoopPoints[(i + 1) % count], localT);
                }

                accum += segLen;
            }

            return conveyorLoopPoints[0];
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            SimulatePidTemperatures(dt);
            AnimateKnobs(dt);
            SimulateSpindlesAndPreforms(dt);
            UpdateIrLamps();

            uiRefreshTimer += dt;
            if (uiRefreshTimer >= 0.12f)
            {
                uiRefreshTimer = 0f;
                UpdateAllDisplays();
            }
        }

        private void SimulatePidTemperatures(float dt)
        {
            for (int i = 0; i < 12; i++)
            {
                PidZoneRuntime zone = PidZones[i];
                if (zone == null)
                {
                    continue;
                }

                float target = HeatersEnabled ? zone.SetValue : AmbientTemperature;
                float rate = HeatersEnabled ? HeatingInertiaRate : CoolingInertiaRate;
                float delta = target - zone.ProcessValue;
                float step = delta * rate * dt;
                float minSpeed = HeatersEnabled ? 1.8f * dt : 0.7f * dt;
                if (Mathf.Abs(delta) > 0.05f && Mathf.Abs(step) < minSpeed)
                {
                    step = Mathf.Sign(delta) * Mathf.Min(Mathf.Abs(delta), minSpeed);
                }

                zone.ProcessValue = Mathf.Clamp(zone.ProcessValue + step, AmbientTemperature, 180f);
            }
        }

        private void AnimateKnobs(float dt)
        {
            float target1 = HeatersEnabled ? 40f : -35f;
            float target2 = ConveyorEnabled ? 40f : -35f;
            knob1Angle = Mathf.Lerp(knob1Angle, target1, dt * 10f);
            knob2Angle = Mathf.Lerp(knob2Angle, target2, dt * 10f);

            if (Knob1Pivot != null)
            {
                Knob1Pivot.localRotation = knob1BaseLocalRot * Quaternion.Euler(0f, 0f, knob1Angle);
            }

            if (Knob2Pivot != null)
            {
                Knob2Pivot.localRotation = knob2BaseLocalRot * Quaternion.Euler(0f, 0f, knob2Angle);
            }
        }

        private void SimulateSpindlesAndPreforms(float dt)
        {
            if (Spindles == null)
            {
                return;
            }

            float neckZonePv = GetRowAveragePv(0, 4);
            float bodyZonePv = GetRowAveragePv(4, 8);
            float baseZonePv = GetRowAveragePv(8, 12);
            float spread = Mathf.Abs(neckZonePv - baseZonePv);

            for (int i = 0; i < Spindles.Length; i++)
            {
                SpindleRuntime spindle = Spindles[i];
                if (spindle == null)
                {
                    continue;
                }

                if (ConveyorEnabled && !HasActiveJam && spindle.SpindleTransform != null)
                {
                    spindle.SpindleTransform.Rotate(0f, 0f, SpindleRotationSpeed * dt, Space.Self);
                    if (conveyorLoopPoints != null && conveyorLoopPoints.Length >= 2)
                    {
                        float prevProgress = spindle.PathProgress;
                        spindle.PathProgress = (spindle.PathProgress + ConveyorLoopSpeed * dt) % 1f;
                        spindle.SpindleTransform.localPosition = EvaluateConveyorPath(spindle.PathProgress);

                        if (!spindle.HasPreform)
                        {
                            spindle.EmptyElapsed += dt;
                            bool wrappedIntoEntrance = prevProgress > spindle.PathProgress;
                            bool atEntranceZone = spindle.PathProgress >= 0f && spindle.PathProgress <= 0.10f && spindle.EmptyElapsed >= 0.9f;
                            if (wrappedIntoEntrance || atEntranceZone)
                            {
                                LoadColdPreformOntoSpindle(i, false);
                                spindle.EmptyElapsed = 0f;
                            }
                        }
                    }
                }

                if (!spindle.HasPreform || spindle.ThermalData == null)
                {
                    continue;
                }

                spindle.EmptyElapsed = 0f;

                PreformThermalData data = spindle.ThermalData;
                data.UpperLowerSpread = spread;

                if (ConveyorEnabled && HeatersEnabled && !HasActiveJam)
                {
                    data.NeckTemp = Mathf.MoveTowards(data.NeckTemp, neckZonePv, Mathf.Max(6f, Mathf.Abs(neckZonePv - data.NeckTemp) * PreformHeatTransferRate) * dt);
                    data.BodyTemp = Mathf.MoveTowards(data.BodyTemp, bodyZonePv, Mathf.Max(6f, Mathf.Abs(bodyZonePv - data.BodyTemp) * PreformHeatTransferRate) * dt);
                    data.BaseTemp = Mathf.MoveTowards(data.BaseTemp, baseZonePv, Mathf.Max(6f, Mathf.Abs(baseZonePv - data.BaseTemp) * PreformHeatTransferRate) * dt);
                    data.HeatingProgress = Mathf.Clamp01((data.AverageTemp - AmbientTemperature) / 84f);
                    data.IsHot = data.AverageTemp >= 55f;

                    if (data.IsCrooked && !data.IsJammed && data.AverageTemp > 75f)
                    {
                        spindle.JamTimer += dt;
                        bool inAccessibleFront = spindle.SpindleTransform == null || spindle.SpindleTransform.localPosition.y <= -0.62f;
                        if (spindle.JamTimer >= 2.2f && inAccessibleFront)
                        {
                            TriggerJamOnSpindle(i);
                        }
                    }
                }
                else if (HasActiveJam && i == JammedSpindleIndex && HeatersEnabled)
                {
                    data.NeckTemp = Mathf.Min(165f, data.NeckTemp + 8f * dt);
                    data.BodyTemp = Mathf.Min(165f, data.BodyTemp + 9f * dt);
                    data.BaseTemp = Mathf.Min(165f, data.BaseTemp + 8f * dt);
                    data.IsBurned = true;
                }
                else
                {
                    float coolRate = 3.2f * dt;
                    data.NeckTemp = Mathf.MoveTowards(data.NeckTemp, AmbientTemperature, coolRate);
                    data.BodyTemp = Mathf.MoveTowards(data.BodyTemp, AmbientTemperature, coolRate);
                    data.BaseTemp = Mathf.MoveTowards(data.BaseTemp, AmbientTemperature, coolRate);
                    data.IsHot = data.AverageTemp >= 55f;
                }

                UpdateSpindlePreformVisual(spindle);
            }
        }

        private void UpdateSpindlePreformVisual(SpindleRuntime spindle)
        {
            if (spindle.RuntimePreformMaterial == null || spindle.ThermalData == null)
            {
                return;
            }

            if (spindle.ThermalData.IsBurned || spindle.ThermalData.IsJammed)
            {
                SetMaterialBaseColor(spindle.RuntimePreformMaterial, new Color(0.14f, 0.08f, 0.05f, 0.96f));
                spindle.RuntimePreformMaterial.SetColor(EmissionColorId, new Color(0.55f, 0.12f, 0.02f, 1f));
                return;
            }

            float heatFactor = Mathf.Clamp01((spindle.ThermalData.AverageTemp - 45f) / 85f);
            Color coolBlue = new Color(0.18f, 0.56f, 0.88f, 0.68f);
            Color warmBlue = new Color(0.38f, 0.62f, 0.92f, 0.65f);
            Color overheated = new Color(0.76f, 0.52f, 0.35f, 0.85f);

            Color finalColor = spindle.ThermalData.AverageTemp > 125f
                ? overheated
                : Color.Lerp(coolBlue, warmBlue, heatFactor);

            SetMaterialBaseColor(spindle.RuntimePreformMaterial, finalColor);
            Color thermalGlow = new Color(0.85f, 0.25f, 0.05f, 1f) * (heatFactor * 0.45f);
            spindle.RuntimePreformMaterial.SetColor(EmissionColorId, thermalGlow);
        }

        private void UpdateIrLamps()
        {
            if (lampMaterials == null)
            {
                return;
            }

            float avgTemp = GetAveragePv();
            float glow = HeatersEnabled
                ? Mathf.Clamp01((avgTemp - AmbientTemperature) / 95f) * 2.4f + 0.35f
                : Mathf.Clamp01((avgTemp - AmbientTemperature) / 95f) * 0.8f;

            Color emission = new Color(1.0f, 0.32f, 0.04f, 1f) * glow;
            Color baseCol = Color.Lerp(new Color(0.32f, 0.26f, 0.24f, 1f), new Color(1.0f, 0.52f, 0.16f, 1f), Mathf.Clamp01(glow * 0.5f));

            for (int i = 0; i < lampMaterials.Length; i++)
            {
                if (lampMaterials[i] != null)
                {
                    SetMaterialBaseColor(lampMaterials[i], baseCol);
                    lampMaterials[i].SetColor(EmissionColorId, emission);
                }
            }
        }

        private void UpdatePilotLights()
        {
            if (pilot1Mat != null)
            {
                Color c1 = HeatersEnabled ? new Color(0.1f, 0.95f, 0.25f, 1f) : new Color(0.05f, 0.22f, 0.08f, 1f);
                SetMaterialBaseColor(pilot1Mat, c1);
                pilot1Mat.SetColor(EmissionColorId, HeatersEnabled ? c1 * 2.2f : Color.black);
            }

            if (pilot2Mat != null)
            {
                Color c2 = ConveyorEnabled && !HasActiveJam
                    ? new Color(0.1f, 0.95f, 0.25f, 1f)
                    : (HasActiveJam ? new Color(0.95f, 0.15f, 0.08f, 1f) : new Color(0.05f, 0.22f, 0.08f, 1f));
                SetMaterialBaseColor(pilot2Mat, c2);
                pilot2Mat.SetColor(EmissionColorId, (ConveyorEnabled || HasActiveJam) ? c2 * 2.2f : Color.black);
            }
        }

        private void UpdateAllDisplays()
        {
            for (int i = 0; i < 12; i++)
            {
                PidZoneRuntime zone = PidZones[i];
                if (zone == null || zone.ScreenText == null)
                {
                    continue;
                }

                string pvHex = "#FF4433";
                if (zone.ProcessValue > 125f)
                {
                    pvHex = "#FF2222";
                }
                else if (HeatersEnabled && Mathf.Abs(zone.ProcessValue - zone.SetValue) <= 3.5f)
                {
                    pvHex = "#44FF66";
                }
                else if (HeatersEnabled)
                {
                    pvHex = "#FFAA22";
                }

                zone.ScreenText.text =
                    $"<size=68%><b>ZONA {zone.ZoneLetter}</b></size>\n" +
                    $"<color={pvHex}><b>PV {zone.ProcessValue:0.0}</b></color>\n" +
                    $"<color=#44FF99><b>SV {zone.SetValue:0.0}</b></color>";
            }

            if (GeneralTempScreen != null)
            {
                float avgPv = GetAveragePv();
                float avgSv = GetAverageSv();
                string status;
                string colorHex;

                if (HasActiveJam)
                {
                    status = "ATASCO!";
                    colorHex = "#FF3322";
                }
                else if (!HeatersEnabled)
                {
                    status = "APAGADO";
                    colorHex = "#CCCCCC";
                }
                else if (IsThermallyStabilized())
                {
                    status = ConveyorEnabled ? "ESTABLE / ON" : "ESTABLE";
                    colorHex = "#44FF88";
                }
                else
                {
                    status = "CALENTANDO";
                    colorHex = "#FFCC33";
                }

                GeneralTempScreen.text =
                    $"<size=64%><b>HORNO LEBAO</b></size>\n" +
                    $"<color={colorHex}><b>{avgPv:0.0} C</b></color>\n" +
                    $"<size=60%><b>SV:{avgSv:0.0} | {status}</b></size>";
            }
        }

        public void ToggleHeaters()
        {
            HeatersEnabled = !HeatersEnabled;
            UpdatePilotLights();
            UpdateAllDisplays();
        }

        public void ToggleConveyor()
        {
            if (HasActiveJam && !ConveyorEnabled)
            {
                OnOvenAlert?.Invoke("ATASCO ACTIVO: Retire la preforma atascada del husillo antes de reactivar la cadena.");
                return;
            }

            ConveyorEnabled = !ConveyorEnabled;
            UpdatePilotLights();
            UpdateAllDisplays();
        }

        public void AdjustPidButton(int zoneIndex, int buttonIndex)
        {
            if (zoneIndex < 0 || zoneIndex >= 12 || PidZones[zoneIndex] == null)
            {
                return;
            }

            PidZoneRuntime zone = PidZones[zoneIndex];
            UserAdjustedPid = true;

            if (buttonIndex == 1)
            {
                zone.StepSize = zone.StepSize < 4f ? 5f : 2f;
            }
            else if (buttonIndex == 2)
            {
                zone.SetValue = Mathf.Clamp(zone.SetValue - zone.StepSize, 60f, 150f);
            }
            else if (buttonIndex == 3)
            {
                zone.SetValue = Mathf.Clamp(zone.SetValue + zone.StepSize, 60f, 150f);
            }

            UpdateAllDisplays();
        }

        public void SetZoneSetValue(int zoneIndex, float newSv)
        {
            if (zoneIndex < 0 || zoneIndex >= 12 || PidZones[zoneIndex] == null)
            {
                return;
            }

            PidZones[zoneIndex].SetValue = Mathf.Clamp(Mathf.Round(newSv), 60f, 150f);
            UserAdjustedPid = true;
            UpdateAllDisplays();
        }

        public void SetAllZonesSetValue(float targetSv)
        {
            float clamped = Mathf.Clamp(Mathf.Round(targetSv), 60f, 150f);
            for (int i = 0; i < 12; i++)
            {
                if (PidZones[i] != null)
                {
                    PidZones[i].SetValue = clamped;
                }
            }

            UserAdjustedPid = true;
            UpdateAllDisplays();
        }

        public void ShiftAllZonesSetValue(float delta)
        {
            for (int i = 0; i < 12; i++)
            {
                if (PidZones[i] != null)
                {
                    PidZones[i].SetValue = Mathf.Clamp(Mathf.Round(PidZones[i].SetValue + delta), 60f, 150f);
                }
            }

            UserAdjustedPid = true;
            UpdateAllDisplays();
        }

        public Transform GetBestReadySpindleTransform()
        {
            if (Spindles == null)
            {
                return null;
            }

            Transform best = null;
            float bestScore = float.MinValue;
            for (int i = 0; i < Spindles.Length; i++)
            {
                SpindleRuntime sp = Spindles[i];
                if (sp == null || !sp.HasPreform || sp.ThermalData == null || sp.ThermalData.IsJammed)
                {
                    continue;
                }

                float tempScore = sp.ThermalData.AverageTemp;
                float frontBonus = sp.SpindleTransform != null ? (-sp.SpindleTransform.localPosition.y) * 28f : 0f;
                float totalScore = tempScore + frontBonus;
                if (totalScore > bestScore)
                {
                    bestScore = totalScore;
                    best = sp.PreformObject != null ? sp.PreformObject.transform : sp.SpindleTransform;
                }
            }

            if (best == null && Spindles.Length > 0 && Spindles[0] != null)
            {
                best = Spindles[0].SpindleTransform;
            }

            return best;
        }

        public PreformThermalData TakePreformFromSpindle(int spindleIndex, out bool wasJammed)
        {
            wasJammed = false;
            if (Spindles == null || spindleIndex < 0 || spindleIndex >= Spindles.Length)
            {
                return null;
            }

            SpindleRuntime spindle = Spindles[spindleIndex];
            if (spindle == null || !spindle.HasPreform)
            {
                return null;
            }

            wasJammed = spindle.ThermalData.IsJammed;
            PreformThermalData taken = spindle.ThermalData.Clone();
            taken.InitialTempAtPickup = taken.AverageTemp;
            taken.LoadedBeforeStabilized = !IsThermallyStabilized();
            taken.TransferElapsedSeconds = 0f;

            spindle.HasPreform = false;
            spindle.JamTimer = 0f;
            spindle.EmptyElapsed = 0f;
            if (spindle.PreformObject != null)
            {
                spindle.PreformObject.transform.localRotation = spindle.DefaultPreformLocalRotation;
                spindle.PreformObject.transform.localPosition = spindle.DefaultPreformLocalPosition;
                spindle.PreformObject.SetActive(false);
            }

            if (wasJammed && spindleIndex == JammedSpindleIndex)
            {
                HasActiveJam = false;
                JammedSpindleIndex = -1;
                UpdatePilotLights();
                UpdateAllDisplays();
            }

            return taken;
        }

        public bool LoadColdPreformOntoSpindle(int spindleIndex, bool crooked)
        {
            if (Spindles == null || spindleIndex < 0 || spindleIndex >= Spindles.Length)
            {
                return false;
            }

            SpindleRuntime spindle = Spindles[spindleIndex];
            if (spindle == null || spindle.HasPreform)
            {
                return false;
            }

            spindle.HasPreform = true;
            spindle.JamTimer = 0f;
            spindle.ThermalData.ResetToAmbient(AmbientTemperature);
            spindle.ThermalData.IsCrooked = crooked;
            spindle.ThermalData.LoadedBeforeStabilized = !IsThermallyStabilized();

            if (spindle.PreformObject != null)
            {
                spindle.PreformObject.SetActive(true);
                spindle.PreformObject.transform.localPosition = spindle.DefaultPreformLocalPosition;
                spindle.PreformObject.transform.localRotation = crooked
                    ? spindle.DefaultPreformLocalRotation * Quaternion.Euler(26f, 0f, 18f)
                    : spindle.DefaultPreformLocalRotation;
            }

            if (crooked)
            {
                OnOvenAlert?.Invoke($"Preforma cargada TORCIDA en husillo {spindleIndex + 1}: riesgo inminente de atasco y quemado.");
            }

            UpdateSpindlePreformVisual(spindle);
            return true;
        }

        public void ReplenishEmptySpindles()
        {
            if (Spindles == null)
            {
                return;
            }

            for (int i = 0; i < Spindles.Length; i++)
            {
                if (Spindles[i] != null && !Spindles[i].HasPreform)
                {
                    LoadColdPreformOntoSpindle(i, false);
                }
            }
        }

        public int GetFrontmostSpindleIndex()
        {
            if (Spindles == null || Spindles.Length == 0)
            {
                return 0;
            }

            int bestIndex = 0;
            float lowestY = float.MaxValue;
            for (int i = 0; i < Spindles.Length; i++)
            {
                SpindleRuntime sp = Spindles[i];
                if (sp == null || sp.SpindleTransform == null)
                {
                    continue;
                }

                float localY = sp.SpindleTransform.localPosition.y;
                if (localY < lowestY)
                {
                    lowestY = localY;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        public int TriggerJamOnFrontmostSpindle()
        {
            int frontIdx = GetFrontmostSpindleIndex();
            TriggerJamOnSpindle(frontIdx);
            return frontIdx;
        }

        public void TriggerJamOnSpindle(int spindleIndex)
        {
            if (Spindles == null || Spindles.Length == 0)
            {
                return;
            }

            if (spindleIndex < 0 || spindleIndex >= Spindles.Length)
            {
                spindleIndex = GetFrontmostSpindleIndex();
            }

            SpindleRuntime candidate = Spindles[spindleIndex];
            if (candidate == null || (candidate.SpindleTransform != null && candidate.SpindleTransform.localPosition.y > -0.62f))
            {
                spindleIndex = GetFrontmostSpindleIndex();
            }

            SpindleRuntime spindle = Spindles[spindleIndex];
            if (spindle == null)
            {
                return;
            }

            if (!spindle.HasPreform)
            {
                LoadColdPreformOntoSpindle(spindleIndex, true);
            }

            HasActiveJam = true;
            JammedSpindleIndex = spindleIndex;
            spindle.ThermalData.IsCrooked = true;
            spindle.ThermalData.IsJammed = true;
            spindle.ThermalData.IsBurned = true;
            spindle.ThermalData.NeckTemp = 148f;
            spindle.ThermalData.BodyTemp = 152f;
            spindle.ThermalData.BaseTemp = 145f;
            spindle.ThermalData.IsHot = true;

            if (spindle.PreformObject != null)
            {
                spindle.PreformObject.SetActive(true);
                spindle.PreformObject.transform.localRotation = spindle.DefaultPreformLocalRotation * Quaternion.Euler(32f, 12f, 22f);
                BoxCollider pfCol = spindle.PreformObject.GetComponent<BoxCollider>();
                if (pfCol != null)
                {
                    pfCol.size = new Vector3(
                        Mathf.Max(pfCol.size.x, 0.16f),
                        Mathf.Max(pfCol.size.y, 0.28f),
                        Mathf.Max(pfCol.size.z, 0.16f));
                }
            }

            UpdateSpindlePreformVisual(spindle);
            UpdatePilotLights();
            UpdateAllDisplays();
            OnPreformJammed?.Invoke(spindleIndex);
            OnOvenAlert?.Invoke($"ATASCO Y QUEMADO en Husillo {spindleIndex + 1} (frente del horno): Cadena detenida. Retire la preforma quemada.");
        }

        public void InjectPidMiscalibration(bool overheatMode)
        {
            if (overheatMode)
            {
                for (int i = 0; i < 12; i++)
                {
                    PidZones[i].SetValue = 138f;
                    PidZones[i].ProcessValue = 136f;
                }

                HeatersEnabled = true;
                OnOvenAlert?.Invoke("FALLA SIMULADA: Sobrecalentamiento PID (>135 C) - Riesgo de cristalización y reventón.");
            }
            else
            {
                for (int i = 0; i < 4; i++)
                {
                    PidZones[i].SetValue = 124f;
                    PidZones[i].ProcessValue = 122f;
                }

                for (int i = 4; i < 8; i++)
                {
                    PidZones[i].SetValue = 108f;
                    PidZones[i].ProcessValue = 108f;
                }

                for (int i = 8; i < 12; i++)
                {
                    PidZones[i].SetValue = 88f;
                    PidZones[i].ProcessValue = 89f;
                }

                HeatersEnabled = true;
                OnOvenAlert?.Invoke("FALLA SIMULADA: Descalibración PID (A-D altas vs I-L bajas) - Espesor desparejo.");
            }

            UpdatePilotLights();
            UpdateAllDisplays();
        }

        public void InjectPidUnderheatFault()
        {
            for (int i = 0; i < 12; i++)
            {
                if (PidZones[i] != null)
                {
                    PidZones[i].SetValue = 78f;
                    PidZones[i].ProcessValue = 80f;
                }
            }

            HeatersEnabled = true;
            UpdatePilotLights();
            UpdateAllDisplays();
            OnOvenAlert?.Invoke("FALLA TERMICA: Temperatura baja en PID (<85 C) - Riesgo de blanqueamiento (Pearlescence).");
        }

        public void InjectNeckOverheatFault()
        {
            for (int i = 0; i < 4; i++)
            {
                if (PidZones[i] != null)
                {
                    PidZones[i].SetValue = 126f;
                    PidZones[i].ProcessValue = 125f;
                }
            }

            for (int i = 4; i < 8; i++)
            {
                if (PidZones[i] != null)
                {
                    PidZones[i].SetValue = 108f;
                    PidZones[i].ProcessValue = 108f;
                }
            }

            for (int i = 8; i < 12; i++)
            {
                if (PidZones[i] != null)
                {
                    PidZones[i].SetValue = 106f;
                    PidZones[i].ProcessValue = 106f;
                }
            }

            HeatersEnabled = true;
            UpdatePilotLights();
            UpdateAllDisplays();
            OnOvenAlert?.Invoke("FALLA REAL (PICO/CUELLO): Exceso de calor en zonas PID A-D (>124 C) - Riesgo de deformación en zona del pico.");
        }

        public void InjectBaseScorchFault()
        {
            for (int i = 0; i < 4; i++)
            {
                if (PidZones[i] != null)
                {
                    PidZones[i].SetValue = 106f;
                    PidZones[i].ProcessValue = 106f;
                }
            }

            for (int i = 4; i < 8; i++)
            {
                if (PidZones[i] != null)
                {
                    PidZones[i].SetValue = 108f;
                    PidZones[i].ProcessValue = 108f;
                }
            }

            for (int i = 8; i < 12; i++)
            {
                if (PidZones[i] != null)
                {
                    PidZones[i].SetValue = 129f;
                    PidZones[i].ProcessValue = 128f;
                }
            }

            HeatersEnabled = true;
            UpdatePilotLights();
            UpdateAllDisplays();
            OnOvenAlert?.Invoke("FALLA REAL (BASE QUEMADA): Exceso de calor en zonas PID I-L (>126 C) - Riesgo de base quemada/cristalizada.");
        }

        public void ForceSetConveyor(bool enabled)
        {
            ConveyorEnabled = enabled;
            UpdatePilotLights();
            UpdateAllDisplays();
        }

        public float GetPidSpread()
        {
            float neck = GetRowAveragePv(0, 4);
            float baseRow = GetRowAveragePv(8, 12);
            float neckSv = GetRowAverageSv(0, 4);
            float baseSv = GetRowAverageSv(8, 12);
            return Mathf.Max(Mathf.Abs(neck - baseRow), Mathf.Abs(neckSv - baseSv));
        }

        public float GetRowAverageSv(int startInclusive, int endExclusive)
        {
            float sum = 0f;
            int count = 0;
            for (int i = startInclusive; i < endExclusive && i < 12; i++)
            {
                if (PidZones[i] != null)
                {
                    sum += PidZones[i].SetValue;
                    count++;
                }
            }

            return count > 0 ? sum / count : 108f;
        }

        public bool HasNeckOverheatFault()
        {
            if (!HeatersEnabled)
            {
                return false;
            }

            float neckSv = GetRowAverageSv(0, 4);
            float neckPv = GetRowAveragePv(0, 4);
            float bodySv = GetRowAverageSv(4, 8);
            float baseSv = GetRowAverageSv(8, 12);
            return (neckSv > 118f || neckPv > 118f) && bodySv <= 122f && baseSv <= 122f;
        }

        public bool HasBaseScorchFault()
        {
            if (!HeatersEnabled)
            {
                return false;
            }

            float baseSv = GetRowAverageSv(8, 12);
            float basePv = GetRowAveragePv(8, 12);
            float neckSv = GetRowAverageSv(0, 4);
            float bodySv = GetRowAverageSv(4, 8);
            return (baseSv > 118f || basePv > 118f) && neckSv <= 122f && bodySv <= 122f;
        }

        public bool HasOverheatFault()
        {
            for (int i = 0; i < 12; i++)
            {
                if (PidZones[i] != null && (PidZones[i].SetValue > 122f || PidZones[i].ProcessValue > 125f))
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasUnderheatFault()
        {
            if (!HeatersEnabled)
            {
                return false;
            }

            for (int i = 0; i < 12; i++)
            {
                if (PidZones[i] != null && PidZones[i].SetValue < 95f)
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasPidSpreadFault()
        {
            return GetPidSpread() > 14f;
        }

        public bool ArePidSetpointsOptimal()
        {
            return !HasOverheatFault() && !HasUnderheatFault() && !HasPidSpreadFault() && !HasNeckOverheatFault() && !HasBaseScorchFault();
        }

        public Transform GetJammedSpindleTransform()
        {
            if (HasActiveJam && Spindles != null && JammedSpindleIndex >= 0 && JammedSpindleIndex < Spindles.Length)
            {
                SpindleRuntime sp = Spindles[JammedSpindleIndex];
                if (sp != null)
                {
                    return sp.PreformObject != null ? sp.PreformObject.transform : sp.SpindleTransform;
                }
            }

            return null;
        }

        public void PrepareReadyForNormalShift()
        {
            HeatersEnabled = true;
            ConveyorEnabled = true;
            RestoreOptimalThermalConditions();
        }

        public void RestoreOptimalThermalConditions()
        {
            HasActiveJam = false;
            JammedSpindleIndex = -1;

            float[] optimal = { 108f, 108f, 108f, 108f, 110f, 110f, 110f, 110f, 106f, 106f, 106f, 106f };
            for (int i = 0; i < 12; i++)
            {
                if (PidZones[i] != null)
                {
                    PidZones[i].SetValue = optimal[i];
                    if (HeatersEnabled)
                    {
                        PidZones[i].ProcessValue = optimal[i];
                    }
                }
            }

            if (Spindles != null)
            {
                for (int i = 0; i < Spindles.Length; i++)
                {
                    SpindleRuntime sp = Spindles[i];
                    if (sp == null)
                    {
                        continue;
                    }

                    sp.HasPreform = true;
                    sp.JamTimer = 0f;
                    sp.ThermalData.ResetToAmbient(AmbientTemperature);
                    if (HeatersEnabled && ConveyorEnabled)
                    {
                        sp.ThermalData.NeckTemp = 108f;
                        sp.ThermalData.BodyTemp = 110f;
                        sp.ThermalData.BaseTemp = 106f;
                        sp.ThermalData.HeatingProgress = 1f;
                        sp.ThermalData.IsHot = true;
                    }

                    if (sp.PreformObject != null)
                    {
                        sp.PreformObject.SetActive(true);
                        sp.PreformObject.transform.localPosition = sp.DefaultPreformLocalPosition;
                        sp.PreformObject.transform.localRotation = sp.DefaultPreformLocalRotation;
                    }

                    UpdateSpindlePreformVisual(sp);
                }
            }

            UpdatePilotLights();
            UpdateAllDisplays();
        }

        public float GetAveragePv()
        {
            float sum = 0f;
            for (int i = 0; i < 12; i++)
            {
                sum += PidZones[i] != null ? PidZones[i].ProcessValue : AmbientTemperature;
            }

            return sum / 12f;
        }

        public float GetAverageSv()
        {
            float sum = 0f;
            for (int i = 0; i < 12; i++)
            {
                sum += PidZones[i] != null ? PidZones[i].SetValue : 108f;
            }

            return sum / 12f;
        }

        public float GetRowAveragePv(int startInclusive, int endExclusive)
        {
            float sum = 0f;
            int count = 0;
            for (int i = startInclusive; i < endExclusive && i < 12; i++)
            {
                if (PidZones[i] != null)
                {
                    sum += PidZones[i].ProcessValue;
                    count++;
                }
            }

            return count > 0 ? sum / count : AmbientTemperature;
        }

        public bool IsThermallyStabilized()
        {
            if (!HeatersEnabled)
            {
                return false;
            }

            for (int i = 0; i < 12; i++)
            {
                if (PidZones[i] == null)
                {
                    continue;
                }

                if (Mathf.Abs(PidZones[i].ProcessValue - PidZones[i].SetValue) > 4.5f)
                {
                    return false;
                }
            }

            return true;
        }

        public bool HasAnyReadyHotPreform()
        {
            if (Spindles == null)
            {
                return false;
            }

            for (int i = 0; i < Spindles.Length; i++)
            {
                if (Spindles[i] != null && Spindles[i].HasPreform && !Spindles[i].ThermalData.IsJammed && Spindles[i].ThermalData.AverageTemp >= 95f)
                {
                    return true;
                }
            }

            return false;
        }

        public string GetSpindleTooltip(int spindleIndex)
        {
            if (Spindles == null || spindleIndex < 0 || spindleIndex >= Spindles.Length || Spindles[spindleIndex] == null)
            {
                return "Husillo";
            }

            SpindleRuntime sp = Spindles[spindleIndex];
            if (!sp.HasPreform)
            {
                return $"Husillo {spindleIndex + 1} (Vacío)";
            }

            if (sp.ThermalData.IsJammed)
            {
                return $"Husillo {spindleIndex + 1} [ATASCADO / QUEMADO - {sp.ThermalData.AverageTemp:0}°C]";
            }

            string estado = sp.ThermalData.AverageTemp >= 95f && sp.ThermalData.AverageTemp <= 125f
                ? "LISTA"
                : (sp.ThermalData.AverageTemp > 125f ? "SOBRECALENTADA" : "CALENTANDO");

            return $"Preforma #{spindleIndex + 1} | {sp.ThermalData.AverageTemp:0.0}°C (C:{sp.ThermalData.NeckTemp:0} / M:{sp.ThermalData.BodyTemp:0} / B:{sp.ThermalData.BaseTemp:0}) [{estado}]";
        }

        private static void SetMaterialBaseColor(Material mat, Color color)
        {
            if (mat == null)
            {
                return;
            }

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
}
