using System;
using UnityEngine;
using UnityEngine.Events;

namespace ARLogicLab.Core
{
    [DisallowMultipleComponent]
    public sealed class HalfAdderBehaviour : MonoBehaviour
    {
        [SerializeField] private bool inputA;
        [SerializeField] private bool inputB;
        [SerializeField] private UnityEvent<bool> onSumChanged = new UnityEvent<bool>();
        [SerializeField] private UnityEvent<bool> onCarryChanged = new UnityEvent<bool>();

        private bool sum;
        private bool carry;
        private event Action<bool> sumValueChanged;
        private event Action<bool> carryValueChanged;

        public bool Sum
        {
            get { return sum; }
        }

        public bool Carry
        {
            get { return carry; }
        }

        public event Action<bool> SumValueChanged
        {
            add { sumValueChanged += value; }
            remove { sumValueChanged -= value; }
        }

        public event Action<bool> CarryValueChanged
        {
            add { carryValueChanged += value; }
            remove { carryValueChanged -= value; }
        }

        private void Awake()
        {
            Recalculate(true);
        }

        private void OnValidate()
        {
            if (onSumChanged == null)
                onSumChanged = new UnityEvent<bool>();
            if (onCarryChanged == null)
                onCarryChanged = new UnityEvent<bool>();
        }

        public void SetInputs(bool valueA, bool valueB)
        {
            bool changed = inputA != valueA || inputB != valueB;
            inputA = valueA;
            inputB = valueB;
            if (changed)
                Recalculate(false);
        }

        public void SetInputA(bool value)
        {
            if (inputA == value)
                return;
            inputA = value;
            Recalculate(false);
        }

        public void SetInputB(bool value)
        {
            if (inputB == value)
                return;
            inputB = value;
            Recalculate(false);
        }

        public void ResetInputs()
        {
            inputA = false;
            inputB = false;
            Recalculate(true);
        }

        private void Recalculate(bool notifyEvenIfUnchanged)
        {
            bool oldSum = sum;
            bool oldCarry = carry;
            HalfAdderEvaluator.Evaluate(inputA, inputB, out sum, out carry);

            if (onSumChanged == null)
                onSumChanged = new UnityEvent<bool>();
            if (onCarryChanged == null)
                onCarryChanged = new UnityEvent<bool>();

            if (notifyEvenIfUnchanged || oldSum != sum)
            {
                onSumChanged.Invoke(sum);
                Action<bool> handlers = sumValueChanged;
                if (handlers != null)
                    handlers(sum);
            }

            if (notifyEvenIfUnchanged || oldCarry != carry)
            {
                onCarryChanged.Invoke(carry);
                Action<bool> handlers = carryValueChanged;
                if (handlers != null)
                    handlers(carry);
            }
        }
    }
}
