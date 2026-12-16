using System.Collections.Generic;
using LeBaoSimulator;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LeBaoSimulator.Editor
{
    public static class SimulatorSceneBuilder
    {
        private const string GeneratedRootName = "LeBao_Simulator_Generated";
        private const string FallbackFontAssetPath = "Assets/Materials/LeBao_TMP_Font.asset";
        private const string LiberationFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("Tools/Armar Simulador LeBao")]
        public static void BuildSimulatorScene()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            Transform cellRoot = FindCellRoot(activeScene);
            if (cellRoot == null)
            {
                EditorUtility.DisplayDialog(
                    "Simulador LeBao",
                    "No se encontró Celda_Soplado_LeBao_Root ni Celda_Soplado_LeBao en la escena actual.",
                    "Entendido");
                return;
            }

            CleanupPreviousGeneratedObjects(activeScene, cellRoot);
            EnsureFbxMeshReadable("Assets/Models/Celda_Soplado_LeBao.fbx");
            TMP_FontAsset tmpFont = EnsureTmpFontAsset();

            GameObject generatedRoot = new GameObject(GeneratedRootName);
            GameObject systemsObj = new GameObject("Simulator_Systems");
            systemsObj.transform.SetParent(generatedRoot.transform, false);

            IndustrialAudioManager audioManager = systemsObj.AddComponent<IndustrialAudioManager>();
            QualityEvaluator qualityEvaluator = systemsObj.AddComponent<QualityEvaluator>();
            TutorialAndScoreManager tutorialManager = systemsObj.AddComponent<TutorialAndScoreManager>();
            OvenThermalSystem ovenSystem = systemsObj.AddComponent<OvenThermalSystem>();
            BlowMoldingController blowMolder = systemsObj.AddComponent<BlowMoldingController>();
            TutorialArrowIndicator tutorialArrow = systemsObj.AddComponent<TutorialArrowIndicator>();
            FaultZoneHighlighter faultHighlighter = systemsObj.AddComponent<FaultZoneHighlighter>();
            ShiftClockAndEventsManager shiftClockManager = systemsObj.AddComponent<ShiftClockAndEventsManager>();
            SimulatorGameManager gameManager = systemsObj.AddComponent<SimulatorGameManager>();

            Transform ovenRoot = FindRecursive(cellRoot, "Horno_LeBao_Root") ?? cellRoot;
            Transform blowRoot = FindRecursive(cellRoot, "Sopladora_LBS511_Root") ?? cellRoot;
            audioManager.OvenAudioOrigin = ovenRoot;
            audioManager.BlowMolderAudioOrigin = blowRoot;

            int boundCount = 0;
            boundCount += WireOvenSystem(cellRoot, ovenSystem, tmpFont, out Transform pidPanelCenterTarget);
            boundCount += WireBlowMoldingSystem(cellRoot, blowMolder, tmpFont);

            BuildIndustrialEnvironment(
                generatedRoot.transform,
                tmpFont,
                out Transform ppeStationTarget,
                out Transform pneumaticRegulatorTarget,
                out Transform approvedDrop,
                out Transform scrapDrop,
                out Transform cooledPreformDrop);

            FirstPersonOperatorController fpsController = BuildFirstPersonPlayer(generatedRoot.transform, cellRoot, blowMolder);
            EnsureInputSystemEventSystem(generatedRoot.transform);
            SimulatorHudController hudController = BuildHudCanvas(
                generatedRoot.transform,
                tmpFont,
                out TemperatureConfigPanel tempPanel,
                out RectTransform offscreenRoot,
                out RectTransform offscreenArrowGraphic,
                out TMP_Text offscreenLabel);

            tutorialArrow.PlayerCamera = fpsController.PlayerCamera;
            tutorialArrow.OffscreenIndicatorRoot = offscreenRoot;
            tutorialArrow.OffscreenArrowGraphic = offscreenArrowGraphic;
            tutorialArrow.OffscreenLabelText = offscreenLabel;

            gameManager.OvenSystem = ovenSystem;
            gameManager.BlowMolder = blowMolder;
            gameManager.QualityEvaluator = qualityEvaluator;
            gameManager.OperatorController = fpsController;
            gameManager.TutorialManager = tutorialManager;
            gameManager.HudController = hudController;
            gameManager.AudioManager = audioManager;
            gameManager.TemperaturePanel = tempPanel;
            gameManager.TutorialArrow = tutorialArrow;
            gameManager.FaultHighlighter = faultHighlighter;
            gameManager.ShiftClockManager = shiftClockManager;
            gameManager.PpeStationTarget = ppeStationTarget;
            gameManager.PneumaticTarget = pneumaticRegulatorTarget;
            gameManager.OvenPidPanelTarget = pidPanelCenterTarget;
            gameManager.ApprovedBinDropPoint = approvedDrop;
            gameManager.ScrapBinDropPoint = scrapDrop;
            gameManager.CooledPreformDropPoint = cooledPreformDrop;

            EditorSceneManager.MarkSceneDirty(activeScene);
            Selection.activeGameObject = generatedRoot;

            Debug.Log($"[Simulador LeBao] Armado completo actualizado (5 mejoras aplicadas). Referencias enlazadas: {boundCount}. Presione Play.");
        }

        private static Transform FindCellRoot(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform exact = FindRecursive(roots[i].transform, "Celda_Soplado_LeBao_Root");
                if (exact != null)
                {
                    return exact;
                }
            }

            for (int i = 0; i < roots.Length; i++)
            {
                Transform alt = FindRecursive(roots[i].transform, "Celda_Soplado_LeBao");
                if (alt != null)
                {
                    return alt;
                }
            }

            for (int i = 0; i < roots.Length; i++)
            {
                if (FindRecursive(roots[i].transform, "Horno_LeBao_Root") != null)
                {
                    return roots[i].transform;
                }
            }

            return null;
        }

        private static void CleanupPreviousGeneratedObjects(Scene scene, Transform cellRoot)
        {
            Camera mainCam = Camera.main;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == GeneratedRootName)
                {
                    if (mainCam != null && mainCam.transform.IsChildOf(roots[i].transform))
                    {
                        mainCam.transform.SetParent(null, true);
                    }

                    Object.DestroyImmediate(roots[i]);
                }
            }

            SimulatorInteractable[] existingInteractables = cellRoot.GetComponentsInChildren<SimulatorInteractable>(true);
            for (int i = 0; i < existingInteractables.Length; i++)
            {
                Object.DestroyImmediate(existingInteractables[i]);
            }

            Canvas[] existingWorldCanvases = cellRoot.GetComponentsInChildren<Canvas>(true);
            for (int i = 0; i < existingWorldCanvases.Length; i++)
            {
                if (existingWorldCanvases[i].gameObject.name.StartsWith("WorldCanvas_"))
                {
                    Object.DestroyImmediate(existingWorldCanvases[i].gameObject);
                }
            }
        }

        private static int WireOvenSystem(Transform cellRoot, OvenThermalSystem oven, TMP_FontAsset font, out Transform pidCenterTarget)
        {
            int count = 0;
            pidCenterTarget = null;
            Transform ovenRoot = FindRecursive(cellRoot, "Horno_LeBao_Root") ?? cellRoot;
            oven.PidZones = new PidZoneRuntime[12];

            float[] defaultSv =
            {
                108f, 108f, 108f, 108f,
                110f, 110f, 110f, 110f,
                106f, 106f, 106f, 106f
            };

            for (int i = 0; i < 12; i++)
            {
                string letter = ((char)('A' + i)).ToString();
                PidZoneRuntime zone = new PidZoneRuntime
                {
                    ZoneLetter = letter,
                    SetValue = defaultSv[i],
                    ProcessValue = 24f,
                    StepSize = 2f
                };

                Transform zoneObj = FindRecursive(ovenRoot, $"PID_Zona_{letter}");
                Transform searchRoot = zoneObj != null ? zoneObj : ovenRoot;

                if (zoneObj != null)
                {
                    EnsureClickableCollider(zoneObj.gameObject, new Vector3(0.11f, 0.04f, 0.10f));
                    SimulatorInteractable zoneInter = zoneObj.gameObject.AddComponent<SimulatorInteractable>();
                    zoneInter.Type = InteractableType.PidPanel;
                    zoneInter.ZoneIndex = i;
                    zoneInter.DisplayName = $"Controlador PID Zona {letter}";
                    zoneInter.ActionHint = "[E] Abrir panel 2D de temperaturas (12 zonas)";
                    if (letter == "F")
                    {
                        pidCenterTarget = zoneObj;
                    }

                    count++;
                }

                Transform marcoTf = FindRecursive(searchRoot, $"PID_Marco_{letter}");
                if (marcoTf != null)
                {
                    EnsureClickableCollider(marcoTf.gameObject, new Vector3(0.11f, 0.04f, 0.10f));
                    SimulatorInteractable marcoInter = marcoTf.gameObject.AddComponent<SimulatorInteractable>();
                    marcoInter.Type = InteractableType.PidPanel;
                    marcoInter.ZoneIndex = i;
                    marcoInter.DisplayName = $"Controlador PID Zona {letter}";
                    marcoInter.ActionHint = "[E] Abrir panel 2D de temperaturas (12 zonas)";
                    count++;
                }

                Transform screenTf = FindRecursive(searchRoot, $"PID_Screen_{letter}");
                if (screenTf != null)
                {
                    zone.ScreenText = AttachWorldScreenCanvas(
                        screenTf,
                        $"WorldCanvas_PID_{letter}",
                        font,
                        44f,
                        28f,
                        220f,
                        new Color(0.02f, 0.04f, 0.07f, 0.96f),
                        new Color(0.20f, 0.65f, 0.85f, 0.85f));
                    count++;
                }

                for (int b = 1; b <= 3; b++)
                {
                    Transform btnTf = FindRecursive(searchRoot, $"PID_Btn_{letter}_{b}");
                    if (btnTf != null)
                    {
                        EnsureClickableCollider(btnTf.gameObject, new Vector3(0.032f, 0.032f, 0.032f));
                        SimulatorInteractable inter = btnTf.gameObject.AddComponent<SimulatorInteractable>();
                        inter.Type = InteractableType.PidButton;
                        inter.ZoneIndex = i;
                        inter.SubIndex = b;
                        inter.DisplayName = $"PID Zona {letter}";
                        inter.ActionHint = "[E] Abrir panel 2D de temperaturas";
                        count++;
                    }
                }

                oven.PidZones[i] = zone;
            }

            Transform tempScreen = FindRecursive(ovenRoot, "Horno_Temp_Indicator_Screen");
            if (tempScreen != null)
            {
                oven.GeneralTempScreen = AttachWorldScreenCanvas(
                    tempScreen,
                    "WorldCanvas_Horno_Temp",
                    font,
                    46f,
                    28f,
                    230f,
                    new Color(0.02f, 0.05f, 0.09f, 0.96f),
                    new Color(0.95f, 0.68f, 0.16f, 0.90f));
                count++;
            }

            Transform pilot1 = FindRecursive(ovenRoot, "Horno_Piloto_Verde_1");
            if (pilot1 != null)
            {
                oven.PilotLight1Renderer = pilot1.GetComponentInChildren<Renderer>();
                count++;
            }

            Transform pilot2 = FindRecursive(ovenRoot, "Horno_Piloto_Verde_2");
            if (pilot2 != null)
            {
                oven.PilotLight2Renderer = pilot2.GetComponentInChildren<Renderer>();
                count++;
            }

            Transform knob1 = FindRecursive(ovenRoot, "Pivot_Horno_Perilla_1");
            if (knob1 != null)
            {
                oven.Knob1Pivot = knob1;
                EnsureClickableCollider(knob1.gameObject, new Vector3(0.09f, 0.09f, 0.09f));
                SimulatorInteractable k1 = knob1.gameObject.AddComponent<SimulatorInteractable>();
                k1.Type = InteractableType.OvenKnob;
                k1.SubIndex = 1;
                k1.DisplayName = "Perilla 1: Calefactores IR";
                k1.ActionHint = "[E] Encender / Apagar calefactores infrarrojos";
                count++;
            }

            Transform knob2 = FindRecursive(ovenRoot, "Pivot_Horno_Perilla_2");
            if (knob2 != null)
            {
                oven.Knob2Pivot = knob2;
                EnsureClickableCollider(knob2.gameObject, new Vector3(0.09f, 0.09f, 0.09f));
                SimulatorInteractable k2 = knob2.gameObject.AddComponent<SimulatorInteractable>();
                k2.Type = InteractableType.OvenKnob;
                k2.SubIndex = 2;
                k2.DisplayName = "Perilla 2: Cadena Transportadora";
                k2.ActionHint = "[E] Encender / Detener rotación de husillos";
                count++;
            }

            List<Renderer> lamps = new List<Renderer>();
            for (int i = 1; i <= 7; i++)
            {
                Transform lampI = FindRecursive(ovenRoot, $"Horno_LamparaIR_I_{i}");
                if (lampI != null)
                {
                    Renderer r = lampI.GetComponentInChildren<Renderer>();
                    if (r != null)
                    {
                        lamps.Add(r);
                        count++;
                    }
                }

                Transform lampD = FindRecursive(ovenRoot, $"Horno_LamparaIR_D_{i}");
                if (lampD != null)
                {
                    Renderer r = lampD.GetComponentInChildren<Renderer>();
                    if (r != null)
                    {
                        lamps.Add(r);
                        count++;
                    }
                }
            }

            oven.IrLampRenderers = lamps.ToArray();

            oven.Spindles = new SpindleRuntime[7];
            for (int i = 0; i < 7; i++)
            {
                int num = i + 1;
                Transform spindleTf = FindRecursive(ovenRoot, $"Horno_Husillo_{num}");
                Transform preformTf = spindleTf != null
                    ? FindRecursive(spindleTf, $"Horno_Preforma_{num}")
                    : FindRecursive(ovenRoot, $"Horno_Preforma_{num}");

                SpindleRuntime runtime = new SpindleRuntime
                {
                    SpindleTransform = spindleTf,
                    PreformObject = preformTf != null ? preformTf.gameObject : null,
                    HasPreform = preformTf != null,
                    ThermalData = new PreformThermalData()
                };

                if (spindleTf != null)
                {
                    EnsureClickableCollider(spindleTf.gameObject, new Vector3(0.09f, 0.09f, 0.24f));
                    SimulatorInteractable spInter = spindleTf.gameObject.AddComponent<SimulatorInteractable>();
                    spInter.Type = InteractableType.PreformSpindle;
                    spInter.ZoneIndex = i;
                    spInter.DisplayName = $"Husillo / Preforma #{num}";
                    spInter.ActionHint = "[Clic Izq/Der] Tomar o cargar preforma | [R] Cargar torcida";
                    count++;
                }

                if (preformTf != null)
                {
                    EnsureClickableCollider(preformTf.gameObject, new Vector3(0.08f, 0.22f, 0.08f));
                    SimulatorInteractable pfInter = preformTf.gameObject.AddComponent<SimulatorInteractable>();
                    pfInter.Type = InteractableType.PreformSpindle;
                    pfInter.ZoneIndex = i;
                    pfInter.DisplayName = $"Preforma #{num}";
                    pfInter.ActionHint = "[Clic Izq/Der] Tomar preforma caliente del horno";
                    count++;
                }

                oven.Spindles[i] = runtime;
            }

            if (pidCenterTarget == null)
            {
                pidCenterTarget = ovenRoot;
            }

            return count;
        }

        private static int WireBlowMoldingSystem(Transform cellRoot, BlowMoldingController blowMolder, TMP_FontAsset font)
        {
            int count = 0;
            Transform blowRoot = FindRecursive(cellRoot, "Sopladora_LBS511_Root") ?? cellRoot;

            Transform fixedMold = FindRecursive(blowRoot, "LBS511_Molde_Mitad_Fija");
            if (fixedMold != null)
            {
                blowMolder.FixedMoldHalf = fixedMold;
                BoxCollider moldCol = EnsureClickableCollider(fixedMold.gameObject, new Vector3(0.40f, 0.40f, 0.58f));
                moldCol.isTrigger = true;
                SimulatorInteractable moldInter = fixedMold.gameObject.AddComponent<SimulatorInteractable>();
                moldInter.Type = InteractableType.MoldStation;
                moldInter.DisplayName = "Molde Bipartido L-BS511";
                moldInter.ActionHint = "[Clic Izq/Der] Colocar preforma caliente / Retirar bidón terminado";
                count++;
            }

            Transform movingMold = FindRecursive(blowRoot, "LBS511_Molde_Mitad_Movil");
            if (movingMold != null)
            {
                blowMolder.MovingMoldHalf = movingMold;
                count++;
            }

            Transform nozzleHead = FindRecursive(blowRoot, "LBS511_Boquilla_y_Estirado");
            if (nozzleHead != null)
            {
                blowMolder.StretchNozzleHead = nozzleHead;
                count++;
            }

            Transform highNeedle = FindRecursive(blowRoot, "Pivot_Aguja_Manometro_Alta_Presion");
            if (highNeedle != null)
            {
                blowMolder.HighPressureNeedlePivot = highNeedle;
                count++;
            }

            Transform lowNeedle = FindRecursive(blowRoot, "Pivot_Aguja_Manometro_Baja_Presion");
            if (lowNeedle != null)
            {
                blowMolder.LowPressureNeedlePivot = lowNeedle;
                count++;
            }

            Transform highGauge = FindRecursive(blowRoot, "Manometro_Alta_Presion");
            if (highGauge != null)
            {
                EnsureClickableCollider(highGauge.gameObject, new Vector3(0.15f, 0.15f, 0.15f));
                SimulatorInteractable gHigh = highGauge.gameObject.AddComponent<SimulatorInteractable>();
                gHigh.Type = InteractableType.PressureGauge;
                gHigh.SubIndex = 1;
                gHigh.DisplayName = "Manómetro Alta Presión (0-4 MPa)";
                gHigh.ActionHint = "[E] Verificar lectura de alta presión (2.5-3.5 MPa)";
                count++;
            }

            Transform lowGauge = FindRecursive(blowRoot, "Manometro_Baja_Presion");
            if (lowGauge != null)
            {
                EnsureClickableCollider(lowGauge.gameObject, new Vector3(0.15f, 0.15f, 0.15f));
                SimulatorInteractable gLow = lowGauge.gameObject.AddComponent<SimulatorInteractable>();
                gLow.Type = InteractableType.PressureGauge;
                gLow.SubIndex = 0;
                gLow.DisplayName = "Manómetro Baja Presión (0-2.5 MPa)";
                gLow.ActionHint = "[E] Verificar lectura de baja presión (0.8-1.0 MPa)";
                count++;
            }

            Transform lcdScreen = FindRecursive(blowRoot, "BF541_LCD_Screen");
            if (lcdScreen != null)
            {
                blowMolder.Bf541LcdText = AttachWorldScreenCanvas(
                    lcdScreen,
                    "WorldCanvas_BF541_LCD",
                    font,
                    40f,
                    22f,
                    260f,
                    new Color(0.02f, 0.08f, 0.14f, 0.96f),
                    new Color(0.24f, 0.80f, 0.98f, 0.90f));
                count++;
            }

            string[] ctrlLabels = { "BF541 Ctrl_0 (AUTO / MANUAL)", "BF541 Ctrl_1 (CLEAR)", "BF541 Ctrl_2 (RESET)" };
            string[] ctrlHints =
            {
                "[E] Alternar modo AUTO / MANUAL",
                "[E] Limpiar alarmas activas",
                "[E] Reiniciar ciclo y regresar a origen"
            };

            for (int c = 0; c < 3; c++)
            {
                Transform ctrlKey = FindRecursive(blowRoot, $"BF541_Tecla_Ctrl_{c}");
                if (ctrlKey != null)
                {
                    if (c == 0)
                    {
                        blowMolder.Bf541AutoKeyTransform = ctrlKey;
                    }

                    EnsureClickableCollider(ctrlKey.gameObject, new Vector3(0.045f, 0.045f, 0.045f));
                    SimulatorInteractable inter = ctrlKey.gameObject.AddComponent<SimulatorInteractable>();
                    inter.Type = InteractableType.Bf541Key;
                    inter.Identifier = "CTRL";
                    inter.SubIndex = c;
                    inter.DisplayName = ctrlLabels[c];
                    inter.ActionHint = ctrlHints[c];
                    count++;
                }
            }

            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    Transform setKey = FindRecursive(blowRoot, $"BF541_Tecla_Set_{r}_{c}");
                    if (setKey != null)
                    {
                        EnsureClickableCollider(setKey.gameObject, new Vector3(0.038f, 0.038f, 0.038f));
                        SimulatorInteractable inter = setKey.gameObject.AddComponent<SimulatorInteractable>();
                        inter.Type = InteractableType.Bf541Key;
                        inter.Identifier = "SET";
                        inter.ZoneIndex = r;
                        inter.SubIndex = c;
                        inter.DisplayName = $"BF541 Tecla SET ({r},{c})";
                        inter.ActionHint = r == 0
                            ? "[E] Seleccionar temporizador de soplado"
                            : (r == 1 ? "[E] Incrementar tiempo" : "[E] Disminuir tiempo");
                        count++;
                    }

                    Transform manKey = FindRecursive(blowRoot, $"BF541_Tecla_Man_{r}_{c}");
                    if (manKey != null)
                    {
                        EnsureClickableCollider(manKey.gameObject, new Vector3(0.038f, 0.038f, 0.038f));
                        SimulatorInteractable inter = manKey.gameObject.AddComponent<SimulatorInteractable>();
                        inter.Type = InteractableType.Bf541Key;
                        inter.Identifier = "MAN";
                        inter.ZoneIndex = r;
                        inter.SubIndex = c;
                        inter.DisplayName = $"BF541 Tecla MAN ({r},{c})";
                        inter.ActionHint = "[E] Accionamiento manual (solo modo MANUAL)";
                        count++;
                    }
                }
            }

            Transform leftGreen = FindRecursive(blowRoot, "Boton_Verde_Izq");
            if (leftGreen != null)
            {
                blowMolder.LeftGreenButton = leftGreen;
                EnsureClickableCollider(leftGreen.gameObject, new Vector3(0.12f, 0.12f, 0.12f));
                SimulatorInteractable bLeft = leftGreen.gameObject.AddComponent<SimulatorInteractable>();
                bLeft.Type = InteractableType.BlowStartButton;
                bLeft.SubIndex = 0;
                bLeft.DisplayName = "Botón Verde Izquierdo (Mano L)";
                bLeft.ActionHint = "[Mantener Clic Izq] + [Clic Der] en Botón Verde Derecho";
                count++;
            }

            Transform rightGreen = FindRecursive(blowRoot, "Boton_Verde_Der");
            if (rightGreen != null)
            {
                blowMolder.RightGreenButton = rightGreen;
                EnsureClickableCollider(rightGreen.gameObject, new Vector3(0.12f, 0.12f, 0.12f));
                SimulatorInteractable bRight = rightGreen.gameObject.AddComponent<SimulatorInteractable>();
                bRight.Type = InteractableType.BlowStartButton;
                bRight.SubIndex = 1;
                bRight.DisplayName = "Botón Verde Derecho (Mano R)";
                bRight.ActionHint = "[Mantener Clic Der] + [Clic Izq] en Botón Verde Izquierdo";
                count++;
            }

            Transform stopBtn = FindRecursive(blowRoot, "Boton_STOP_Emergencia");
            if (stopBtn != null)
            {
                blowMolder.EmergencyStopButton = stopBtn;
                EnsureClickableCollider(stopBtn.gameObject, new Vector3(0.12f, 0.12f, 0.12f));
                SimulatorInteractable bStop = stopBtn.gameObject.AddComponent<SimulatorInteractable>();
                bStop.Type = InteractableType.EmergencyStopButton;
                bStop.DisplayName = "Parada de Emergencia (STOP)";
                bStop.ActionHint = "[E] Activar o liberar parada de emergencia";
                count++;
            }

            Transform sampleBottle = FindRecursive(cellRoot, "Bidon_5Gal_Muestra");
            if (sampleBottle != null)
            {
                blowMolder.SampleBottleReference = sampleBottle.gameObject;
                count++;
            }

            Transform samplePreform = FindRecursive(cellRoot, "Horno_Preforma_1");
            if (samplePreform != null)
            {
                blowMolder.SamplePreformReference = samplePreform.gameObject;
                count++;
            }

            return count;
        }

        private static TMP_Text AttachWorldScreenCanvas(
            Transform screenTransform,
            string canvasName,
            TMP_FontAsset font,
            float maxFontSize,
            float minFontSize,
            float targetCanvasHeightPx,
            Color panelColor,
            Color borderColor)
        {
            Renderer r = screenTransform.GetComponentInChildren<Renderer>();
            Vector3 worldCenter = r != null ? r.bounds.center : screenTransform.position;
            Vector3 worldSize = r != null ? r.bounds.size : new Vector3(0.12f, 0.08f, 0.02f);
            float zExtent = r != null ? r.bounds.extents.z : 0.008f;

            float safeHeight = Mathf.Max(0.035f, worldSize.y);
            float scale = Mathf.Clamp(safeHeight / targetCanvasHeightPx, 0.00025f, 0.0020f);

            GameObject canvasObj = new GameObject(canvasName);
            canvasObj.transform.SetParent(screenTransform, true);
            canvasObj.transform.position = worldCenter + Vector3.forward * (zExtent + 0.0045f);
            canvasObj.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            canvasObj.transform.localScale = Vector3.one * scale;

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform canvasRt = canvasObj.GetComponent<RectTransform>();
            float widthPx = Mathf.Max(160f, (worldSize.x / scale) * 0.96f);
            float heightPx = Mathf.Max(140f, (worldSize.y / scale) * 0.96f);
            canvasRt.sizeDelta = new Vector2(widthPx, heightPx);

            GameObject borderObj = CreateUiPanel(canvasObj.transform, "Frame", Vector2.zero, Vector2.one, borderColor);
            GameObject bgObj = CreateUiPanel(borderObj.transform, "Background", new Vector2(0.025f, 0.03f), new Vector2(0.975f, 0.97f), panelColor);

            GameObject txtObj = new GameObject("DisplayText");
            txtObj.transform.SetParent(bgObj.transform, false);
            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            ConfigureSharpTmpText(tmp, font, maxFontSize, TextAlignmentOptions.Center, Color.white, true);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = minFontSize;
            tmp.fontSizeMax = maxFontSize;
            tmp.text = "---";

            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(8f, 6f);
            txtRt.offsetMax = new Vector2(-8f, -6f);

            return tmp;
        }

        private static void BuildIndustrialEnvironment(
            Transform parent,
            TMP_FontAsset font,
            out Transform ppeStationTarget,
            out Transform pneumaticRegulatorTarget,
            out Transform approvedDrop,
            out Transform scrapDrop,
            out Transform cooledPreformDrop)
        {
            GameObject envRoot = new GameObject("Entorno_Industrial");
            envRoot.transform.SetParent(parent, false);

            Material floorMat = CreateLitMaterial("Mat_Piso_Industrial", new Color(0.24f, 0.26f, 0.29f, 1f), 0.25f, 0.1f);
            Material stripeMat = CreateLitMaterial("Mat_Seguridad_Amarillo", new Color(0.92f, 0.72f, 0.08f, 1f), 0.3f, 0.05f);
            Material wallMat = CreateLitMaterial("Mat_Pared_Planta", new Color(0.76f, 0.78f, 0.80f, 1f), 0.15f, 0.05f);
            Material blueBinMat = CreateLitMaterial("Mat_Cajon_Azul", new Color(0.12f, 0.36f, 0.68f, 1f), 0.35f, 0.2f);
            Material cooledBinMat = CreateLitMaterial("Mat_Preformas_Enfriadas", new Color(0.11f, 0.39f, 0.52f, 1f), 0.35f, 0.2f);
            Material amberEppMat = CreateLitMaterial("Mat_Estacion_EPP", new Color(0.88f, 0.52f, 0.08f, 1f), 0.35f, 0.15f);
            Material greenBinMat = CreateLitMaterial("Mat_Estacion_Apto", new Color(0.14f, 0.58f, 0.28f, 1f), 0.35f, 0.15f);
            Material redBinMat = CreateLitMaterial("Mat_Estacion_Descarte", new Color(0.74f, 0.18f, 0.16f, 1f), 0.35f, 0.15f);
            Material metalMat = CreateLitMaterial("Mat_Valvula_Metal", new Color(0.62f, 0.66f, 0.70f, 1f), 0.7f, 0.75f);

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Piso_Industrial";
            floor.transform.SetParent(envRoot.transform, false);
            floor.transform.position = new Vector3(0.2f, -0.05f, 0.8f);
            floor.transform.localScale = new Vector3(14f, 0.1f, 12f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            CreateSafetyStrip(envRoot.transform, "Linea_Seguridad_Frente", new Vector3(0.25f, 0.004f, 1.38f), new Vector3(4.6f, 0.008f, 0.08f), stripeMat);
            CreateSafetyStrip(envRoot.transform, "Linea_Seguridad_Fondo", new Vector3(0.25f, 0.004f, -1.35f), new Vector3(4.6f, 0.008f, 0.08f), stripeMat);
            CreateSafetyStrip(envRoot.transform, "Linea_Seguridad_Izq", new Vector3(-2.05f, 0.004f, 0.02f), new Vector3(0.08f, 0.008f, 2.8f), stripeMat);
            CreateSafetyStrip(envRoot.transform, "Linea_Seguridad_Der", new Vector3(2.55f, 0.004f, 0.02f), new Vector3(0.08f, 0.008f, 2.8f), stripeMat);

            CreateWall(envRoot.transform, "Pared_Fondo", new Vector3(0.2f, 2.4f, -4.8f), new Vector3(14f, 4.8f, 0.2f), wallMat);
            CreateWall(envRoot.transform, "Pared_Izq", new Vector3(-6.8f, 2.4f, 0.8f), new Vector3(0.2f, 4.8f, 12f), wallMat);
            CreateWall(envRoot.transform, "Pared_Der", new Vector3(7.2f, 2.4f, 0.8f), new Vector3(0.2f, 4.8f, 12f), wallMat);
            CreateWall(envRoot.transform, "Pared_Frente", new Vector3(0.2f, 2.4f, 6.4f), new Vector3(14f, 4.8f, 0.2f), wallMat);

            GameObject ppeStation = CreateStationTable(
                envRoot.transform,
                "Estacion_Guantes_EPP",
                new Vector3(-1.55f, 0f, 1.48f),
                new Vector3(0.56f, 0.82f, 0.48f),
                amberEppMat,
                "GUANTES EPP\n[G] o [E]",
                font,
                new Color(0.36f, 0.20f, 0.04f, 0.96f));

            SimulatorInteractable ppeInter = ppeStation.AddComponent<SimulatorInteractable>();
            ppeInter.Type = InteractableType.PpeGloveStation;
            ppeInter.DisplayName = "Estación EPP: Guantes Térmicos";
            ppeInter.ActionHint = "[E] o tecla [G] para equipar guantes térmicos";
            ppeStationTarget = ppeStation.transform;

            GameObject coldBin = CreateStationTable(
                envRoot.transform,
                "Estacion_Preformas_Frias",
                new Vector3(-1.55f, 0f, 0.45f),
                new Vector3(0.68f, 0.78f, 0.62f),
                blueBinMat,
                "PREFORMAS FRIAS\n[Clic] Tomar",
                font,
                new Color(0.06f, 0.22f, 0.46f, 0.96f));

            SimulatorInteractable coldInter = coldBin.AddComponent<SimulatorInteractable>();
            coldInter.Type = InteractableType.ColdPreformBin;
            coldInter.DisplayName = "Cajón de Preformas PET Frías";
            coldInter.ActionHint = "[Clic Izq/Der] Tomar preforma fría para recargar horno";

            GameObject approvedStation = CreateStationTable(
                envRoot.transform,
                "Estacion_Clasificacion_Apto",
                new Vector3(2.10f, 0f, 0.72f),
                new Vector3(0.86f, 0.74f, 0.76f),
                greenBinMat,
                "ESTACION APTO\nBidón Conforme",
                font,
                new Color(0.06f, 0.34f, 0.14f, 0.96f));

            SimulatorInteractable okInter = approvedStation.AddComponent<SimulatorInteractable>();
            okInter.Type = InteractableType.ClassificationApprovedBin;
            okInter.DisplayName = "Estación Clasificación: APTO";
            okInter.ActionHint = "[Clic Izq/Der] Depositar bidón conforme para diagnóstico";

            approvedDrop = new GameObject("ApprovedDropPoint").transform;
            approvedDrop.SetParent(approvedStation.transform, false);
            approvedDrop.localPosition = new Vector3(0f, 0.76f, 0f);

            GameObject scrapStation = CreateStationTable(
                envRoot.transform,
                "Estacion_Clasificacion_Descarte",
                new Vector3(2.10f, 0f, -0.32f),
                new Vector3(0.86f, 0.74f, 0.76f),
                redBinMat,
                "ESTACION DESCARTE\nBidón Defectuoso",
                font,
                new Color(0.45f, 0.08f, 0.08f, 0.96f));

            SimulatorInteractable scrapInter = scrapStation.AddComponent<SimulatorInteractable>();
            scrapInter.Type = InteractableType.ClassificationScrapBin;
            scrapInter.DisplayName = "Estación Clasificación: DESCARTE";
            scrapInter.ActionHint = "[Clic Izq/Der] Descartar bidón defectuoso o preforma quemada";

            scrapDrop = new GameObject("ScrapDropPoint").transform;
            scrapDrop.SetParent(scrapStation.transform, false);
            scrapDrop.localPosition = new Vector3(0f, 0.76f, 0f);

            GameObject cooledStation = CreateStationTable(
                envRoot.transform,
                "Estacion_Preformas_Enfriadas",
                new Vector3(2.10f, 0f, 1.68f),
                new Vector3(0.76f, 0.76f, 0.64f),
                cooledBinMat,
                "PREFORMAS ENFRIADAS\n[Clic] Depositar",
                font,
                new Color(0.05f, 0.22f, 0.32f, 0.96f));

            SimulatorInteractable cooledInter = cooledStation.AddComponent<SimulatorInteractable>();
            cooledInter.Type = InteractableType.CooledPreformBin;
            cooledInter.DisplayName = "Bandeja de Preformas Enfriadas";
            cooledInter.ActionHint = "[Clic Izq/Der] Depositar preforma enfriada o retirada del molde";

            cooledPreformDrop = new GameObject("CooledPreformDropPoint").transform;
            cooledPreformDrop.SetParent(cooledStation.transform, false);
            cooledPreformDrop.localPosition = new Vector3(0f, 0.78f, 0f);

            GameObject valveStation = new GameObject("Valvula_Reguladora_Neumatica");
            valveStation.transform.SetParent(envRoot.transform, false);
            valveStation.transform.position = new Vector3(1.38f, 1.25f, 0.56f);

            GameObject valveBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
            valveBody.name = "Cuerpo_Valvula";
            valveBody.transform.SetParent(valveStation.transform, false);
            valveBody.transform.localScale = new Vector3(0.16f, 0.22f, 0.12f);
            valveBody.GetComponent<Renderer>().sharedMaterial = metalMat;
            Object.DestroyImmediate(valveBody.GetComponent<Collider>());

            GameObject valveWheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            valveWheel.name = "Volante_Valvula";
            valveWheel.transform.SetParent(valveStation.transform, false);
            valveWheel.transform.localPosition = new Vector3(0f, 0f, 0.09f);
            valveWheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            valveWheel.transform.localScale = new Vector3(0.12f, 0.025f, 0.12f);
            valveWheel.GetComponent<Renderer>().sharedMaterial = redBinMat;
            Object.DestroyImmediate(valveWheel.GetComponent<Collider>());

            BoxCollider valveCol = valveStation.AddComponent<BoxCollider>();
            valveCol.size = new Vector3(0.24f, 0.28f, 0.24f);
            SimulatorInteractable valveInter = valveStation.AddComponent<SimulatorInteractable>();
            valveInter.Type = InteractableType.PressureRegulator;
            valveInter.DisplayName = "Válvula Reguladora Neumática L-BS511";
            valveInter.ActionHint = "[E] Verificar y calibrar presiones (LP 0.90 / HP 3.00 MPa)";

            CreateStationLabel(valveStation.transform, new Vector3(0f, 0.22f, 0.08f), "AIRE COMPRIMIDO\n[E] Calibrar", font, new Color(0.06f, 0.16f, 0.28f, 0.96f), 0.38f, 0.15f);
            pneumaticRegulatorTarget = valveStation.transform;

            CreateIndustrialLighting(envRoot.transform);
        }

        private static void CreateIndustrialLighting(Transform parent)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.44f, 0.47f, 0.52f, 1f);

            Light[] existingLights = Object.FindObjectsByType<Light>();
            Light dirLight = null;
            for (int i = 0; i < existingLights.Length; i++)
            {
                if (existingLights[i].type == LightType.Directional)
                {
                    dirLight = existingLights[i];
                    break;
                }
            }

            if (dirLight != null)
            {
                dirLight.intensity = 1.15f;
                dirLight.color = new Color(1f, 0.98f, 0.95f, 1f);
                dirLight.transform.rotation = Quaternion.Euler(48f, -145f, 0f);
            }

            CreatePointLight(parent, "Luz_Industrial_Horno", new Vector3(-0.55f, 3.1f, 1.4f), new Color(1f, 0.96f, 0.90f, 1f), 4.5f, 8.5f);
            CreatePointLight(parent, "Luz_Industrial_Sopladora", new Vector3(0.95f, 3.1f, 1.4f), new Color(0.93f, 0.97f, 1f, 1f), 4.5f, 8.5f);
        }

        private static void CreatePointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.position = pos;
            Light l = obj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
        }

        private static FirstPersonOperatorController BuildFirstPersonPlayer(Transform parent, Transform cellRoot, BlowMoldingController blowMolder)
        {
            GameObject playerObj = new GameObject("Operario_FPS");
            playerObj.transform.SetParent(parent, false);
            playerObj.transform.position = new Vector3(0.15f, 0.05f, 2.35f);
            playerObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            CharacterController cc = playerObj.AddComponent<CharacterController>();
            cc.height = 1.76f;
            cc.radius = 0.28f;
            cc.center = new Vector3(0f, 0.88f, 0f);
            cc.stepOffset = 0.25f;

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            cam.transform.SetParent(playerObj.transform, false);
            cam.transform.localPosition = new Vector3(0f, 1.56f, 0f);
            cam.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
            cam.nearClipPlane = 0.04f;
            cam.fieldOfView = 62f;

            GameObject handsPivot = new GameObject("HandsPivot");
            handsPivot.transform.SetParent(cam.transform, false);
            handsPivot.transform.localPosition = new Vector3(0f, -0.26f, 0.40f);

            Material skinMat = CreateLitMaterial("Mat_Mano_Operario", new Color(0.86f, 0.67f, 0.55f, 1f), 0.25f, 0f);
            Material sleeveMat = CreateLitMaterial("Mat_Manga_Operario", new Color(0.22f, 0.36f, 0.56f, 1f), 0.25f, 0.1f);
            Material cableMat = CreateLitMaterial("Mat_Brazo_Extensible", new Color(0.16f, 0.20f, 0.26f, 1f), 0.45f, 0.4f);

            List<Renderer> handRenderers = new List<Renderer>();
            List<Renderer> cuffRenderers = new List<Renderer>();

            CreateDualHandAssembly(
                handsPivot.transform,
                -0.24f,
                "Izq",
                skinMat,
                sleeveMat,
                cableMat,
                handRenderers,
                cuffRenderers,
                out Transform leftShoulder,
                out Transform leftHand,
                out Transform leftCable,
                out Transform leftHoldAnchor);

            CreateDualHandAssembly(
                handsPivot.transform,
                0.24f,
                "Der",
                skinMat,
                sleeveMat,
                cableMat,
                handRenderers,
                cuffRenderers,
                out Transform rightShoulder,
                out Transform rightHand,
                out Transform rightCable,
                out Transform rightHoldAnchor);

            FirstPersonOperatorController fps = playerObj.AddComponent<FirstPersonOperatorController>();
            fps.Controller = cc;
            fps.PlayerCamera = cam;
            fps.HandsPivot = handsPivot.transform;
            fps.LeftShoulderAnchor = leftShoulder;
            fps.RightShoulderAnchor = rightShoulder;
            fps.LeftHandTransform = leftHand;
            fps.RightHandTransform = rightHand;
            fps.LeftArmCable = leftCable;
            fps.RightArmCable = rightCable;
            fps.LeftHoldAnchor = leftHoldAnchor;
            fps.RightHoldAnchor = rightHoldAnchor;
            fps.HandRenderers = handRenderers.ToArray();
            fps.CuffRenderers = cuffRenderers.ToArray();
            fps.LeftGreenButtonTarget = blowMolder != null ? blowMolder.LeftGreenButton : null;
            fps.RightGreenButtonTarget = blowMolder != null ? blowMolder.RightGreenButton : null;

            Transform samplePreform = FindRecursive(cellRoot, "Horno_Preforma_1");
            if (samplePreform != null)
            {
                fps.HeldPreformTemplate = samplePreform.gameObject;
            }

            return fps;
        }

        private static void CreateDualHandAssembly(
            Transform parent,
            float xOffset,
            string side,
            Material handMat,
            Material sleeveMat,
            Material cableMat,
            List<Renderer> handRenderers,
            List<Renderer> cuffRenderers,
            out Transform shoulderAnchor,
            out Transform handTransform,
            out Transform cableTransform,
            out Transform holdAnchor)
        {
            GameObject shoulderObj = new GameObject($"Hombro_{side}");
            shoulderObj.transform.SetParent(parent, false);
            shoulderObj.transform.localPosition = new Vector3(xOffset * 1.15f, -0.06f, -0.22f);
            shoulderAnchor = shoulderObj.transform;

            GameObject cableObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cableObj.name = $"BrazoExtensible_{side}";
            Object.DestroyImmediate(cableObj.GetComponent<Collider>());
            cableObj.transform.SetParent(parent, false);
            cableObj.GetComponent<Renderer>().sharedMaterial = cableMat;
            cableTransform = cableObj.transform;

            GameObject handRoot = new GameObject($"ManoRig_{side}");
            handRoot.transform.SetParent(parent, false);
            handRoot.transform.localPosition = new Vector3(xOffset, 0f, 0.04f);
            handRoot.transform.localRotation = Quaternion.Euler(10f, xOffset < 0f ? 10f : -10f, 0f);
            handTransform = handRoot.transform;

            GameObject cuff = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cuff.name = $"Manguito_{side}";
            Object.DestroyImmediate(cuff.GetComponent<Collider>());
            cuff.transform.SetParent(handRoot.transform, false);
            cuff.transform.localPosition = new Vector3(0f, -0.008f, -0.065f);
            cuff.transform.localScale = new Vector3(0.088f, 0.072f, 0.11f);
            Renderer cr = cuff.GetComponent<Renderer>();
            cr.sharedMaterial = sleeveMat;
            cuffRenderers.Add(cr);

            GameObject palm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            palm.name = $"Palma_{side}";
            Object.DestroyImmediate(palm.GetComponent<Collider>());
            palm.transform.SetParent(handRoot.transform, false);
            palm.transform.localPosition = new Vector3(0f, 0f, 0.045f);
            palm.transform.localScale = new Vector3(0.082f, 0.048f, 0.125f);
            Renderer pr = palm.GetComponent<Renderer>();
            pr.sharedMaterial = handMat;
            handRenderers.Add(pr);

            GameObject thumb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            thumb.name = $"Pulgar_{side}";
            Object.DestroyImmediate(thumb.GetComponent<Collider>());
            thumb.transform.SetParent(handRoot.transform, false);
            thumb.transform.localPosition = new Vector3(xOffset < 0f ? 0.048f : -0.048f, 0.012f, 0.045f);
            thumb.transform.localScale = new Vector3(0.028f, 0.028f, 0.068f);
            Renderer tr = thumb.GetComponent<Renderer>();
            tr.sharedMaterial = handMat;
            handRenderers.Add(tr);

            GameObject holdObj = new GameObject($"HoldAnchor_{side}");
            holdObj.transform.SetParent(handRoot.transform, false);
            holdObj.transform.localPosition = new Vector3(0f, 0.03f, 0.11f);
            holdAnchor = holdObj.transform;
        }

        private static void EnsureInputSystemEventSystem(Transform parent)
        {
            EventSystem existing = Object.FindAnyObjectByType<EventSystem>();
            if (existing != null)
            {
                StandaloneInputModule legacy = existing.GetComponent<StandaloneInputModule>();
                if (legacy != null)
                {
                    Object.DestroyImmediate(legacy);
                }

                if (existing.GetComponent<InputSystemUIInputModule>() == null)
                {
                    existing.gameObject.AddComponent<InputSystemUIInputModule>();
                }

                return;
            }

            GameObject esObj = new GameObject("EventSystem");
            esObj.transform.SetParent(parent, false);
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }

        private static SimulatorHudController BuildHudCanvas(
            Transform parent,
            TMP_FontAsset font,
            out TemperatureConfigPanel tempPanel,
            out RectTransform offscreenRoot,
            out RectTransform offscreenArrowGraphic,
            out TMP_Text offscreenLabel)
        {
            GameObject canvasObj = new GameObject("HUD_Simulador_LeBao");
            canvasObj.transform.SetParent(parent, false);

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            SimulatorHudController hud = canvasObj.AddComponent<SimulatorHudController>();

            GameObject scorePanel = CreateBorderedPanel(
                canvasObj.transform,
                "TopLeftScorePanel",
                new Vector2(0.012f, 0.835f),
                new Vector2(0.375f, 0.985f),
                new Color(0.05f, 0.08f, 0.13f, 0.92f),
                new Color(0.24f, 0.72f, 0.94f, 0.65f));

            hud.ScoreSummaryText = CreateUiText(scorePanel.transform, "ScoreSummary", font, 18f, TextAlignmentOptions.TopLeft, new Vector2(0.03f, 0.40f), new Vector2(0.97f, 0.95f), Color.white, false);
            hud.ScoreSummaryText.enableAutoSizing = true;
            hud.ScoreSummaryText.fontSizeMin = 12f;
            hud.ScoreSummaryText.fontSizeMax = 18f;
            hud.GlovesStatusText = CreateUiText(scorePanel.transform, "GlovesStatus", font, 16f, TextAlignmentOptions.Left, new Vector2(0.03f, 0.20f), new Vector2(0.97f, 0.40f), Color.white, true);
            hud.GlovesStatusText.enableAutoSizing = true;
            hud.GlovesStatusText.fontSizeMin = 11f;
            hud.GlovesStatusText.fontSizeMax = 16f;
            hud.AudioStatusText = CreateUiText(scorePanel.transform, "AudioStatus", font, 15f, TextAlignmentOptions.Left, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.20f), Color.white, true);
            hud.AudioStatusText.enableAutoSizing = true;
            hud.AudioStatusText.fontSizeMin = 11f;
            hud.AudioStatusText.fontSizeMax = 15f;

            GameObject transferPanel = CreateBorderedPanel(
                canvasObj.transform,
                "TransferTimerPanel",
                new Vector2(0.012f, 0.750f),
                new Vector2(0.375f, 0.822f),
                new Color(0.14f, 0.08f, 0.05f, 0.95f),
                new Color(0.96f, 0.64f, 0.14f, 0.85f));
            hud.TransferTimerPanel = transferPanel;
            hud.TransferTimerText = CreateUiText(transferPanel.transform, "TransferTimerText", font, 22f, TextAlignmentOptions.Center, new Vector2(0.04f, 0.30f), new Vector2(0.96f, 0.95f), Color.white, true);
            GameObject tBarBg = CreateUiPanel(transferPanel.transform, "TransferBarBg", new Vector2(0.04f, 0.10f), new Vector2(0.96f, 0.26f), new Color(0.18f, 0.18f, 0.22f, 1f));
            GameObject tBarFill = CreateUiPanel(tBarBg.transform, "TransferBarFill", Vector2.zero, Vector2.one, new Color(0.22f, 0.88f, 0.42f, 1f));
            hud.TransferTimerBar = tBarFill.GetComponent<Image>();
            hud.TransferTimerBar.type = Image.Type.Filled;
            hud.TransferTimerBar.fillMethod = Image.FillMethod.Horizontal;

            GameObject tutorialPanel = CreateBorderedPanel(
                canvasObj.transform,
                "RightTutorialPanel",
                new Vector2(0.670f, 0.310f),
                new Vector2(0.988f, 0.985f),
                new Color(0.05f, 0.08f, 0.14f, 0.93f),
                new Color(0.24f, 0.84f, 0.98f, 0.82f));

            GameObject headerBar = CreateUiPanel(tutorialPanel.transform, "TutorialHeaderBar", new Vector2(0.025f, 0.895f), new Vector2(0.975f, 0.978f), new Color(0.09f, 0.18f, 0.29f, 0.95f));
            hud.ModeBadgeText = CreateUiText(headerBar.transform, "ModeBadge", font, 16f, TextAlignmentOptions.Left, new Vector2(0.03f, 0.06f), new Vector2(0.57f, 0.94f), new Color(0.45f, 0.92f, 1f, 1f), true);
            hud.ModeBadgeText.enableAutoSizing = true;
            hud.ModeBadgeText.fontSizeMin = 11f;
            hud.ModeBadgeText.fontSizeMax = 16f;
            hud.StepBadgeText = CreateUiText(headerBar.transform, "StepBadge", font, 17f, TextAlignmentOptions.Right, new Vector2(0.57f, 0.06f), new Vector2(0.97f, 0.94f), new Color(1f, 0.86f, 0.24f, 1f), true);
            hud.StepBadgeText.enableAutoSizing = true;
            hud.StepBadgeText.fontSizeMin = 12f;
            hud.StepBadgeText.fontSizeMax = 17f;

            hud.StepTitleText = CreateUiText(tutorialPanel.transform, "StepTitle", font, 23f, TextAlignmentOptions.Left, new Vector2(0.035f, 0.790f), new Vector2(0.965f, 0.885f), Color.white, true);
            hud.StepTitleText.enableAutoSizing = true;
            hud.StepTitleText.fontSizeMin = 15f;
            hud.StepTitleText.fontSizeMax = 23f;

            GameObject instrBox = CreateUiPanel(tutorialPanel.transform, "InstructionBox", new Vector2(0.025f, 0.315f), new Vector2(0.975f, 0.780f), new Color(0.08f, 0.12f, 0.20f, 0.92f));
            instrBox.AddComponent<RectMask2D>();
            hud.StepInstructionText = CreateUiText(instrBox.transform, "StepInstruction", font, 18f, TextAlignmentOptions.TopLeft, new Vector2(0.035f, 0.04f), new Vector2(0.965f, 0.96f), new Color(0.92f, 0.96f, 1f, 1f), false);
            hud.StepInstructionText.enableAutoSizing = true;
            hud.StepInstructionText.fontSizeMin = 11f;
            hud.StepInstructionText.fontSizeMax = 18f;

            GameObject progBg = CreateUiPanel(tutorialPanel.transform, "ProgressBg", new Vector2(0.035f, 0.268f), new Vector2(0.965f, 0.295f), new Color(0.16f, 0.22f, 0.30f, 1f));
            GameObject progFillObj = CreateUiPanel(progBg.transform, "ProgressFill", Vector2.zero, Vector2.one, new Color(0.18f, 0.88f, 0.56f, 1f));
            hud.StepProgressFill = progFillObj.GetComponent<Image>();
            hud.StepProgressFill.type = Image.Type.Filled;
            hud.StepProgressFill.fillMethod = Image.FillMethod.Horizontal;

            GameObject keysBox = CreateUiPanel(tutorialPanel.transform, "KeysHintBox", new Vector2(0.025f, 0.145f), new Vector2(0.975f, 0.248f), new Color(0.10f, 0.16f, 0.24f, 0.94f));
            hud.StepControlsText = CreateUiText(keysBox.transform, "StepControls", font, 15f, TextAlignmentOptions.Center, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), new Color(1f, 0.90f, 0.38f, 1f), true);
            hud.StepControlsText.enableAutoSizing = true;
            hud.StepControlsText.fontSizeMin = 11f;
            hud.StepControlsText.fontSizeMax = 15f;

            GameObject tutActionsRow = new GameObject("TutorialActionsRow");
            tutActionsRow.transform.SetParent(tutorialPanel.transform, false);
            RectTransform tutRowRt = tutActionsRow.AddComponent<RectTransform>();
            tutRowRt.anchorMin = new Vector2(0.025f, 0.022f);
            tutRowRt.anchorMax = new Vector2(0.975f, 0.125f);
            tutRowRt.offsetMin = Vector2.zero;
            tutRowRt.offsetMax = Vector2.zero;
            hud.TutorialActionsRow = tutActionsRow;

            hud.NextTutorialStepButton = CreateUiButton(tutActionsRow.transform, "BtnNextTutorialStep", "SIGUIENTE PASO", font, 15f, new Vector2(0f, 0f), new Vector2(0.485f, 1f), new Color(0.14f, 0.50f, 0.34f, 0.94f));
            hud.NextTutorialStepButtonText = hud.NextTutorialStepButton.GetComponentInChildren<TMP_Text>();
            hud.SkipTutorialButton = CreateUiButton(tutActionsRow.transform, "BtnSkipTutorial", "SALTAR TUTORIAL", font, 15f, new Vector2(0.515f, 0f), new Vector2(1f, 1f), new Color(0.68f, 0.22f, 0.18f, 0.94f));

            GameObject shiftClockPanel = CreateBorderedPanel(
                canvasObj.transform,
                "ShiftClockPanel",
                new Vector2(0.392f, 0.892f),
                new Vector2(0.648f, 0.985f),
                new Color(0.05f, 0.09f, 0.15f, 0.92f),
                new Color(0.32f, 0.82f, 0.98f, 0.78f));
            hud.ShiftClockPanel = shiftClockPanel;
            hud.ShiftClockTimeText = CreateUiText(shiftClockPanel.transform, "ClockTimeText", font, 27f, TextAlignmentOptions.Center, new Vector2(0.04f, 0.38f), new Vector2(0.96f, 0.95f), Color.white, true);
            hud.ShiftClockTimeText.enableAutoSizing = true;
            hud.ShiftClockTimeText.fontSizeMin = 16f;
            hud.ShiftClockTimeText.fontSizeMax = 27f;
            hud.ShiftClockSubtitleText = CreateUiText(shiftClockPanel.transform, "ClockSubtitleText", font, 14f, TextAlignmentOptions.Center, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.36f), new Color(0.75f, 0.90f, 1f, 0.95f), true);
            hud.ShiftClockSubtitleText.enableAutoSizing = true;
            hud.ShiftClockSubtitleText.fontSizeMin = 10f;
            hud.ShiftClockSubtitleText.fontSizeMax = 14f;

            GameObject crosshairGroup = new GameObject("CrosshairGroup");
            crosshairGroup.transform.SetParent(canvasObj.transform, false);
            RectTransform cgRt = crosshairGroup.AddComponent<RectTransform>();
            cgRt.anchorMin = new Vector2(0.5f, 0.5f);
            cgRt.anchorMax = new Vector2(0.5f, 0.5f);
            cgRt.sizeDelta = new Vector2(120f, 44f);

            GameObject crosshairDot = new GameObject("CrosshairDot");
            crosshairDot.transform.SetParent(crosshairGroup.transform, false);
            Image chImg = crosshairDot.AddComponent<Image>();
            chImg.color = Color.white;
            RectTransform chRt = crosshairDot.GetComponent<RectTransform>();
            chRt.anchorMin = new Vector2(0.5f, 0.5f);
            chRt.anchorMax = new Vector2(0.5f, 0.5f);
            chRt.sizeDelta = new Vector2(10f, 10f);
            hud.CrosshairImage = chImg;

            CreateReticleBadge(crosshairGroup.transform, "LeftHandIndicator", new Vector2(-34f, 0f), "L", font, out hud.LeftHandReticleBg, out hud.LeftHandReticleText);
            CreateReticleBadge(crosshairGroup.transform, "RightHandIndicator", new Vector2(34f, 0f), "R", font, out hud.RightHandReticleBg, out hud.RightHandReticleText);

            GameObject promptPanel = CreateBorderedPanel(
                canvasObj.transform,
                "InteractionPromptPanel",
                new Vector2(0.255f, 0.082f),
                new Vector2(0.655f, 0.182f),
                new Color(0.04f, 0.08f, 0.13f, 0.92f),
                new Color(0.24f, 0.88f, 0.82f, 0.72f));
            hud.InteractionPromptPanel = promptPanel;
            hud.InteractionTitleText = CreateUiText(promptPanel.transform, "InteractionTitle", font, 21f, TextAlignmentOptions.Center, new Vector2(0.03f, 0.48f), new Vector2(0.97f, 0.95f), new Color(0.45f, 0.96f, 1f, 1f), true);
            hud.InteractionHintText = CreateUiText(promptPanel.transform, "InteractionHint", font, 17f, TextAlignmentOptions.Center, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.50f), Color.white, false);

            GameObject footerPanel = CreateBorderedPanel(
                canvasObj.transform,
                "ControlsFooterPanel",
                new Vector2(0.255f, 0.014f),
                new Vector2(0.988f, 0.068f),
                new Color(0.04f, 0.07f, 0.11f, 0.88f),
                new Color(0.22f, 0.36f, 0.52f, 0.55f));
            hud.ControlsFooterText = CreateUiText(footerPanel.transform, "ControlsFooter", font, 16f, TextAlignmentOptions.Center, new Vector2(0.02f, 0f), new Vector2(0.98f, 1f), new Color(0.90f, 0.94f, 0.98f, 1f), false);

            GameObject alertPanel = CreateBorderedPanel(
                canvasObj.transform,
                "AlertBannerPanel",
                new Vector2(0.392f, 0.785f),
                new Vector2(0.648f, 0.878f),
                new Color(0.68f, 0.12f, 0.08f, 0.96f),
                new Color(1f, 0.75f, 0.25f, 0.95f));
            hud.AlertBannerPanel = alertPanel;
            hud.AlertBannerText = CreateUiText(alertPanel.transform, "AlertBannerText", font, 18f, TextAlignmentOptions.Center, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), Color.white, true);

            Color bidonHeaderCol = new Color(0.30f, 0.76f, 0.98f, 0.44f);
            Color bidonPanelCol = new Color(0.26f, 0.72f, 0.96f, 0.28f);
            Color bidonBtnCol = new Color(0.36f, 0.80f, 0.99f, 0.36f);
            Color bidonBorderCol = new Color(0.68f, 0.93f, 1.0f, 0.80f);

            hud.FaultDropdownToggleButton = CreateUiButton(
                canvasObj.transform,
                "FaultDropdownToggleButton",
                "▲  SIMULACION FALLAS (Alt / 1-6)",
                font,
                15f,
                new Vector2(0.012f, 0.014f),
                new Vector2(0.242f, 0.068f),
                bidonHeaderCol);
            hud.FaultDropdownToggleText = hud.FaultDropdownToggleButton.GetComponentInChildren<TMP_Text>();

            GameObject faultPanel = CreateBorderedPanel(
                canvasObj.transform,
                "FaultSimulationPanel",
                new Vector2(0.012f, 0.074f),
                new Vector2(0.242f, 0.455f),
                bidonPanelCol,
                bidonBorderCol);
            hud.FaultDropdownContent = faultPanel;

            hud.FaultLowPressureButton = CreateUiButton(faultPanel.transform, "BtnFaultLowPressure", "[1] Bajar Presión Alta (<2 MPa)", font, 15f, new Vector2(0.04f, 0.865f), new Vector2(0.96f, 0.980f), bidonBtnCol);
            hud.FaultPidMismatchButton = CreateUiButton(faultPanel.transform, "BtnFaultPidSpread", "[2] Descalibrar PID (Espesor)", font, 15f, new Vector2(0.04f, 0.728f), new Vector2(0.96f, 0.843f), bidonBtnCol);
            hud.FaultOverheatButton = CreateUiButton(faultPanel.transform, "BtnFaultOverheat", "Sobrecalentar PID (>135 C)", font, 15f, new Vector2(0.04f, 0.591f), new Vector2(0.96f, 0.706f), bidonBtnCol);
            hud.FaultNeckOverheatButton = CreateUiButton(faultPanel.transform, "BtnFaultNeckOverheat", "[5] Deformar Pico (PID A-D)", font, 15f, new Vector2(0.04f, 0.454f), new Vector2(0.96f, 0.569f), bidonBtnCol);
            hud.FaultBaseScorchButton = CreateUiButton(faultPanel.transform, "BtnFaultBaseScorch", "[6] Quemar Base (PID I-L)", font, 15f, new Vector2(0.04f, 0.317f), new Vector2(0.96f, 0.432f), bidonBtnCol);
            hud.FaultJamButton = CreateUiButton(faultPanel.transform, "BtnFaultJam", "[3] Simular Atasco en Horno", font, 15f, new Vector2(0.04f, 0.180f), new Vector2(0.96f, 0.295f), bidonBtnCol);
            hud.FaultRestoreButton = CreateUiButton(faultPanel.transform, "BtnFaultRestore", "[4] Restaurar Condiciones OK", font, 15f, new Vector2(0.04f, 0.043f), new Vector2(0.96f, 0.158f), bidonBtnCol);
            faultPanel.SetActive(false);

            GameObject offscreenObj = new GameObject("OffscreenTutorialArrow");
            offscreenObj.transform.SetParent(canvasObj.transform, false);
            offscreenRoot = offscreenObj.AddComponent<RectTransform>();
            offscreenRoot.sizeDelta = new Vector2(126f, 64f);
            Image offBg = offscreenObj.AddComponent<Image>();
            offBg.color = new Color(0.08f, 0.12f, 0.18f, 0.90f);
            Outline offOutline = offscreenObj.AddComponent<Outline>();
            offOutline.effectColor = new Color(1f, 0.86f, 0.16f, 0.95f);
            offOutline.effectDistance = new Vector2(2f, -2f);

            GameObject arrowGfxObj = new GameObject("ArrowGlyph");
            arrowGfxObj.transform.SetParent(offscreenObj.transform, false);
            offscreenArrowGraphic = arrowGfxObj.AddComponent<RectTransform>();
            offscreenArrowGraphic.anchorMin = new Vector2(0.5f, 0.62f);
            offscreenArrowGraphic.anchorMax = new Vector2(0.5f, 0.62f);
            offscreenArrowGraphic.sizeDelta = new Vector2(36f, 36f);
            TextMeshProUGUI arrowGlyphTxt = arrowGfxObj.AddComponent<TextMeshProUGUI>();
            ConfigureSharpTmpText(arrowGlyphTxt, font, 30f, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.16f, 1f), true);
            arrowGlyphTxt.text = ">";

            offscreenLabel = CreateUiText(offscreenObj.transform, "OffscreenLabel", font, 14f, TextAlignmentOptions.Center, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.42f), Color.white, true);
            offscreenLabel.text = "OBJETIVO";
            offscreenObj.SetActive(false);

            GameObject diagPanel = CreateBorderedPanel(
                canvasObj.transform,
                "DiagnosticModalPanel",
                new Vector2(0.20f, 0.18f),
                new Vector2(0.80f, 0.82f),
                new Color(0.05f, 0.08f, 0.13f, 0.97f),
                new Color(0.28f, 0.84f, 0.96f, 0.85f));
            hud.DiagnosticModalPanel = diagPanel;
            hud.DiagnosticTitleText = CreateUiText(diagPanel.transform, "DiagTitle", font, 30f, TextAlignmentOptions.Center, new Vector2(0.04f, 0.83f), new Vector2(0.96f, 0.96f), Color.white, true);
            hud.DiagnosticBodyText = CreateUiText(diagPanel.transform, "DiagBody", font, 21f, TextAlignmentOptions.TopLeft, new Vector2(0.05f, 0.38f), new Vector2(0.95f, 0.81f), new Color(0.92f, 0.95f, 0.98f, 1f), false);
            hud.DiagnosticTelemetryText = CreateUiText(diagPanel.transform, "DiagTelemetry", font, 18f, TextAlignmentOptions.TopLeft, new Vector2(0.05f, 0.16f), new Vector2(0.95f, 0.36f), new Color(0.65f, 0.90f, 1f, 1f), false);
            hud.DiagnosticContinueButton = CreateUiButton(diagPanel.transform, "BtnDiagContinue", "CONTINUAR PRODUCCION", font, 20f, new Vector2(0.30f, 0.03f), new Vector2(0.70f, 0.13f), new Color(0.16f, 0.56f, 0.34f, 1f));

            tempPanel = BuildTemperatureConfigModal(canvasObj.transform, font);

            return hud;
        }

        private static TemperatureConfigPanel BuildTemperatureConfigModal(Transform canvasTransform, TMP_FontAsset font)
        {
            GameObject modalBackdrop = CreateUiPanel(canvasTransform, "TemperatureConfigModal", Vector2.zero, Vector2.one, new Color(0.02f, 0.04f, 0.07f, 0.78f));
            TemperatureConfigPanel panelComp = modalBackdrop.AddComponent<TemperatureConfigPanel>();
            panelComp.ModalRoot = modalBackdrop;
            panelComp.ZoneCards = new TemperatureZoneCardUi[12];

            GameObject window = CreateBorderedPanel(
                modalBackdrop.transform,
                "TemperatureWindow",
                new Vector2(0.08f, 0.07f),
                new Vector2(0.92f, 0.93f),
                new Color(0.05f, 0.09f, 0.15f, 0.98f),
                new Color(0.24f, 0.82f, 0.98f, 0.90f));

            TMP_Text title = CreateUiText(window.transform, "TempModalTitle", font, 28f, TextAlignmentOptions.Center, new Vector2(0.03f, 0.91f), new Vector2(0.97f, 0.98f), Color.white, true);
            title.text = "CONFIGURACION DE TEMPERATURAS DEL HORNO LEBAO (12 ZONAS PID)";

            panelComp.HeaderStatusText = CreateUiText(window.transform, "TempModalStatus", font, 20f, TextAlignmentOptions.Center, new Vector2(0.03f, 0.845f), new Vector2(0.97f, 0.91f), new Color(0.86f, 0.93f, 0.98f, 1f), false);

            GameObject gridHost = new GameObject("ZonesGrid");
            gridHost.transform.SetParent(window.transform, false);
            RectTransform gridRt = gridHost.AddComponent<RectTransform>();
            gridRt.anchorMin = new Vector2(0.025f, 0.15f);
            gridRt.anchorMax = new Vector2(0.975f, 0.83f);
            gridRt.offsetMin = Vector2.zero;
            gridRt.offsetMax = Vector2.zero;

            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    int idx = row * 4 + col;
                    float xMin = col * 0.25f + 0.008f;
                    float xMax = (col + 1) * 0.25f - 0.008f;
                    float yMax = 1f - row * 0.333f - 0.012f;
                    float yMin = 1f - (row + 1) * 0.333f + 0.012f;

                    GameObject cardObj = CreateBorderedPanel(
                        gridHost.transform,
                        $"ZoneCard_{(char)('A' + idx)}",
                        new Vector2(xMin, yMin),
                        new Vector2(xMax, yMax),
                        new Color(0.08f, 0.12f, 0.19f, 0.95f),
                        new Color(0.24f, 0.44f, 0.64f, 0.72f));

                    TemperatureZoneCardUi card = new TemperatureZoneCardUi();
                    card.CardBackground = cardObj.GetComponent<Image>();
                    card.ZoneTitleText = CreateUiText(cardObj.transform, "Title", font, 19f, TextAlignmentOptions.Center, new Vector2(0.04f, 0.76f), new Vector2(0.96f, 0.96f), new Color(1f, 0.86f, 0.34f, 1f), true);
                    card.PvValueText = CreateUiText(cardObj.transform, "PV", font, 19f, TextAlignmentOptions.Left, new Vector2(0.06f, 0.50f), new Vector2(0.52f, 0.74f), Color.white, true);
                    card.SvValueText = CreateUiText(cardObj.transform, "SV", font, 19f, TextAlignmentOptions.Right, new Vector2(0.48f, 0.50f), new Vector2(0.94f, 0.74f), Color.white, true);

                    card.MinusButton = CreateUiButton(cardObj.transform, "BtnMinus", "-", font, 24f, new Vector2(0.05f, 0.12f), new Vector2(0.21f, 0.44f), new Color(0.58f, 0.20f, 0.18f, 1f));
                    card.PlusButton = CreateUiButton(cardObj.transform, "BtnPlus", "+", font, 24f, new Vector2(0.79f, 0.12f), new Vector2(0.95f, 0.44f), new Color(0.16f, 0.52f, 0.28f, 1f));
                    card.SvSlider = CreateUiSlider(cardObj.transform, "SliderSV", new Vector2(0.24f, 0.18f), new Vector2(0.76f, 0.38f));

                    panelComp.ZoneCards[idx] = card;
                }
            }

            panelComp.ApplyOptimalButton = CreateUiButton(window.transform, "BtnOptimal105", "Aplicar perfil óptimo (105 C)", font, 19f, new Vector2(0.03f, 0.03f), new Vector2(0.32f, 0.125f), new Color(0.14f, 0.54f, 0.32f, 1f));
            panelComp.RaiseAllButton = CreateUiButton(window.transform, "BtnRaiseAll", "Subir todas +5 C", font, 19f, new Vector2(0.34f, 0.03f), new Vector2(0.53f, 0.125f), new Color(0.68f, 0.34f, 0.10f, 1f));
            panelComp.LowerAllButton = CreateUiButton(window.transform, "BtnLowerAll", "Bajar todas -5 C", font, 19f, new Vector2(0.55f, 0.03f), new Vector2(0.74f, 0.125f), new Color(0.18f, 0.40f, 0.66f, 1f));
            panelComp.CloseButton = CreateUiButton(window.transform, "BtnCloseTempModal", "CERRAR (ESC)", font, 21f, new Vector2(0.76f, 0.03f), new Vector2(0.97f, 0.125f), new Color(0.62f, 0.16f, 0.16f, 1f));

            modalBackdrop.SetActive(false);
            return panelComp;
        }

        private static Slider CreateUiSlider(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject sliderObj = new GameObject(name);
            sliderObj.transform.SetParent(parent, false);
            RectTransform rt = sliderObj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            GameObject bg = CreateUiPanel(sliderObj.transform, "Background", new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), new Color(0.18f, 0.24f, 0.34f, 1f));

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            GameObject fill = CreateUiPanel(fillArea.transform, "Fill", Vector2.zero, Vector2.one, new Color(0.22f, 0.78f, 0.96f, 1f));

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = Vector2.zero;
            haRt.offsetMax = Vector2.zero;

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            Image handleImg = handle.AddComponent<Image>();
            handleImg.color = Color.white;
            RectTransform hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(20f, 28f);

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.targetGraphic = handleImg;
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = hRt;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 60f;
            slider.maxValue = 150f;
            slider.wholeNumbers = true;
            slider.value = 108f;

            if (bg == null)
            {
                return slider;
            }

            return slider;
        }

        private static void CreateReticleBadge(
            Transform parent,
            string name,
            Vector2 anchoredPos,
            string letter,
            TMP_FontAsset font,
            out Image bgImg,
            out TMP_Text labelTxt)
        {
            GameObject badge = new GameObject(name);
            badge.transform.SetParent(parent, false);
            RectTransform rt = badge.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(30f, 30f);

            bgImg = badge.AddComponent<Image>();
            bgImg.color = new Color(0.08f, 0.12f, 0.18f, 0.65f);
            Outline outline = badge.AddComponent<Outline>();
            outline.effectColor = new Color(0.75f, 0.90f, 1f, 0.75f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            labelTxt = CreateUiText(badge.transform, "Letter", font, 18f, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Color.white, true);
            labelTxt.text = letter;
        }

        private static GameObject CreateStationTable(
            Transform parent,
            string name,
            Vector3 position,
            Vector3 size,
            Material material,
            string labelText,
            TMP_FontAsset font,
            Color labelBg)
        {
            GameObject station = new GameObject(name);
            station.transform.SetParent(parent, false);
            station.transform.position = position;

            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = "Mesa";
            block.transform.SetParent(station.transform, false);
            block.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(block.GetComponent<Collider>());

            BoxCollider col = station.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, size.y * 0.5f + 0.1f, 0f);
            col.size = new Vector3(size.x, size.y + 0.25f, size.z);

            CreateStationLabel(station.transform, new Vector3(0f, size.y + 0.24f, size.z * 0.45f), labelText, font, labelBg, 0.76f, 0.28f);
            return station;
        }

        private static void CreateStationLabel(
            Transform parent,
            Vector3 localPos,
            string text,
            TMP_FontAsset font,
            Color bgColor,
            float widthMeters,
            float heightMeters)
        {
            GameObject canvasObj = new GameObject("WorldLabel");
            canvasObj.transform.SetParent(parent, false);
            canvasObj.transform.localPosition = localPos;
            canvasObj.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            canvasObj.transform.localScale = Vector3.one * 0.0012f;

            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform rt = canvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2((widthMeters / 0.0012f), (heightMeters / 0.0012f));

            GameObject bg = CreateBorderedPanel(canvasObj.transform, "Bg", Vector2.zero, Vector2.one, bgColor, new Color(1f, 1f, 1f, 0.65f));
            TMP_Text tmp = CreateUiText(bg.transform, "Label", font, 52f, TextAlignmentOptions.Center, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), Color.white, true);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 24f;
            tmp.fontSizeMax = 54f;
            tmp.text = text;
        }

        private static void CreateSafetyStrip(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = name;
            Object.DestroyImmediate(strip.GetComponent<Collider>());
            strip.transform.SetParent(parent, false);
            strip.transform.position = pos;
            strip.transform.localScale = scale;
            strip.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateWall(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent, false);
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static GameObject CreateBorderedPanel(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color fillColor,
            Color borderColor)
        {
            GameObject panel = CreateUiPanel(parent, name, anchorMin, anchorMax, fillColor);
            Outline outline = panel.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(2f, -2f);
            return panel;
        }

        private static GameObject CreateUiPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.color = color;
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return obj;
        }

        private static TMP_Text CreateUiText(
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
            ConfigureSharpTmpText(tmp, font, fontSize, alignment, color, bold);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return tmp;
        }

        private static void ConfigureSharpTmpText(
            TextMeshProUGUI tmp,
            TMP_FontAsset font,
            float fontSize,
            TextAlignmentOptions alignment,
            Color color,
            bool bold)
        {
            if (font != null)
            {
                tmp.font = font;
            }

            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.extraPadding = true;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.textWrappingMode = TextWrappingModes.Normal;
        }

        private static Button CreateUiButton(
            Transform parent,
            string name,
            string label,
            TMP_FontAsset font,
            float fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color bgColor)
        {
            GameObject btnObj = CreateBorderedPanel(parent, name, anchorMin, anchorMax, bgColor, new Color(1f, 1f, 1f, 0.35f));
            Button btn = btnObj.AddComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.highlightedColor = bgColor * 1.25f;
            colors.pressedColor = bgColor * 0.8f;
            btn.colors = colors;

            TMP_Text txt = CreateUiText(btnObj.transform, "Text", font, fontSize, TextAlignmentOptions.Center, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), Color.white, true);
            txt.text = label;
            return btn;
        }

        private static BoxCollider EnsureClickableCollider(GameObject target, Vector3 minimumLocalSize)
        {
            BoxCollider col = target.GetComponent<BoxCollider>();
            if (col == null)
            {
                col = target.AddComponent<BoxCollider>();
            }

            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds worldBounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    worldBounds.Encapsulate(renderers[i].bounds);
                }

                Vector3 localCenter = target.transform.InverseTransformPoint(worldBounds.center);
                Vector3 localSize = target.transform.InverseTransformVector(worldBounds.size);
                localSize = new Vector3(
                    Mathf.Max(Mathf.Abs(localSize.x), minimumLocalSize.x),
                    Mathf.Max(Mathf.Abs(localSize.y), minimumLocalSize.y),
                    Mathf.Max(Mathf.Abs(localSize.z), minimumLocalSize.z));

                col.center = localCenter;
                col.size = localSize;
            }
            else
            {
                col.center = Vector3.zero;
                col.size = minimumLocalSize;
            }

            return col;
        }

        private static Material CreateLitMaterial(string name, Color color, float smoothness, float metallic)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material mat = new Material(shader);
            mat.name = name;
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }

            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }

            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", smoothness);
            }

            if (mat.HasProperty("_Metallic"))
            {
                mat.SetFloat("_Metallic", metallic);
            }

            return mat;
        }

        private static TMP_FontAsset EnsureTmpFontAsset()
        {
            TMP_FontAsset liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LiberationFontPath);
            if (liberation != null)
            {
                return liberation;
            }

            if (TMP_Settings.defaultFontAsset != null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            string[] libGuids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
            for (int i = 0; i < libGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(libGuids[i]);
                TMP_FontAsset loaded = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (loaded != null)
                {
                    return loaded;
                }
            }

            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontAssetPath);
            if (existing != null)
            {
                return existing;
            }

            Font builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (builtinFont == null)
            {
                builtinFont = Font.CreateDynamicFontFromOSFont("Arial", 32);
            }

            if (builtinFont == null)
            {
                return null;
            }

            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            {
                AssetDatabase.CreateFolder("Assets", "Materials");
            }

            TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(builtinFont);
            if (created != null)
            {
                AssetDatabase.CreateAsset(created, FallbackFontAssetPath);
                if (created.atlasTexture != null)
                {
                    created.atlasTexture.name = "LeBao_TMP_Font_Atlas";
                    AssetDatabase.AddObjectToAsset(created.atlasTexture, created);
                }

                if (created.material != null)
                {
                    created.material.name = "LeBao_TMP_Font_Material";
                    AssetDatabase.AddObjectToAsset(created.material, created);
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            return created;
        }

        private static void EnsureFbxMeshReadable(string assetPath)
        {
            ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer != null && !importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
        }

        private static Transform FindRecursive(Transform root, string exactName)
        {
            if (root == null)
            {
                return null;
            }

            if (root.name == exactName)
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindRecursive(root.GetChild(i), exactName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
