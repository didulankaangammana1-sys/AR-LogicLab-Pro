using System;

namespace ARLogicLab.Core
{
    [Serializable]
    public sealed class TruthTableRow
    {
        private readonly bool[] inputs;

        public int InputCount
        {
            get { return inputs.Length; }
        }

        public bool Output { get; private set; }

        public TruthTableRow(bool[] rowInputs, bool output)
        {
            if (rowInputs == null)
                throw new ArgumentNullException("rowInputs");

            inputs = (bool[])rowInputs.Clone();
            Output = output;
        }

        public bool GetInput(int index)
        {
            return inputs[index];
        }

        public bool[] CopyInputs()
        {
            return (bool[])inputs.Clone();
        }
    }
}
