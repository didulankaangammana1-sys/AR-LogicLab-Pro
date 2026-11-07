using System;
using UnityEngine;

namespace ARLogicLab.Circuit
{
    [DisallowMultipleComponent]
    public sealed class CircuitInputSwitch : MonoBehaviour
    {
        [SerializeField] private bool initialValue;
        private bool value;
        public bool Value { get { return value; } }
        public event Action<bool> ValueChanged;

        private void Awake() { value = initialValue; }
        public void Toggle() { SetValue(!value); }

        public void SetValue(bool newValue)
        {
            if (value == newValue) return;
            value = newValue;
            Action<bool> handlers = ValueChanged;
            if (handlers != null) handlers(value);
        }
    }
}
