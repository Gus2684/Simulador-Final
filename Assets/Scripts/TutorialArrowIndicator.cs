using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace LeBaoSimulator
{
    public class TutorialArrowIndicator : MonoBehaviour
    {
        public Camera PlayerCamera;
        public RectTransform OffscreenIndicatorRoot;
        public RectTransform OffscreenArrowGraphic;
        public TMP_Text OffscreenLabelText;

        public float FloatHeightOffset = 0.30f;
        public float BobAmplitude = 0.075f;
        public float BobFrequency = 3.6f;
        public float RotationSpeed = 120f;

        private GameObject arrowVisualRoot;
        private GameObject highlightBoxObj;
        private Light beaconLight;
        private GameObject worldSignRoot;
        private TMP_Text worldSignText;

        private Material arrowEmissiveMaterial;
        private Material highlightBoxMaterial;
        private TMP_FontAsset uiFont;

        private Vector3 currentTargetWorldPos;
        private Vector3 currentTargetSize = new Vector3(0.24f, 0.24f, 0.24f);
        private bool isTargetActive;
        private string currentTargetLabel = "OBJETIVO";
        private string currentActionPrompt = "AQUI";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");

        private void Awake()
        {
            BuildProceduralBeaconVisuals();
            SetVisible(false);
        }

        public void ConfigureRuntimeUi(Camera cam, Transform hudCanvasTransform, TMP_FontAsset font)
        {
            if (cam != null)
            {
                PlayerCamera = cam;
            }

            if (font != null)
            {
                uiFont = font;
                if (worldSignText != null)
                {
                    worldSignText.font = font;
                }
            }

            if (OffscreenIndicatorRoot == null && hudCanvasTransform != null)
            {
                CreateRuntimeOffscreenIndicator(hudCanvasTransform, uiFont);
            }
        }

        private void Update()
        {
            if (PlayerCamera == null)
            {
                PlayerCamera = Camera.main;
            }

            if (!isTargetActive || arrowVisualRoot == null)
            {
                if (OffscreenIndicatorRoot != null && OffscreenIndicatorRoot.gameObject.activeSelf)
                {
                    OffscreenIndicatorRoot.gameObject.SetActive(false);
                }

                return;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.8f);
            float bob = Mathf.Sin(Time.time * BobFrequency) * BobAmplitude;

            Vector3 desiredArrowPos = currentTargetWorldPos + Vector3.up * (FloatHeightOffset + bob);
            arrowVisualRoot.transform.position = Vector3.Lerp(arrowVisualRoot.transform.position, desiredArrowPos, Time.deltaTime * 15f);
            arrowVisualRoot.transform.Rotate(Vector3.up, RotationSpeed * Time.deltaTime, Space.World);

            if (highlightBoxObj != null)
            {
                highlightBoxObj.transform.position = Vector3.Lerp(highlightBoxObj.transform.position, currentTargetWorldPos, Time.deltaTime * 18f);
                float scalePulse = 1.0f + 0.08f * pulse;
                highlightBoxObj.transform.localScale = currentTargetSize * scalePulse;
            }

            if (worldSignRoot != null)
            {
                Vector3 signPos = currentTargetWorldPos + Vector3.up * (FloatHeightOffset + 0.34f + bob * 0.5f);
                worldSignRoot.transform.position = Vector3.Lerp(worldSignRoot.transform.position, signPos, Time.deltaTime * 15f);
                if (PlayerCamera != null)
                {
                    Vector3 toCam = worldSignRoot.transform.position - PlayerCamera.transform.position;
                    if (toCam.sqrMagnitude > 0.001f)
                    {
                        worldSignRoot.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
                    }
                }
            }

            Color mainCol = Color.Lerp(new Color(1.0f, 0.86f, 0.12f, 1f), new Color(0.14f, 0.96f, 1.0f, 1f), pulse);
            if (arrowEmissiveMaterial != null)
            {
                SetMatColor(arrowEmissiveMaterial, mainCol);
                arrowEmissiveMaterial.SetColor(EmissionColorId, mainCol * (2.2f + pulse * 0.9f));
            }

            if (highlightBoxMaterial != null)
            {
                Color boxCol = new Color(mainCol.r, mainCol.g, mainCol.b, Mathf.Lerp(0.18f, 0.42f, pulse));
                SetMatColor(highlightBoxMaterial, boxCol);
                highlightBoxMaterial.SetColor(EmissionColorId, mainCol * Mathf.Lerp(1.0f, 2.2f, pulse));
            }

            if (beaconLight != null)
            {
                beaconLight.color = mainCol;
                beaconLight.intensity = Mathf.Lerp(1.4f, 3.0f, pulse);
            }

            UpdateOffscreenDirectionalArrow();
        }

        public void SetTarget(Vector3 worldPosition, string label, float customHeightOffset = 0.30f, string actionHint = "TOCA AQUI", Vector3? boxSize = null)
        {
            bool wasActive = isTargetActive;
            currentTargetWorldPos = worldPosition;
            currentTargetLabel = string.IsNullOrEmpty(label) ? "OBJETIVO" : label;
            currentActionPrompt = string.IsNullOrEmpty(actionHint) ? "TOCA AQUI" : actionHint;
            FloatHeightOffset = Mathf.Max(0.22f, customHeightOffset);
            currentTargetSize = boxSize ?? new Vector3(0.24f, 0.24f, 0.24f);

            if (worldSignText != null)
            {
                worldSignText.text = $"<color=#FFEE44><b>{currentActionPrompt}</b></color>\n{currentTargetLabel}";
            }

            SetVisible(true);

            if (!wasActive)
            {
                if (arrowVisualRoot != null)
                {
                    arrowVisualRoot.transform.position = worldPosition + Vector3.up * FloatHeightOffset;
                }

                if (highlightBoxObj != null)
                {
                    highlightBoxObj.transform.position = worldPosition;
                }

                if (worldSignRoot != null)
                {
                    worldSignRoot.transform.position = worldPosition + Vector3.up * (FloatHeightOffset + 0.34f);
                }
            }
        }

        public void Hide()
        {
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            isTargetActive = visible;
            if (arrowVisualRoot != null && arrowVisualRoot.activeSelf != visible)
            {
                arrowVisualRoot.SetActive(visible);
            }

            if (highlightBoxObj != null && highlightBoxObj.activeSelf != visible)
            {
                highlightBoxObj.SetActive(visible);
            }

            if (worldSignRoot != null && worldSignRoot.activeSelf != visible)
            {
                worldSignRoot.SetActive(visible);
            }

            if (!visible && OffscreenIndicatorRoot != null && OffscreenIndicatorRoot.gameObject.activeSelf)
            {
                OffscreenIndicatorRoot.gameObject.SetActive(false);
            }
        }

        private void UpdateOffscreenDirectionalArrow()
        {
            if (OffscreenIndicatorRoot == null || PlayerCamera == null)
            {
                return;
            }

            Vector3 targetPos = currentTargetWorldPos + Vector3.up * (FloatHeightOffset * 0.5f);
            Vector3 vp = PlayerCamera.WorldToViewportPoint(targetPos);
            bool isBehind = vp.z < 0f;
            bool isOnScreen = !isBehind && vp.x >= 0.08f && vp.x <= 0.92f && vp.y >= 0.10f && vp.y <= 0.90f;

            if (isOnScreen)
            {
                if (OffscreenIndicatorRoot.gameObject.activeSelf)
                {
                    OffscreenIndicatorRoot.gameObject.SetActive(false);
                }

                return;
            }

            if (!OffscreenIndicatorRoot.gameObject.activeSelf)
            {
                OffscreenIndicatorRoot.gameObject.SetActive(true);
            }

            Vector2 dirFromCenter = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
            if (isBehind)
            {
                dirFromCenter = -dirFromCenter;
            }

            if (dirFromCenter.sqrMagnitude < 0.0001f)
            {
                dirFromCenter = Vector2.right;
            }

            dirFromCenter.Normalize();

            float maxX = 0.41f;
            float maxY = 0.38f;
            float scaleX = Mathf.Abs(dirFromCenter.x) > 0.001f ? maxX / Mathf.Abs(dirFromCenter.x) : 999f;
            float scaleY = Mathf.Abs(dirFromCenter.y) > 0.001f ? maxY / Mathf.Abs(dirFromCenter.y) : 999f;
            float factor = Mathf.Min(scaleX, scaleY);

            Vector2 clampedViewport = new Vector2(0.5f, 0.5f) + dirFromCenter * factor;
            OffscreenIndicatorRoot.anchorMin = clampedViewport;
            OffscreenIndicatorRoot.anchorMax = clampedViewport;
            OffscreenIndicatorRoot.anchoredPosition = Vector2.zero;

            if (OffscreenArrowGraphic != null)
            {
                float angleDeg = Mathf.Atan2(dirFromCenter.y, dirFromCenter.x) * Mathf.Rad2Deg;
                OffscreenArrowGraphic.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            }

            if (OffscreenLabelText != null)
            {
                float dist = Vector3.Distance(PlayerCamera.transform.position, currentTargetWorldPos);
                OffscreenLabelText.text = $"{currentTargetLabel}\n<size=85%>({dist:0.0}m)</size>";
            }
        }

        private void BuildProceduralBeaconVisuals()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            arrowEmissiveMaterial = new Material(shader);
            arrowEmissiveMaterial.EnableKeyword("_EMISSION");
            Color startCol = new Color(1.0f, 0.88f, 0.14f, 1f);
            SetMatColor(arrowEmissiveMaterial, startCol);
            arrowEmissiveMaterial.SetColor(EmissionColorId, startCol * 2.4f);

            arrowVisualRoot = new GameObject("TutorialArrow3D_Visual");
            arrowVisualRoot.transform.SetParent(transform, false);

            GameObject meshHolder = new GameObject("ArrowGeometry");
            meshHolder.transform.SetParent(arrowVisualRoot.transform, false);
            meshHolder.transform.localScale = Vector3.one * 1.45f;
            MeshFilter mf = meshHolder.AddComponent<MeshFilter>();
            MeshRenderer mr = meshHolder.AddComponent<MeshRenderer>();
            mr.sharedMaterial = arrowEmissiveMaterial;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mf.sharedMesh = GenerateDownwardArrowMesh();

            GameObject lightObj = new GameObject("TutorialBeaconLight");
            lightObj.transform.SetParent(arrowVisualRoot.transform, false);
            beaconLight = lightObj.AddComponent<Light>();
            beaconLight.type = LightType.Point;
            beaconLight.color = startCol;
            beaconLight.range = 1.6f;
            beaconLight.intensity = 2.0f;

            // Translucent glowing highlight cube around the target object
            highlightBoxMaterial = new Material(shader);
            highlightBoxMaterial.EnableKeyword("_EMISSION");
            highlightBoxMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (highlightBoxMaterial.HasProperty(SurfaceId))
            {
                highlightBoxMaterial.SetFloat(SurfaceId, 1f);
            }

            if (highlightBoxMaterial.HasProperty(SrcBlendId))
            {
                highlightBoxMaterial.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
            }

            if (highlightBoxMaterial.HasProperty(DstBlendId))
            {
                highlightBoxMaterial.SetFloat(DstBlendId, (float)BlendMode.OneMinusSrcAlpha);
            }

            if (highlightBoxMaterial.HasProperty(ZWriteId))
            {
                highlightBoxMaterial.SetFloat(ZWriteId, 0f);
            }

            highlightBoxMaterial.renderQueue = (int)RenderQueue.Transparent + 8;

            highlightBoxObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            highlightBoxObj.name = "TutorialTargetHighlightBox";
            highlightBoxObj.transform.SetParent(transform, false);
            Collider c = highlightBoxObj.GetComponent<Collider>();
            if (c != null)
            {
                Destroy(c);
            }

            Renderer boxRend = highlightBoxObj.GetComponent<Renderer>();
            boxRend.sharedMaterial = highlightBoxMaterial;
            boxRend.shadowCastingMode = ShadowCastingMode.Off;
            boxRend.receiveShadows = false;

            // Floating world-space instruction sign above arrow
            worldSignRoot = new GameObject("TutorialTargetWorldSign");
            worldSignRoot.transform.SetParent(transform, false);
            worldSignRoot.transform.localScale = Vector3.one * 0.0014f;

            Canvas worldCanvas = worldSignRoot.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.sortingOrder = 22;

            RectTransform signRt = worldSignRoot.GetComponent<RectTransform>();
            signRt.sizeDelta = new Vector2(360f, 112f);

            GameObject bgObj = new GameObject("Bg");
            bgObj.transform.SetParent(worldSignRoot.transform, false);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.04f, 0.14f, 0.24f, 0.92f);
            Outline outline = bgObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.24f, 0.96f, 1.0f, 0.96f);
            outline.effectDistance = new Vector2(3f, -3f);

            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(bgObj.transform, false);
            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null)
            {
                tmp.font = TMP_Settings.defaultFontAsset;
            }

            tmp.fontSize = 26f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 17f;
            tmp.fontSizeMax = 28f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.Normal;

            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0.04f, 0.05f);
            txtRt.anchorMax = new Vector2(0.96f, 0.95f);
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            worldSignText = tmp;
        }

        private void CreateRuntimeOffscreenIndicator(Transform canvasTransform, TMP_FontAsset font)
        {
            GameObject offscreenObj = new GameObject("OffscreenTutorialArrow_Runtime");
            offscreenObj.transform.SetParent(canvasTransform, false);
            OffscreenIndicatorRoot = offscreenObj.AddComponent<RectTransform>();
            OffscreenIndicatorRoot.sizeDelta = new Vector2(156f, 76f);

            Image offBg = offscreenObj.AddComponent<Image>();
            offBg.color = new Color(0.06f, 0.14f, 0.24f, 0.92f);
            Outline offOutline = offscreenObj.AddComponent<Outline>();
            offOutline.effectColor = new Color(1f, 0.86f, 0.16f, 0.98f);
            offOutline.effectDistance = new Vector2(2.5f, -2.5f);

            GameObject arrowGfxObj = new GameObject("ArrowGlyph");
            arrowGfxObj.transform.SetParent(offscreenObj.transform, false);
            OffscreenArrowGraphic = arrowGfxObj.AddComponent<RectTransform>();
            OffscreenArrowGraphic.anchorMin = new Vector2(0.5f, 0.68f);
            OffscreenArrowGraphic.anchorMax = new Vector2(0.5f, 0.68f);
            OffscreenArrowGraphic.sizeDelta = new Vector2(36f, 36f);
            TextMeshProUGUI arrowGlyphTxt = arrowGfxObj.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                arrowGlyphTxt.font = font;
            }

            arrowGlyphTxt.fontSize = 30f;
            arrowGlyphTxt.alignment = TextAlignmentOptions.Center;
            arrowGlyphTxt.color = new Color(1f, 0.88f, 0.16f, 1f);
            arrowGlyphTxt.fontStyle = FontStyles.Bold;
            arrowGlyphTxt.text = "▶";

            GameObject lblObj = new GameObject("OffscreenLabel");
            lblObj.transform.SetParent(offscreenObj.transform, false);
            RectTransform lblRt = lblObj.AddComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0.04f, 0.04f);
            lblRt.anchorMax = new Vector2(0.96f, 0.52f);
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;

            TextMeshProUGUI lblTmp = lblObj.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                lblTmp.font = font;
            }

            lblTmp.fontSize = 14f;
            lblTmp.enableAutoSizing = true;
            lblTmp.fontSizeMin = 11f;
            lblTmp.fontSizeMax = 15f;
            lblTmp.alignment = TextAlignmentOptions.Center;
            lblTmp.color = Color.white;
            lblTmp.fontStyle = FontStyles.Bold;
            lblTmp.textWrappingMode = TextWrappingModes.Normal;
            OffscreenLabelText = lblTmp;

            offscreenObj.SetActive(false);
        }

        private static void SetMatColor(Material mat, Color color)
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

        private static Mesh GenerateDownwardArrowMesh()
        {
            Mesh mesh = new Mesh();
            mesh.name = "ProceduralTutorialArrow3D";

            float tipY = -0.14f;
            float headBaseY = 0.02f;
            float headRadius = 0.085f;
            float shaftRadius = 0.032f;
            float shaftTopY = 0.16f;
            int sides = 8;

            int vertexCount = 1 + sides + sides * 2 + sides + 1;
            Vector3[] verts = new Vector3[vertexCount];
            int tipIndex = 0;
            verts[tipIndex] = new Vector3(0f, tipY, 0f);

            int headRingStart = 1;
            int shaftBotStart = headRingStart + sides;
            int shaftTopStart = shaftBotStart + sides;
            int capCenterIndex = shaftTopStart + sides;

            for (int i = 0; i < sides; i++)
            {
                float angle = (i / (float)sides) * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                verts[headRingStart + i] = new Vector3(cos * headRadius, headBaseY, sin * headRadius);
                verts[shaftBotStart + i] = new Vector3(cos * shaftRadius, headBaseY, sin * shaftRadius);
                verts[shaftTopStart + i] = new Vector3(cos * shaftRadius, shaftTopY, sin * shaftRadius);
            }

            verts[capCenterIndex] = new Vector3(0f, shaftTopY, 0f);

            int[] tris = new int[sides * 18];
            int t = 0;
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;

                tris[t++] = tipIndex;
                tris[t++] = headRingStart + next;
                tris[t++] = headRingStart + i;

                tris[t++] = headRingStart + i;
                tris[t++] = headRingStart + next;
                tris[t++] = shaftBotStart + next;

                tris[t++] = headRingStart + i;
                tris[t++] = shaftBotStart + next;
                tris[t++] = shaftBotStart + i;

                tris[t++] = shaftBotStart + i;
                tris[t++] = shaftBotStart + next;
                tris[t++] = shaftTopStart + next;

                tris[t++] = shaftBotStart + i;
                tris[t++] = shaftTopStart + next;
                tris[t++] = shaftTopStart + i;

                tris[t++] = capCenterIndex;
                tris[t++] = shaftTopStart + i;
                tris[t++] = shaftTopStart + next;
            }

            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
