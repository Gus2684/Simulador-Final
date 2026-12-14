using UnityEngine;

namespace LeBaoSimulator
{
    public class SimulatorInteractable : MonoBehaviour
    {
        public InteractableType Type;
        public string DisplayName;
        public string ActionHint;
        public int ZoneIndex;
        public int SubIndex;
        public string Identifier;

        private Renderer[] cachedRenderers;
        private MaterialPropertyBlock propertyBlock;
        private bool isHighlighted;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            cachedRenderers = GetComponentsInChildren<Renderer>(true);
            propertyBlock = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (!isHighlighted)
            {
                return;
            }

            ApplyHighlightEmission(0.55f + 0.45f * Mathf.Sin(Time.time * 7f));
        }

        public void SetHighlighted(bool highlighted)
        {
            if (isHighlighted == highlighted)
            {
                return;
            }

            isHighlighted = highlighted;
            if (cachedRenderers == null || cachedRenderers.Length == 0)
            {
                cachedRenderers = GetComponentsInChildren<Renderer>(true);
            }

            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            if (highlighted)
            {
                ApplyHighlightEmission(1f);
            }
            else
            {
                ClearHighlightEmission();
            }
        }

        private void ApplyHighlightEmission(float pulse)
        {
            if (cachedRenderers == null)
            {
                return;
            }

            bool isMachineControl = FirstPersonOperatorController.IsMachineControlInteractable(Type);
            Color glow = isMachineControl
                ? new Color(0.95f, 0.72f, 0.14f, 1f) * (0.45f * pulse)
                : new Color(0.14f, 0.88f, 0.96f, 1f) * (0.45f * pulse);

            for (int i = 0; i < cachedRenderers.Length; i++)
            {
                Renderer r = cachedRenderers[i];
                if (r == null || r.name.Contains("LamparaIR") || r.name.Contains("Piloto"))
                {
                    continue;
                }

                if (r.GetComponentInParent<Canvas>() != null)
                {
                    continue;
                }

                Material shared = r.sharedMaterial;
                if (shared != null && !shared.IsKeywordEnabled("_EMISSION"))
                {
                    // Enable emission keyword on instance so URP renders hover glow reliably
                    r.material.EnableKeyword("_EMISSION");
                }

                r.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(EmissionColorId, glow);
                r.SetPropertyBlock(propertyBlock);
            }
        }

        private void ClearHighlightEmission()
        {
            if (cachedRenderers == null)
            {
                return;
            }

            for (int i = 0; i < cachedRenderers.Length; i++)
            {
                Renderer r = cachedRenderers[i];
                if (r == null || r.name.Contains("LamparaIR") || r.name.Contains("Piloto"))
                {
                    continue;
                }

                if (r.GetComponentInParent<Canvas>() != null)
                {
                    continue;
                }

                propertyBlock.Clear();
                r.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
