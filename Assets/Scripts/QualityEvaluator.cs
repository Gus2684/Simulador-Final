using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LeBaoSimulator
{
    public class QualityEvaluator : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");

        public BottleInspectionResult Evaluate(PreformThermalData preform, float lowPressureMpa, float highPressureMpa)
        {
            BottleInspectionResult result = new BottleInspectionResult
            {
                NeckTemp = preform.NeckTemp,
                BodyTemp = preform.BodyTemp,
                BaseTemp = preform.BaseTemp,
                TransferSeconds = preform.TransferElapsedSeconds,
                LowPressureMpa = lowPressureMpa,
                HighPressureMpa = highPressureMpa,
                PidZoneSpread = Mathf.Max(preform.UpperLowerSpread, Mathf.Abs(preform.NeckTemp - preform.BaseTemp)),
                HandledWithoutGloves = preform.HandledWithoutGloves,
                SafetyDelta = preform.HandledWithoutGloves ? -20 : 5
            };

            result.TimePoints = CalculateTimeScore(preform.TransferElapsedSeconds);

            if (preform.IsBurned || preform.IsJammed)
            {
                result.DefectType = BottleDefectType.BurnedJam;
                result.IsApproved = false;
                result.Title = "DESCARTE: Preforma Quemada / Atasco";
                result.RootCause = "La preforma sufrió sobreexposición térmica por carga torcida o atasco en el túnel infrarrojo.";
                result.CorrectiveAction = "Verifique la alineación vertical al cargar preformas en los husillos y retire piezas atascadas.";
                result.QualityPoints = 0;
                return result;
            }

            bool localizedNeckOverheat = preform.NeckTemp > 118f && preform.BodyTemp <= 122f && preform.BaseTemp <= 122f;
            bool localizedBaseOverheat = preform.BaseTemp > 118f && preform.NeckTemp <= 122f && preform.BodyTemp <= 122f;

            if (localizedBaseOverheat && (!localizedNeckOverheat || preform.BaseTemp >= preform.NeckTemp))
            {
                result.DefectType = BottleDefectType.ScorchedBase;
                result.IsApproved = false;
                result.Title = "DESCARTE: Base Quemada / Cristalizada";
                result.RootCause = $"Sobrecalentamiento localizado en la base ({preform.BaseTemp:0.0} C > 118 C en zonas PID I-L). El punto de inyección grueso del fondo sufrió degradación térmica y cristalización esferulítica, quedando amarronado/quemado y frágil.";
                result.CorrectiveAction = "Reduzca las zonas PID inferiores (I-L) a 102-108 C, verifique el pre-soplado (0.8-1.0 MPa) para evitar contacto prolongado con la varilla y controle agua fría (8-12 C) y venteos de la base del molde.";
                result.QualityPoints = 20;
                return result;
            }

            if (localizedNeckOverheat)
            {
                result.DefectType = BottleDefectType.NeckSpoutDeformation;
                result.IsApproved = false;
                result.Title = "DESCARTE: Deformación en Zona del Pico / Cuello";
                result.RootCause = $"Calor excesivo en las zonas PID superiores A-D ({preform.NeckTemp:0.0} C > 118 C). La radiación migró por encima del anillo de soporte ablandando el cuello sobre su Tg (70-80 C), ovalizando y torciendo la zona del pico al sellar y soplar.";
                result.CorrectiveAction = "Baje las zonas PID superiores (A-D) a 102-108 C, verifique la alineación de las pantallas térmicas de cuello, el caudal de agua fría (8-12 C) en los rieles portacuello y la extracción de aire caliente del horno.";
                result.QualityPoints = 22;
                return result;
            }

            if (preform.MaxTemp > 125f || preform.AverageTemp > 125f)
            {
                result.DefectType = BottleDefectType.CrystallizationBlowout;
                result.IsApproved = false;
                result.Title = "DESCARTE: Cristalización / Reventón";
                result.RootCause = $"Temperatura excesiva ({preform.MaxTemp:0.0} C > 125 C). El PET cristalizó térmicamente perdiendo elasticidad biaxial y reventó durante el soplado de alta presión.";
                result.CorrectiveAction = "Reduzca el Set Value (SV) de las zonas PID a 105-112 C y aguarde estabilización antes de cargar.";
                result.QualityPoints = 10;
                return result;
            }

            if (highPressureMpa < 2.2f)
            {
                result.DefectType = BottleDefectType.InsufficientPressure;
                result.IsApproved = false;
                result.Title = "DESCARTE: Presión de Soplado Insuficiente";
                result.RootCause = $"Alta presión en {highPressureMpa:0.00} MPa (< 2.20 MPa). El bidón quedó parcialmente inflado y sin definición en hombros ni nervaduras.";
                result.CorrectiveAction = "Restablezca la línea neumática de alta presión entre 2.50 y 3.50 MPa antes de iniciar el ciclo.";
                result.QualityPoints = 25;
                return result;
            }

            if (preform.TransferElapsedSeconds > 6.0f)
            {
                result.DefectType = BottleDefectType.TransferCoolingDeformation;
                result.IsApproved = false;
                result.Title = "DESCARTE: Enfriamiento Asimétrico por Demora";
                result.RootCause = $"Tiempo de transferencia manual de {preform.TransferElapsedSeconds:0.1} s (> 6.0 s). La preforma perdió calor de forma desigual generando deformación lateral.";
                result.CorrectiveAction = "Complete el traspaso desde la salida del horno al molde de la L-BS511 en menos de 5 segundos.";
                result.QualityPoints = 35;
                return result;
            }

            if (preform.AverageTemp < 95f || preform.MinTemp < 90f || preform.LoadedBeforeStabilized)
            {
                result.DefectType = BottleDefectType.Pearlescence;
                result.IsApproved = false;
                result.Title = "DESCARTE: Blanqueamiento (Pearlescence)";
                result.RootCause = preform.LoadedBeforeStabilized
                    ? $"Preforma retirada antes de estabilizar PV=SV (Promedio {preform.AverageTemp:0.0} C). El estirado en frío produjo microfisuras opacas blanquecinas."
                    : $"Temperatura insuficiente ({preform.AverageTemp:0.0} C < 95 C). El PET se estiró por debajo de su ventana térmica causando opacidad blanquecina.";
                result.CorrectiveAction = "Asegure Perilla 1 y 2 encendidas y espere a que PV iguale SV (~108 C) antes de transferir.";
                result.QualityPoints = 30;
                return result;
            }

            if (result.PidZoneSpread > 16f)
            {
                result.DefectType = BottleDefectType.UnevenThickness;
                result.IsApproved = false;
                result.Title = "DESCARTE: Espesor Desparejo / Base Descentrada";
                result.RootCause = $"Gradiente térmico excesivo entre zonas PID superiores e inferiores ({result.PidZoneSpread:0.1} C). El material fluyó de forma asimétrica descentrando la base.";
                result.CorrectiveAction = "Equilibre el perfil PID entre zonas A-D (cuello), E-H (cuerpo) e I-L (base) con diferencia menor a 10 C.";
                result.QualityPoints = 40;
                return result;
            }

            result.DefectType = BottleDefectType.Approved;
            result.IsApproved = true;
            result.Title = "APTO: Bidón PET 5 Galones Conforme";
            result.RootCause = $"Perfil térmico equilibrado ({preform.AverageTemp:0.1} C), traspaso rápido ({preform.TransferElapsedSeconds:0.1} s) y presiones en especificación (LP {lowPressureMpa:0.2} / HP {highPressureMpa:0.2} MPa).";
            result.CorrectiveAction = "Deposite el bidón en la estación de clasificación APTO y continúe la producción.";
            result.QualityPoints = 100;
            return result;
        }

        public void ApplyVisualDefects(GameObject bottleObject, BottleInspectionResult evaluation)
        {
            if (bottleObject == null || evaluation == null)
            {
                return;
            }

            Renderer[] renderers = bottleObject.GetComponentsInChildren<Renderer>(true);
            MeshFilter[] meshFilters = bottleObject.GetComponentsInChildren<MeshFilter>(true);

            switch (evaluation.DefectType)
            {
                case BottleDefectType.Approved:
                    ConfigureBottleMaterials(renderers, new Color(0.14f, 0.62f, 0.96f, 0.42f), 0.94f, true);
                    break;

                case BottleDefectType.Pearlescence:
                    ConfigureBottleMaterials(renderers, new Color(0.86f, 0.91f, 0.96f, 0.92f), 0.24f, false);
                    bottleObject.transform.localScale = Vector3.Scale(bottleObject.transform.localScale, new Vector3(0.96f, 1.04f, 0.96f));
                    break;

                case BottleDefectType.CrystallizationBlowout:
                    ConfigureBottleMaterials(renderers, new Color(0.73f, 0.61f, 0.46f, 0.97f), 0.14f, false);
                    DeformMeshes(meshFilters, BottleDefectType.CrystallizationBlowout);
                    bottleObject.transform.localScale = Vector3.Scale(bottleObject.transform.localScale, new Vector3(1.08f, 0.93f, 1.06f));
                    break;

                case BottleDefectType.BurnedJam:
                    ConfigureBottleMaterials(renderers, new Color(0.22f, 0.14f, 0.09f, 0.98f), 0.1f, false);
                    DeformMeshes(meshFilters, BottleDefectType.CrystallizationBlowout);
                    bottleObject.transform.localScale = Vector3.Scale(bottleObject.transform.localScale, new Vector3(0.75f, 0.78f, 0.75f));
                    break;

                case BottleDefectType.UnevenThickness:
                    ConfigureBottleMaterials(renderers, new Color(0.56f, 0.76f, 0.90f, 0.76f), 0.48f, false);
                    DeformMeshes(meshFilters, BottleDefectType.UnevenThickness);
                    bottleObject.transform.localRotation *= Quaternion.Euler(0f, 0f, 6.5f);
                    break;

                case BottleDefectType.TransferCoolingDeformation:
                    ConfigureBottleMaterials(renderers, new Color(0.45f, 0.70f, 0.88f, 0.72f), 0.42f, false);
                    DeformMeshes(meshFilters, BottleDefectType.TransferCoolingDeformation);
                    break;

                case BottleDefectType.InsufficientPressure:
                    ConfigureBottleMaterials(renderers, new Color(0.26f, 0.65f, 0.92f, 0.62f), 0.65f, true);
                    DeformMeshes(meshFilters, BottleDefectType.InsufficientPressure);
                    bottleObject.transform.localScale = Vector3.Scale(bottleObject.transform.localScale, new Vector3(0.68f, 0.84f, 0.68f));
                    break;

                case BottleDefectType.NeckSpoutDeformation:
                    ApplyLocalizedZoneDefect(
                        meshFilters,
                        BottleDefectType.NeckSpoutDeformation,
                        new Color(0.14f, 0.62f, 0.96f, 0.44f),
                        0.92f,
                        true,
                        new Color(0.64f, 0.80f, 0.94f, 0.86f),
                        0.32f,
                        false);
                    break;

                case BottleDefectType.ScorchedBase:
                    ApplyLocalizedZoneDefect(
                        meshFilters,
                        BottleDefectType.ScorchedBase,
                        new Color(0.14f, 0.62f, 0.96f, 0.44f),
                        0.92f,
                        true,
                        new Color(0.36f, 0.19f, 0.08f, 0.98f),
                        0.16f,
                        false);
                    break;
            }
        }

        private void ConfigureBottleMaterials(Renderer[] renderers, Color color, float smoothness, bool transparent)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                {
                    continue;
                }

                Material mat = r.material;
                if (urpLit != null && (mat == null || mat.shader == null || !mat.shader.name.Contains("Universal Render Pipeline")))
                {
                    mat = new Material(urpLit);
                    r.material = mat;
                }

                if (mat.HasProperty(BaseColorId))
                {
                    mat.SetColor(BaseColorId, color);
                }

                if (mat.HasProperty(ColorId))
                {
                    mat.SetColor(ColorId, color);
                }

                if (mat.HasProperty(SmoothnessId))
                {
                    mat.SetFloat(SmoothnessId, smoothness);
                }

                if (mat.HasProperty(MetallicId))
                {
                    mat.SetFloat(MetallicId, 0.04f);
                }

                if (transparent)
                {
                    if (mat.HasProperty(SurfaceId))
                    {
                        mat.SetFloat(SurfaceId, 1f);
                    }

                    if (mat.HasProperty(BlendId))
                    {
                        mat.SetFloat(BlendId, 0f);
                    }

                    if (mat.HasProperty(SrcBlendId))
                    {
                        mat.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
                    }

                    if (mat.HasProperty(DstBlendId))
                    {
                        mat.SetFloat(DstBlendId, (float)BlendMode.OneMinusSrcAlpha);
                    }

                    if (mat.HasProperty(ZWriteId))
                    {
                        mat.SetFloat(ZWriteId, 0f);
                    }

                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = (int)RenderQueue.Transparent;
                }
                else
                {
                    if (mat.HasProperty(SurfaceId))
                    {
                        mat.SetFloat(SurfaceId, 0f);
                    }

                    if (mat.HasProperty(SrcBlendId))
                    {
                        mat.SetFloat(SrcBlendId, (float)BlendMode.One);
                    }

                    if (mat.HasProperty(DstBlendId))
                    {
                        mat.SetFloat(DstBlendId, (float)BlendMode.Zero);
                    }

                    if (mat.HasProperty(ZWriteId))
                    {
                        mat.SetFloat(ZWriteId, 1f);
                    }

                    mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = (int)RenderQueue.Geometry;
                }
            }
        }

        private void DeformMeshes(MeshFilter[] meshFilters, BottleDefectType defectType)
        {
            for (int f = 0; f < meshFilters.Length; f++)
            {
                MeshFilter mf = meshFilters[f];
                if (mf == null || mf.sharedMesh == null)
                {
                    continue;
                }

                if (!mf.sharedMesh.isReadable)
                {
                    ApplyTransformFallbackDeformation(mf.transform, defectType);
                    continue;
                }

                Mesh meshCopy = Instantiate(mf.sharedMesh);
                Vector3[] vertices = meshCopy.vertices;
                Bounds bounds = meshCopy.bounds;
                float heightSpan = Mathf.Max(0.001f, bounds.size.y);
                float depthSpan = Mathf.Max(0.001f, bounds.size.z);
                bool yIsVertical = bounds.size.y >= bounds.size.z;

                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 v = vertices[i];
                    float hNorm = yIsVertical
                        ? Mathf.Clamp01((v.y - bounds.min.y) / heightSpan)
                        : Mathf.Clamp01((v.z - bounds.min.z) / depthSpan);

                    if (defectType == BottleDefectType.CrystallizationBlowout)
                    {
                        float midWeight = Mathf.Sin(hNorm * Mathf.PI);
                        float rip = Mathf.Sin(v.x * 38f + hNorm * 14f) * 0.035f * midWeight;
                        if (v.x > bounds.center.x && hNorm > 0.25f && hNorm < 0.78f)
                        {
                            v.x -= 0.055f * midWeight;
                        }
                        else
                        {
                            v.x += rip;
                        }

                        if (yIsVertical)
                        {
                            v.z += Mathf.Cos(v.y * 26f) * 0.03f * midWeight;
                        }
                        else
                        {
                            v.y += Mathf.Cos(v.z * 26f) * 0.03f * midWeight;
                        }
                    }
                    else if (defectType == BottleDefectType.UnevenThickness)
                    {
                        float taper = Mathf.Lerp(1.24f, 0.78f, hNorm);
                        float shiftX = (1f - hNorm) * 0.045f;
                        v.x = (v.x - bounds.center.x) * taper + bounds.center.x + shiftX;
                        if (yIsVertical)
                        {
                            v.z = (v.z - bounds.center.z) * Mathf.Lerp(0.84f, 1.15f, hNorm) + bounds.center.z;
                        }
                        else
                        {
                            v.y = (v.y - bounds.center.y) * Mathf.Lerp(0.84f, 1.15f, hNorm) + bounds.center.y;
                        }
                    }
                    else if (defectType == BottleDefectType.TransferCoolingDeformation)
                    {
                        float sideWeight = Mathf.Sin(hNorm * Mathf.PI);
                        if (v.x > bounds.center.x)
                        {
                            v.x -= 0.048f * sideWeight;
                        }

                        v.x += Mathf.Sin(hNorm * Mathf.PI) * 0.025f;
                    }
                    else if (defectType == BottleDefectType.InsufficientPressure)
                    {
                        float pinch = 1f - 0.28f * Mathf.Sin(hNorm * Mathf.PI);
                        v.x = (v.x - bounds.center.x) * pinch + bounds.center.x;
                        if (yIsVertical)
                        {
                            v.z = (v.z - bounds.center.z) * pinch + bounds.center.z;
                        }
                        else
                        {
                            v.y = (v.y - bounds.center.y) * pinch + bounds.center.y;
                        }
                    }

                    vertices[i] = v;
                }

                meshCopy.vertices = vertices;
                meshCopy.RecalculateNormals();
                meshCopy.RecalculateBounds();
                mf.mesh = meshCopy;
            }
        }

        private void ApplyLocalizedZoneDefect(
            MeshFilter[] meshFilters,
            BottleDefectType defectType,
            Color normalBodyColor,
            float normalSmoothness,
            bool normalTransparent,
            Color defectZoneColor,
            float defectSmoothness,
            bool defectTransparent)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material bodyMat = CreateConfiguredBottleMaterial(urpLit, normalBodyColor, normalSmoothness, normalTransparent);
            Material zoneMat = CreateConfiguredBottleMaterial(urpLit, defectZoneColor, defectSmoothness, defectTransparent);

            for (int f = 0; f < meshFilters.Length; f++)
            {
                MeshFilter mf = meshFilters[f];
                if (mf == null || mf.sharedMesh == null)
                {
                    continue;
                }

                Renderer rend = mf.GetComponent<Renderer>();
                if (!mf.sharedMesh.isReadable)
                {
                    if (rend != null)
                    {
                        rend.material = zoneMat;
                    }

                    ApplyTransformFallbackDeformation(mf.transform, defectType);
                    continue;
                }

                Mesh meshCopy = Instantiate(mf.sharedMesh);
                Vector3[] vertices = meshCopy.vertices;
                float minWorldY = float.MaxValue;
                float maxWorldY = float.MinValue;
                float[] worldYs = new float[vertices.Length];

                for (int i = 0; i < vertices.Length; i++)
                {
                    float wy = mf.transform.TransformPoint(vertices[i]).y;
                    worldYs[i] = wy;
                    if (wy < minWorldY)
                    {
                        minWorldY = wy;
                    }

                    if (wy > maxWorldY)
                    {
                        maxWorldY = wy;
                    }
                }

                float spanY = Mathf.Max(0.001f, maxWorldY - minWorldY);
                Bounds bounds = meshCopy.bounds;
                bool yIsVertical = bounds.size.y >= bounds.size.z;
                float[] hNorms = new float[vertices.Length];

                for (int i = 0; i < vertices.Length; i++)
                {
                    float hNorm = Mathf.Clamp01((worldYs[i] - minWorldY) / spanY);
                    hNorms[i] = hNorm;
                    Vector3 v = vertices[i];

                    if (defectType == BottleDefectType.NeckSpoutDeformation && hNorm > 0.68f)
                    {
                        float k = Mathf.Clamp01((hNorm - 0.68f) / 0.32f);
                        float collarWave = Mathf.Sin(k * Mathf.PI);
                        float dx = v.x - bounds.center.x;
                        float dz = yIsVertical ? (v.z - bounds.center.z) : (v.y - bounds.center.y);

                        v.x = bounds.center.x + dx * Mathf.Lerp(1f, 1.32f, k) + k * k * 0.055f + collarWave * 0.018f;
                        if (yIsVertical)
                        {
                            v.z = bounds.center.z + dz * Mathf.Lerp(1f, 0.68f, k) + Mathf.Sin(v.x * 24f) * 0.010f * k;
                            v.y -= k * 0.018f * (dx >= 0f ? 1f : -0.4f);
                        }
                        else
                        {
                            v.y = bounds.center.y + dz * Mathf.Lerp(1f, 0.68f, k) + Mathf.Sin(v.x * 24f) * 0.010f * k;
                            v.z -= k * 0.018f * (dx >= 0f ? 1f : -0.4f);
                        }
                    }
                    else if (defectType == BottleDefectType.ScorchedBase && hNorm < 0.28f)
                    {
                        float k = Mathf.Clamp01((0.28f - hNorm) / 0.28f);
                        float ripple = Mathf.Sin(v.x * 42f + hNorm * 18f) * 0.014f * k;
                        float shrink = Mathf.Lerp(1f, 0.84f, k * k);
                        float dx = v.x - bounds.center.x;
                        float dz = yIsVertical ? (v.z - bounds.center.z) : (v.y - bounds.center.y);

                        v.x = bounds.center.x + dx * shrink + ripple;
                        if (yIsVertical)
                        {
                            v.z = bounds.center.z + dz * shrink - ripple * 0.7f;
                            v.y += k * k * 0.022f;
                        }
                        else
                        {
                            v.y = bounds.center.y + dz * shrink - ripple * 0.7f;
                            v.z += k * k * 0.022f;
                        }
                    }

                    vertices[i] = v;
                }

                int[] allTris = meshCopy.triangles;
                List<int> bodyTris = new List<int>(allTris.Length);
                List<int> zoneTris = new List<int>(allTris.Length / 3);

                for (int t = 0; t + 2 < allTris.Length; t += 3)
                {
                    int i0 = allTris[t];
                    int i1 = allTris[t + 1];
                    int i2 = allTris[t + 2];
                    float avgH = (hNorms[i0] + hNorms[i1] + hNorms[i2]) / 3f;

                    bool inDefectZone = defectType == BottleDefectType.NeckSpoutDeformation
                        ? avgH > 0.74f
                        : avgH < 0.25f;

                    if (inDefectZone)
                    {
                        zoneTris.Add(i0);
                        zoneTris.Add(i1);
                        zoneTris.Add(i2);
                    }
                    else
                    {
                        bodyTris.Add(i0);
                        bodyTris.Add(i1);
                        bodyTris.Add(i2);
                    }
                }

                meshCopy.vertices = vertices;
                if (bodyTris.Count > 0 && zoneTris.Count > 0 && rend != null)
                {
                    meshCopy.subMeshCount = 2;
                    meshCopy.SetTriangles(bodyTris, 0);
                    meshCopy.SetTriangles(zoneTris, 1);
                    rend.materials = new[] { bodyMat, zoneMat };
                }
                else if (rend != null)
                {
                    rend.material = zoneTris.Count > 0 ? zoneMat : bodyMat;
                }

                meshCopy.RecalculateNormals();
                meshCopy.RecalculateBounds();
                mf.mesh = meshCopy;
            }
        }

        private Material CreateConfiguredBottleMaterial(Shader shader, Color color, float smoothness, bool transparent)
        {
            Material mat = new Material(shader);
            ApplyBottleMaterialProps(mat, color, smoothness, transparent);
            return mat;
        }

        private static void ApplyBottleMaterialProps(Material mat, Color color, float smoothness, bool transparent)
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

            if (mat.HasProperty(SmoothnessId))
            {
                mat.SetFloat(SmoothnessId, smoothness);
            }

            if (mat.HasProperty(MetallicId))
            {
                mat.SetFloat(MetallicId, 0.04f);
            }

            if (transparent)
            {
                if (mat.HasProperty(SurfaceId))
                {
                    mat.SetFloat(SurfaceId, 1f);
                }

                if (mat.HasProperty(BlendId))
                {
                    mat.SetFloat(BlendId, 0f);
                }

                if (mat.HasProperty(SrcBlendId))
                {
                    mat.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
                }

                if (mat.HasProperty(DstBlendId))
                {
                    mat.SetFloat(DstBlendId, (float)BlendMode.OneMinusSrcAlpha);
                }

                if (mat.HasProperty(ZWriteId))
                {
                    mat.SetFloat(ZWriteId, 0f);
                }

                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                if (mat.HasProperty(SurfaceId))
                {
                    mat.SetFloat(SurfaceId, 0f);
                }

                if (mat.HasProperty(SrcBlendId))
                {
                    mat.SetFloat(SrcBlendId, (float)BlendMode.One);
                }

                if (mat.HasProperty(DstBlendId))
                {
                    mat.SetFloat(DstBlendId, (float)BlendMode.Zero);
                }

                if (mat.HasProperty(ZWriteId))
                {
                    mat.SetFloat(ZWriteId, 1f);
                }

                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Geometry;
            }
        }

        private static void ApplyTransformFallbackDeformation(Transform target, BottleDefectType defectType)
        {
            if (target == null)
            {
                return;
            }

            if (defectType == BottleDefectType.CrystallizationBlowout)
            {
                target.localScale = Vector3.Scale(target.localScale, new Vector3(1.16f, 0.88f, 0.82f));
            }
            else if (defectType == BottleDefectType.UnevenThickness)
            {
                target.localScale = Vector3.Scale(target.localScale, new Vector3(1.14f, 1.02f, 0.84f));
            }
            else if (defectType == BottleDefectType.TransferCoolingDeformation)
            {
                target.localScale = Vector3.Scale(target.localScale, new Vector3(0.84f, 1.0f, 1.12f));
                target.localRotation *= Quaternion.Euler(0f, 0f, 5f);
            }
            else if (defectType == BottleDefectType.InsufficientPressure)
            {
                target.localScale = Vector3.Scale(target.localScale, new Vector3(0.76f, 0.88f, 0.76f));
            }
            else if (defectType == BottleDefectType.NeckSpoutDeformation)
            {
                target.localRotation *= Quaternion.Euler(4f, 0f, 7f);
            }
            else if (defectType == BottleDefectType.ScorchedBase)
            {
                target.localScale = Vector3.Scale(target.localScale, new Vector3(0.95f, 0.92f, 0.95f));
            }
        }

        private static int CalculateTimeScore(float transferSeconds)
        {
            if (transferSeconds <= 4.0f)
            {
                return 100;
            }

            if (transferSeconds <= 5.0f)
            {
                return 88;
            }

            if (transferSeconds <= 6.0f)
            {
                return 70;
            }

            return Mathf.Max(15, Mathf.RoundToInt(60f - (transferSeconds - 6f) * 12f));
        }
    }
}
