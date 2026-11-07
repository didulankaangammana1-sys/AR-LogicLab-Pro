using UnityEngine;

namespace ARLogicLab.Circuit
{
    [DisallowMultipleComponent]
    public sealed class CircuitSignalRelay : MonoBehaviour
    {
        public bool Value { get; private set; }
        public void SetValue(bool value) { Value = value; }
    }
}
