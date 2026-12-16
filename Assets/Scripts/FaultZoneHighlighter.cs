using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace LeBaoSimulator
{
    public class FaultZoneHighlighter : MonoBehaviour
    {
        private class RedZoneMarker
        {
            public string Key;
            public GameObject Root;
            public GameObject BoxVisual;
            public Renderer BoxRenderer;
            public Light RedLight;
            public GameObject BadgeCanvas;
            public TMP_Text BadgeText;
            public Transform TrackedTarget;
            public Renderer[] TargetRenderers;
            public bool ActiveThisFrame;
        }

        private OvenThermalSystem ovenSystem;
        private BlowMoldingController blowMolder;
        private FirstPersonOperatorController operatorController;
        private Transform ppeStationTarget;
        private Transform pneumaticTarget;
        private Transform ovenPidPanelTarget;
        private TMP_FontAsset uiFont;

        private readonly Dictionary<string, RedZoneMarker> markers = new Dictionary<string, RedZoneMarker>();
        private readonly List<string> activeFaultDescriptions = new List<string>();
        private Material sharedRedBoxMat;
        private MaterialPropertyBlock targetMpb;

        private bool manualModeIncidentActive;
        private bool conveyorOffIncidentActive;
        private bool heatersOffIncidentActive;
        private bool glovesIncidentActive;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");

        public bool HasAnyActiveFault => activeFaultDescriptions.Count > 0;
        public int ActiveFaultCount => activeFaultDescriptions.Count;

        public void Configure(
            OvenThermalSystem oven,
            BlowMoldingController blow,
            FirstPersonOperatorController player,
            Transform ppeTarget,
            Transform pneumaticValveTarget,
            Transform pidTarget,
            TMP_FontAsset font)
        {
            ovenSystem = oven;
            blowMolder = blow;
            operatorController = player;
            ppeStationTarget = ppeTarget;
            pneumaticTarget = pneumaticValveTarget;
            ovenPidPanelTarget = pidTarget;
            uiFont = font;
            EnsureSharedResources();
        }

        public void FlagManualModeIncident(bool active)
        {
            manualModeIncidentActive = active;
        }

        public void FlagConveyorOffIncident(bool active)
        {
            conveyorOffIncidentActive = active;
        }

        public void FlagHeatersOffIncident(bool active)
        {
            heatersOffIncidentActive = active;
        }

        public void FlagGlovesIncident(bool active)
        {
            glovesIncidentActive = active;
        }

        public void ClearIncidentFlags()
        {
            manualModeIncidentActive = false;
            conveyorOffIncidentActive = false;
            heatersOffIncidentActive = false;
            glovesIncidentActive = false;
        }

        public string GetActiveFaultSummary()
        {
            if (activeFaultDescriptions.Count == 0)
            {
                return string.Empty;
            }

            return string.Join("  |  ", activeFaultDescriptions);
        }

        private void Awake()
        {
            EnsureSharedResources();
        }

        private void Update()
        {
            if (ovenSystem == null && blowMolder == null)
            {
                return;
            }

            activeFaultDescriptions.Clear();
            foreach (KeyValuePair<string, RedZoneMarker> kvp in markers)
            {
                kvp.Value.ActiveThisFrame = false;
            }

            EvaluateActiveFaults();
            AnimateAndCleanupMarkers();
        }

        private void EvaluateActiveFaults()
        {
            if (blowMolder != null)
            {
                if (blowMolder.IsEmergencyStopPressed)
                {
                    activeFaultDescriptions.Add("STOP EMERGENCIA ACTIVO");
                    MarkFaultZone("STOP", blowMolder.EmergencyStopButton, "! FALLA: STOP EMERGENCIA", new Vector3(0.24f, 0.24f, 0.24f), 0.28f);
                }
                else if (!blowMolder.ArePneumaticsValid())
                {
                    activeFaultDescriptions.Add($"PRESION BAJA (HP {blowMolder.HighPressureMpa:0.2} MPa)");
                    MarkFaultZone("PNEUMATIC_VALVE", pneumaticTarget, "! FALLA: PRESION BAJA\nCalibrar Valvula", new Vector3(0.36f, 0.40f, 0.32f), 0.38f);
                    if (blowMolder.HighPressureNeedlePivot != null && blowMolder.HighPressureNeedlePivot.parent != null)
                    {
                        MarkFaultZone("PNEUMATIC_GAUGE", blowMolder.HighPressureNeedlePivot.parent, "! ALTA PRESION <2.5 MPa", new Vector3(0.24f, 0.24f, 0.18f), 0.26f);
                    }
                }

                if (manualModeIncidentActive)
                {
                    if (blowMolder.IsAutoMode)
                    {
                        manualModeIncidentActive = false;
                    }
                    else
                    {
                        activeFaultDescriptions.Add("BF541 EN MANUAL (ACTIVAR AUTO)");
                        Transform bfTarget = blowMolder.Bf541AutoKeyTransform != null
                            ? blowMolder.Bf541AutoKeyTransform
                            : (blowMolder.Bf541LcdText != null ? blowMolder.Bf541LcdText.transform : null);
                        MarkFaultZone("BF541_MANUAL", bfTarget, "! ERROR: MODO MANUAL\nActivar AUTO (Ctrl_0)", new Vector3(0.24f, 0.24f, 0.16f), 0.28f);
                    }
                }
            }

            if (ovenSystem != null)
            {
                Transform pidTarget = ovenPidPanelTarget != null
                    ? ovenPidPanelTarget
                    : (ovenSystem.GeneralTempScreen != null ? ovenSystem.GeneralTempScreen.transform : null);

                if (ovenSystem.HasNeckOverheatFault())
                {
                    activeFaultDescriptions.Add($"PICO/CUELLO CALIENTE (A-D: {ovenSystem.GetRowAveragePv(0, 4):0} C)");
                    MarkFaultZone("PID_THERMAL", pidTarget, "! FALLA: PICO CALIENTE\nBajar PID A-D (<110 C)", new Vector3(0.72f, 0.56f, 0.22f), 0.42f);
                }
                else if (ovenSystem.HasBaseScorchFault())
                {
                    activeFaultDescriptions.Add($"BASE QUEMADA (I-L: {ovenSystem.GetRowAveragePv(8, 12):0} C)");
                    MarkFaultZone("PID_THERMAL", pidTarget, "! FALLA: BASE QUEMADA\nBajar PID I-L (<110 C)", new Vector3(0.72f, 0.56f, 0.22f), 0.42f);
                }
                else if (ovenSystem.HasOverheatFault())
                {
                    activeFaultDescriptions.Add($"SOBRECALENTAMIENTO PID ({ovenSystem.GetAveragePv():0} C)");
                    MarkFaultZone("PID_THERMAL", pidTarget, "! FALLA: SOBRECALENTAMIENTO\nBajar PID (<115 C)", new Vector3(0.72f, 0.56f, 0.22f), 0.42f);
                }
                else if (ovenSystem.HasPidSpreadFault())
                {
                    activeFaultDescriptions.Add($"PID DESCALIBRADO (Diff {ovenSystem.GetPidSpread():0} C)");
                    MarkFaultZone("PID_THERMAL", pidTarget, "! FALLA: PID DESCALIBRADO\nEquilibrar 12 Zonas", new Vector3(0.72f, 0.56f, 0.22f), 0.42f);
                }
                else if (ovenSystem.HasUnderheatFault())
                {
                    activeFaultDescriptions.Add($"TEMP. BAJA PID ({ovenSystem.GetAverageSv():0} C)");
                    MarkFaultZone("PID_THERMAL", pidTarget, "! FALLA: TEMP. BAJA\nSubir PID (~108 C)", new Vector3(0.72f, 0.56f, 0.22f), 0.42f);
                }

                if (ovenSystem.HasActiveJam)
                {
                    int num = ovenSystem.JammedSpindleIndex + 1;
                    activeFaultDescriptions.Add($"ATASCO EN HORNO (HUSILLO #{num})");
                    Transform jamTf = ovenSystem.GetJammedSpindleTransform();
                    MarkFaultZone("OVEN_JAM", jamTf, $"! FALLA: ATASCO HUSILLO #{num}\nRetirar y Descartar", new Vector3(0.26f, 0.36f, 0.26f), 0.36f);
                }

                if (conveyorOffIncidentActive)
                {
                    if (ovenSystem.ConveyorEnabled)
                    {
                        conveyorOffIncidentActive = false;
                    }
                    else
                    {
                        activeFaultDescriptions.Add("CADENA APAGADA (PERILLA 2)");
                        MarkFaultZone("OVEN_CONVEYOR", ovenSystem.Knob2Pivot, "! ERROR: CADENA APAGADA\nActivar Perilla 2", new Vector3(0.22f, 0.22f, 0.20f), 0.26f);
                    }
                }

                if (heatersOffIncidentActive)
                {
                    if (ovenSystem.HeatersEnabled)
                    {
                        heatersOffIncidentActive = false;
                    }
                    else
                    {
                        activeFaultDescriptions.Add("CALEFACTORES APAGADOS (PERILLA 1)");
                        MarkFaultZone("OVEN_HEATERS", ovenSystem.Knob1Pivot, "! ERROR: HORNO APAGADO\nActivar Perilla 1", new Vector3(0.22f, 0.22f, 0.20f), 0.26f);
                    }
                }
            }

            if (operatorController != null)
            {
                bool carryingHot = operatorController.CurrentHeldKind == HeldItemKind.HotPreform && operatorController.HeldPreformData != null;

                if (glovesIncidentActive)
                {
                    if (operatorController.ThermalGlovesEquipped)
                    {
                        glovesIncidentActive = false;
                    }
                    else
                    {
                        activeFaultDescriptions.Add("GUANTES EPP REQUERIDOS [G]");
                        MarkFaultZone("EPP_GLOVES", ppeStationTarget, "! ALERTA EPP\nEquipar Guantes [G]", new Vector3(0.68f, 0.96f, 0.60f), 0.72f);
                    }
                }
                else if (carryingHot && !operatorController.ThermalGlovesEquipped)
                {
                    activeFaultDescriptions.Add("SIN GUANTES CON PREFORMA CALIENTE");
                    MarkFaultZone("EPP_GLOVES", ppeStationTarget, "! PELIGRO QUEMADURA\nPresione [G]", new Vector3(0.68f, 0.96f, 0.60f), 0.72f);
                }

                if (carryingHot && operatorController.HeldPreformData.TransferElapsedSeconds > 5.5f && blowMolder != null)
                {
                    activeFaultDescriptions.Add("DEMORA EN TRASPASO (>6s)");
                    MarkFaultZone("TRANSFER_DELAY", blowMolder.FixedMoldHalf, "! DEMORA TRASPASO\nCargar Molde YA", new Vector3(0.52f, 0.56f, 0.56f), 0.46f);
                }
            }
        }

        private void MarkFaultZone(string key, Transform target, string label, Vector3 fallbackSize, float labelHeightOffset)
        {
            if (target == null)
            {
                return;
            }

            if (!markers.TryGetValue(key, out RedZoneMarker marker))
            {
                marker = CreateMarker(key, target, fallbackSize, labelHeightOffset);
                markers[key] = marker;
            }

            if (marker.TrackedTarget != target)
            {
                ClearTargetRendererTint(marker);
                marker.TrackedTarget = target;
                marker.TargetRenderers = target.GetComponentsInChildren<Renderer>(true);
            }

            marker.ActiveThisFrame = true;
            if (marker.BadgeText != null)
            {
                marker.BadgeText.text = label;
            }

            Vector3 center = ComputeTargetCenter(target, out Vector3 size, fallbackSize);
            marker.Root.transform.position = center;
            if (marker.BoxVisual != null)
            {
                marker.BoxVisual.transform.localScale = size;
            }

            if (marker.BadgeCanvas != null)
            {
                marker.BadgeCanvas.transform.localPosition = new Vector3(0f, Mathf.Max(size.y * 0.5f + 0.16f, labelHeightOffset), 0f);
            }
        }

        private RedZoneMarker CreateMarker(string key, Transform target, Vector3 fallbackSize, float labelHeightOffset)
        {
            GameObject root = new GameObject($"FaultHighlight_{key}");
            root.transform.SetParent(transform, false);

            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "RedPulseZone";
            box.transform.SetParent(root.transform, false);
            Collider boxCol = box.GetComponent<Collider>();
            if (boxCol != null)
            {
                Destroy(boxCol);
            }

            Renderer boxRenderer = box.GetComponent<Renderer>();
            boxRenderer.sharedMaterial = sharedRedBoxMat;
            boxRenderer.shadowCastingMode = ShadowCastingMode.Off;
            boxRenderer.receiveShadows = false;

            GameObject lightObj = new GameObject("RedAlertLight");
            lightObj.transform.SetParent(root.transform, false);
            Light lightComp = lightObj.AddComponent<Light>();
            lightComp.type = LightType.Point;
            lightComp.color = new Color(1f, 0.12f, 0.08f, 1f);
            lightComp.range = 1.65f;
            lightComp.intensity = 2.6f;

            GameObject badgeCanvasObj = CreateFloatingRedBadge(root.transform, labelHeightOffset, out TMP_Text badgeTxt);

            RedZoneMarker marker = new RedZoneMarker
            {
                Key = key,
                Root = root,
                BoxVisual = box,
                BoxRenderer = boxRenderer,
                RedLight = lightComp,
                BadgeCanvas = badgeCanvasObj,
                BadgeText = badgeTxt,
                TrackedTarget = target,
                TargetRenderers = target != null ? target.GetComponentsInChildren<Renderer>(true) : null,
                ActiveThisFrame = true
            };

            return marker;
        }

        private GameObject CreateFloatingRedBadge(Transform parent, float heightOffset, out TMP_Text textOut)
        {
            GameObject canvasObj = new GameObject("RedFaultBadge");
            canvasObj.transform.SetParent(parent, false);
            canvasObj.transform.localPosition = new Vector3(0f, heightOffset, 0f);
            canvasObj.transform.localScale = Vector3.one * 0.00145f;

            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = 25;

            RectTransform rt = canvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(360f, 118f);

            GameObject bgObj = new GameObject("Bg");
            bgObj.transform.SetParent(canvasObj.transform, false);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.76f, 0.06f, 0.06f, 0.92f);
            Outline outline = bgObj.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.78f, 0.25f, 0.98f);
            outline.effectDistance = new Vector2(3f, -3f);

            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(bgObj.transform, false);
            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (uiFont != null)
            {
                tmp.font = uiFont;
            }
            else if (TMP_Settings.defaultFontAsset != null)
            {
                tmp.font = TMP_Settings.defaultFontAsset;
            }

            tmp.fontSize = 26f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 18f;
            tmp.fontSizeMax = 30f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.Normal;

            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0.04f, 0.05f);
            txtRt.anchorMax = new Vector2(0.96f, 0.95f);
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            textOut = tmp;
            return canvasObj;
        }

        private void AnimateAndCleanupMarkers()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6.5f);
            Camera cam = operatorController != null && operatorController.PlayerCamera != null
                ? operatorController.PlayerCamera
                : Camera.main;

            if (sharedRedBoxMat != null)
            {
                Color boxCol = new Color(1.0f, 0.08f, 0.06f, Mathf.Lerp(0.16f, 0.36f, pulse));
                if (sharedRedBoxMat.HasProperty(BaseColorId))
                {
                    sharedRedBoxMat.SetColor(BaseColorId, boxCol);
                }

                if (sharedRedBoxMat.HasProperty(ColorId))
                {
                    sharedRedBoxMat.SetColor(ColorId, boxCol);
                }

                sharedRedBoxMat.SetColor(EmissionColorId, new Color(1.0f, 0.08f, 0.04f, 1f) * Mathf.Lerp(1.2f, 2.8f, pulse));
            }

            foreach (KeyValuePair<string, RedZoneMarker> kvp in markers)
            {
                RedZoneMarker marker = kvp.Value;
                if (marker.Root == null)
                {
                    continue;
                }

                if (marker.Root.activeSelf != marker.ActiveThisFrame)
                {
                    marker.Root.SetActive(marker.ActiveThisFrame);
                    if (!marker.ActiveThisFrame)
                    {
                        ClearTargetRendererTint(marker);
                    }
                }

                if (!marker.ActiveThisFrame)
                {
                    continue;
                }

                if (marker.RedLight != null)
                {
                    marker.RedLight.intensity = Mathf.Lerp(1.2f, 3.6f, pulse);
                }

                if (marker.BadgeCanvas != null && cam != null)
                {
                    Vector3 toCam = marker.BadgeCanvas.transform.position - cam.transform.position;
                    if (toCam.sqrMagnitude > 0.001f)
                    {
                        marker.BadgeCanvas.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
                    }
                }

                ApplyTargetRendererRedPulse(marker, pulse);
            }
        }

        private void ApplyTargetRendererRedPulse(RedZoneMarker marker, float pulse)
        {
            if (marker.TargetRenderers == null || targetMpb == null)
            {
                return;
            }

            Color redGlow = new Color(1.0f, 0.06f, 0.04f, 1f) * Mathf.Lerp(0.45f, 1.35f, pulse);
            for (int i = 0; i < marker.TargetRenderers.Length; i++)
            {
                Renderer r = marker.TargetRenderers[i];
                if (r == null || r.name.Contains("LamparaIR") || r.name.Contains("Piloto"))
                {
                    continue;
                }

                if (r.GetComponentInParent<Canvas>() != null)
                {
                    continue;
                }

                r.GetPropertyBlock(targetMpb);
                targetMpb.SetColor(EmissionColorId, redGlow);
                r.SetPropertyBlock(targetMpb);
            }
        }

        private void ClearTargetRendererTint(RedZoneMarker marker)
        {
            if (marker == null || marker.TargetRenderers == null || targetMpb == null)
            {
                return;
            }

            for (int i = 0; i < marker.TargetRenderers.Length; i++)
            {
                Renderer r = marker.TargetRenderers[i];
                if (r == null || r.name.Contains("LamparaIR") || r.name.Contains("Piloto"))
                {
                    continue;
                }

                if (r.GetComponentInParent<Canvas>() != null)
                {
                    continue;
                }

                targetMpb.Clear();
                r.SetPropertyBlock(targetMpb);
            }
        }

        private static Vector3 ComputeTargetCenter(Transform target, out Vector3 paddedSize, Vector3 fallbackSize)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            bool hasBounds = false;
            Bounds bounds = default;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled || r.GetComponentInParent<Canvas>() != null)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    bounds = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }

            if (hasBounds)
            {
                paddedSize = new Vector3(
                    Mathf.Max(bounds.size.x + 0.08f, fallbackSize.x),
                    Mathf.Max(bounds.size.y + 0.08f, fallbackSize.y),
                    Mathf.Max(bounds.size.z + 0.08f, fallbackSize.z));
                return bounds.center;
            }

            paddedSize = fallbackSize;
            return target.position;
        }

        private void EnsureSharedResources()
        {
            if (targetMpb == null)
            {
                targetMpb = new MaterialPropertyBlock();
            }

            if (sharedRedBoxMat != null)
            {
                return;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            sharedRedBoxMat = new Material(shader);
            sharedRedBoxMat.name = "Mat_FaultZoneRedHighlight";
            sharedRedBoxMat.EnableKeyword("_EMISSION");
            sharedRedBoxMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

            Color col = new Color(1.0f, 0.08f, 0.06f, 0.26f);
            if (sharedRedBoxMat.HasProperty(BaseColorId))
            {
                sharedRedBoxMat.SetColor(BaseColorId, col);
            }

            if (sharedRedBoxMat.HasProperty(ColorId))
            {
                sharedRedBoxMat.SetColor(ColorId, col);
            }

            if (sharedRedBoxMat.HasProperty(SurfaceId))
            {
                sharedRedBoxMat.SetFloat(SurfaceId, 1f);
            }

            if (sharedRedBoxMat.HasProperty(SrcBlendId))
            {
                sharedRedBoxMat.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
            }

            if (sharedRedBoxMat.HasProperty(DstBlendId))
            {
                sharedRedBoxMat.SetFloat(DstBlendId, (float)BlendMode.OneMinusSrcAlpha);
            }

            if (sharedRedBoxMat.HasProperty(ZWriteId))
            {
                sharedRedBoxMat.SetFloat(ZWriteId, 0f);
            }

            sharedRedBoxMat.renderQueue = (int)RenderQueue.Transparent + 10;
        }
    }
}
