using System;
using UnityEngine;
using UnityEngine.Events;

namespace ARLogicLab.Core
{
    [DisallowMultipleComponent]
    public sealed class LogicGateBehaviour : MonoBehaviour
    {
        [SerializeField] private LogicGateType gateType = LogicGateType.AND;
        [SerializeField] private bool[] inputStates = new bool[2];
        [SerializeField] private UnityEvent<bool> onOutputChanged = new UnityEvent<bool>();

        private bool output;
        private event Action<bool> outputValueChanged;

        public LogicGateType GateType
        {
            get { return gateType; }
        }

        public int InputCount
        {
            get { return LogicGateEvaluator.GetRequiredInputCount(gateType); }
        }

        public bool Output
        {
            get { return output; }
        }

        public event Action<bool> OutputValueChanged
        {
            add { outputValueChanged += value; }
            remove { outputValueChanged -= value; }
        }

        private void Awake()
        {
            EnsureInputStateSize();
            Recalculate(true);
        }

        private void OnValidate()
        {
            EnsureInputStateSize();
        }

        public bool GetInput(int inputIndex)
        {
            EnsureInputStateSize();
            ValidateInputIndex(inputIndex);
            return inputStates[inputIndex];
        }

        public void SetGateType(LogicGateType newGateType)
        {
            LogicGateEvaluator.GetRequiredInputCount(newGateType);
            gateType = newGateType;
            EnsureInputStateSize();
            Recalculate(true);
        }

        public void SetInput(int inputIndex, bool value)
        {
            EnsureInputStateSize();
            ValidateInputIndex(inputIndex);
            if (inputStates[inputIndex] == value)
                return;

            inputStates[inputIndex] = value;
            Recalculate(false);
        }

        public void SetInputA(bool value)
        {
            SetInput(0, value);
        }

        public void SetInputB(bool value)
        {
            SetInput(1, value);
        }

        public void ResetInputs()
        {
            EnsureInputStateSize();
            for (int i = 0; i < inputStates.Length; i++)
                inputStates[i] = false;
            Recalculate(true);
        }

        private void Recalculate(bool notifyEvenIfUnchanged)
        {
            bool nextOutput = LogicGateEvaluator.Evaluate(gateType, inputStates);
            bool changed = nextOutput != output;
            output = nextOutput;

            if (!notifyEvenIfUnchanged && !changed)
                return;

            if (onOutputChanged == null)
                onOutputChanged = new UnityEvent<bool>();
            onOutputChanged.Invoke(output);
            Action<bool> handlers = outputValueChanged;
            if (handlers != null)
                handlers(output);
        }

        private void EnsureInputStateSize()
        {
            int requiredCount = LogicGateEvaluator.GetRequiredInputCount(gateType);
            if (inputStates == null)
                inputStates = new bool[requiredCount];
            else if (inputStates.Length != requiredCount)
                Array.Resize(ref inputStates, requiredCount);
        }

        private void ValidateInputIndex(int inputIndex)
        {
            if (inputIndex < 0 || inputIndex >= inputStates.Length)
            {
                throw new ArgumentOutOfRangeException(
                    "inputIndex",
                    inputIndex,
                    gateType + " has " + inputStates.Length + " input(s).");
            }
        }
    }
}
