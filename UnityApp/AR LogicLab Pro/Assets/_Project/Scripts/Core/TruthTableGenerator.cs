using System.Collections.Generic;

namespace ARLogicLab.Core
{
    public static class TruthTableGenerator
    {
        public static List<TruthTableRow> Generate(LogicGateType gateType)
        {
            int inputCount = LogicGateEvaluator.GetRequiredInputCount(gateType);
            int rowCount = 1 << inputCount;
            List<TruthTableRow> rows = new List<TruthTableRow>(rowCount);

            for (int rowIndex = 0; rowIndex < rowCount; rowIndex++)
            {
                bool[] inputs = new bool[inputCount];
                for (int inputIndex = 0; inputIndex < inputCount; inputIndex++)
                {
                    int bitPosition = inputCount - inputIndex - 1;
                    inputs[inputIndex] = ((rowIndex >> bitPosition) & 1) == 1;
                }

                bool output = LogicGateEvaluator.Evaluate(gateType, inputs);
                rows.Add(new TruthTableRow(inputs, output));
            }

            return rows;
        }

        public static List<HalfAdderTruthTableRow> GenerateHalfAdder()
        {
            List<HalfAdderTruthTableRow> rows = new List<HalfAdderTruthTableRow>(4);
            for (int rowIndex = 0; rowIndex < 4; rowIndex++)
            {
                bool inputA = ((rowIndex >> 1) & 1) == 1;
                bool inputB = (rowIndex & 1) == 1;
                bool sum;
                bool carry;
                HalfAdderEvaluator.Evaluate(inputA, inputB, out sum, out carry);
                rows.Add(new HalfAdderTruthTableRow(inputA, inputB, sum, carry));
            }
            return rows;
        }
    }

    [System.Serializable]
    public sealed class HalfAdderTruthTableRow
    {
        public bool InputA { get; private set; }
        public bool InputB { get; private set; }
        public bool Sum { get; private set; }
        public bool Carry { get; private set; }

        public HalfAdderTruthTableRow(bool inputA, bool inputB, bool sum, bool carry)
        {
            InputA = inputA;
            InputB = inputB;
            Sum = sum;
            Carry = carry;
        }
    }
}
