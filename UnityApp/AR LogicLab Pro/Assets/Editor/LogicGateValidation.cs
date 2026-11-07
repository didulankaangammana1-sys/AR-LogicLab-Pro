using System;
using System.Collections.Generic;
using ARLogicLab.Core;
using UnityEditor;
using UnityEngine;

namespace ARLogicLab.Editor
{
    public static class LogicGateValidation
    {
        [MenuItem("Tools/AR LogicLab/Validate Gate Logic and Truth Tables")]
        public static void Validate()
        {
            Dictionary<LogicGateType, bool[]> expected = new Dictionary<LogicGateType, bool[]>
            {
                { LogicGateType.AND, new bool[] { false, false, false, true } },
                { LogicGateType.OR, new bool[] { false, true, true, true } },
                { LogicGateType.NOT, new bool[] { true, false } },
                { LogicGateType.NAND, new bool[] { true, true, true, false } },
                { LogicGateType.NOR, new bool[] { true, false, false, false } },
                { LogicGateType.XOR, new bool[] { false, true, true, false } },
                { LogicGateType.XNOR, new bool[] { true, false, false, true } }
            };

            foreach (KeyValuePair<LogicGateType, bool[]> gate in expected)
                ValidateGate(gate.Key, gate.Value);

            bool[] halfAdderSums = { false, true, true, false };
            bool[] halfAdderCarries = { false, false, false, true };
            List<HalfAdderTruthTableRow> halfAdderRows = TruthTableGenerator.GenerateHalfAdder();
            if (halfAdderRows.Count != 4)
                throw new InvalidOperationException("Half-adder truth table must contain four rows.");

            for (int rowIndex = 0; rowIndex < halfAdderRows.Count; rowIndex++)
            {
                HalfAdderTruthTableRow row = halfAdderRows[rowIndex];
                bool expectedA = ((rowIndex >> 1) & 1) == 1;
                bool expectedB = (rowIndex & 1) == 1;
                if (row.InputA != expectedA || row.InputB != expectedB
                    || row.Sum != halfAdderSums[rowIndex]
                    || row.Carry != halfAdderCarries[rowIndex])
                {
                    throw new InvalidOperationException("Half-adder row " + rowIndex + " is incorrect.");
                }
            }

            Debug.Log("Logic gate validation passed: seven gate truth tables and all half-adder rows are correct.");
        }

        private static void ValidateGate(LogicGateType gateType, bool[] expectedOutputs)
        {
            List<TruthTableRow> rows = TruthTableGenerator.Generate(gateType);
            int inputCount = LogicGateEvaluator.GetRequiredInputCount(gateType);
            if (rows.Count != expectedOutputs.Length)
                throw new InvalidOperationException(gateType + " truth table has the wrong number of rows.");

            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                TruthTableRow row = rows[rowIndex];
                bool[] inputs = row.CopyInputs();
                if (row.InputCount != inputCount || row.Output != expectedOutputs[rowIndex])
                    throw new InvalidOperationException(gateType + " truth-table row " + rowIndex + " is incorrect.");
                if (LogicGateEvaluator.Evaluate(gateType, inputs) != expectedOutputs[rowIndex])
                    throw new InvalidOperationException(gateType + " evaluator output for row " + rowIndex + " is incorrect.");

                for (int inputIndex = 0; inputIndex < inputCount; inputIndex++)
                {
                    bool expectedInput = ((rowIndex >> (inputCount - inputIndex - 1)) & 1) == 1;
                    if (row.GetInput(inputIndex) != expectedInput)
                        throw new InvalidOperationException(gateType + " truth-table input order is incorrect at row " + rowIndex + ".");
                }
            }
        }
    }
}
