using UnityEngine;

namespace ARLogicLab.Circuit
{
    [DisallowMultipleComponent]
    public sealed class CircuitOutputLed : MonoBehaviour
    {
        [SerializeField] private Color onEmission = new Color(1.0f, 0.025f, 0.015f);
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock propertyBlock;
        private bool value;

        public bool Value { get { return value; } }
        private void Awake() { SetValue(false); }

        public void SetValue(bool newValue)
        {
            value = newValue;
            UpdateEmission();
        }

        private void UpdateEmission()
        {
            if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            int matchedMaterials = 0;
            Color emission = value ? onEmission * 2.2f : Color.black;

            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                Renderer renderer = renderers[rendererIndex];
                Material[] materials = renderer.sharedMaterials;
                for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
                {
                    Material material = materials[materialIndex];
                    if (material == null || !material.HasProperty(EmissionColorId)) continue;
                    bool signalMaterial = material.name.IndexOf("OutputBlue", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || renderer.name.IndexOf("LED", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!signalMaterial) continue;
                    renderer.GetPropertyBlock(propertyBlock, materialIndex);
                    propertyBlock.SetColor(EmissionColorId, emission);
                    renderer.SetPropertyBlock(propertyBlock, materialIndex);
                    matchedMaterials++;
                }
            }

            if (renderers.Length > 0 && matchedMaterials == 0)
                Debug.LogWarning("Output LED has no emissive signal material to update.", this);
        }
    }
}
