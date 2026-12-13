using System;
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

            for (int i = 0; i < cachedRenderers.Length; i++)
            {
                Renderer r = cachedRenderers[i];
                if (r == null)
                {
                    continue;
                }

                if (r.name.Contains("LamparaIR") || r.name.Contains("Piloto"))
                {
                    continue;
                }

                r.GetPropertyBlock(propertyBlock);
                if (highlighted)
                {
                    propertyBlock.SetColor(EmissionColorId, new Color(0.08f, 0.24f, 0.34f, 1f));
                }
                else
                {
                    propertyBlock.Clear();
                }

                r.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
