using TMPro;
using UnityEngine;

namespace LeBaoSimulator
{
    public class TutorialArrowIndicator : MonoBehaviour
    {
        public Camera PlayerCamera;
        public RectTransform OffscreenIndicatorRoot;
        public RectTransform OffscreenArrowGraphic;
        public TMP_Text OffscreenLabelText;

        public float FloatHeightOffset = 0.28f;
        public float BobAmplitude = 0.065f;
        public float BobFrequency = 3.4f;
        public float RotationSpeed = 115f;

        private GameObject arrowVisualRoot;
        private Material arrowEmissiveMaterial;
        private Vector3 currentTargetWorldPos;
        private bool isTargetActive;
        private string currentTargetLabel = "OBJETIVO";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            BuildProceduralArrowMesh();
            SetVisible(false);
        }

        private void Update()
        {
            if (!isTargetActive || arrowVisualRoot == null)
            {
                if (OffscreenIndicatorRoot != null && OffscreenIndicatorRoot.gameObject.activeSelf)
                {
                    OffscreenIndicatorRoot.gameObject.SetActive(false);
                }

                return;
            }

            float bob = Mathf.Sin(Time.time * BobFrequency) * BobAmplitude;
            Vector3 desiredPos = currentTargetWorldPos + Vector3.up * (FloatHeightOffset + bob);
            arrowVisualRoot.transform.position = Vector3.Lerp(arrowVisualRoot.transform.position, desiredPos, Time.deltaTime * 14f);
            arrowVisualRoot.transform.Rotate(Vector3.up, RotationSpeed * Time.deltaTime, Space.World);

            if (arrowEmissiveMaterial != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.5f);
                Color baseCol = Color.Lerp(new Color(1.0f, 0.86f, 0.12f, 1f), new Color(0.18f, 0.96f, 1.0f, 1f), pulse);
                if (arrowEmissiveMaterial.HasProperty(BaseColorId))
                {
                    arrowEmissiveMaterial.SetColor(BaseColorId, baseCol);
                }

                if (arrowEmissiveMaterial.HasProperty(ColorId))
                {
                    arrowEmissiveMaterial.SetColor(ColorId, baseCol);
                }

                arrowEmissiveMaterial.SetColor(EmissionColorId, baseCol * (2.1f + pulse * 0.8f));
            }

            UpdateOffscreenDirectionalArrow();
        }

        public void SetTarget(Vector3 worldPosition, string label, float customHeightOffset = 0.28f)
        {
            bool wasActive = isTargetActive;
            currentTargetWorldPos = worldPosition;
            currentTargetLabel = string.IsNullOrEmpty(label) ? "OBJETIVO" : label;
            FloatHeightOffset = customHeightOffset;
            SetVisible(true);

            if (!wasActive && arrowVisualRoot != null)
            {
                arrowVisualRoot.transform.position = worldPosition + Vector3.up * FloatHeightOffset;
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
            bool isOnScreen = !isBehind && vp.x >= 0.06f && vp.x <= 0.94f && vp.y >= 0.08f && vp.y <= 0.92f;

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

            float maxX = 0.43f;
            float maxY = 0.40f;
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
                OffscreenLabelText.text = currentTargetLabel;
            }
        }

        private void BuildProceduralArrowMesh()
        {
            arrowVisualRoot = new GameObject("TutorialArrow3D_Visual");
            arrowVisualRoot.transform.SetParent(transform, false);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            arrowEmissiveMaterial = new Material(shader);
            arrowEmissiveMaterial.EnableKeyword("_EMISSION");
            Color startCol = new Color(1.0f, 0.88f, 0.14f, 1f);
            if (arrowEmissiveMaterial.HasProperty(BaseColorId))
            {
                arrowEmissiveMaterial.SetColor(BaseColorId, startCol);
            }

            if (arrowEmissiveMaterial.HasProperty(ColorId))
            {
                arrowEmissiveMaterial.SetColor(ColorId, startCol);
            }

            arrowEmissiveMaterial.SetColor(EmissionColorId, startCol * 2.4f);

            GameObject meshHolder = new GameObject("ArrowGeometry");
            meshHolder.transform.SetParent(arrowVisualRoot.transform, false);
            MeshFilter mf = meshHolder.AddComponent<MeshFilter>();
            MeshRenderer mr = meshHolder.AddComponent<MeshRenderer>();
            mr.sharedMaterial = arrowEmissiveMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mf.sharedMesh = GenerateDownwardArrowMesh();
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
