using System;

namespace ARLogicLab.Core
{
    public static class LogicGateEvaluator
    {
        public static int GetRequiredInputCount(LogicGateType gateType)
        {
            switch (gateType)
            {
                case LogicGateType.NOT:
                    return 1;
                case LogicGateType.AND:
                case LogicGateType.OR:
                case LogicGateType.NAND:
                case LogicGateType.NOR:
                case LogicGateType.XOR:
                case LogicGateType.XNOR:
                    return 2;
                default:
                    throw new ArgumentOutOfRangeException("gateType", gateType, "Unknown logic gate type.");
            }
        }

        public static bool Evaluate(LogicGateType gateType, params bool[] inputs)
        {
            if (inputs == null)
                throw new ArgumentNullException("inputs");

            int requiredInputCount = GetRequiredInputCount(gateType);
            if (inputs.Length != requiredInputCount)
            {
                throw new ArgumentException(
                    gateType + " requires exactly " + requiredInputCount + " input(s).",
                    "inputs");
            }

            switch (gateType)
            {
                case LogicGateType.AND:
                    return inputs[0] && inputs[1];
                case LogicGateType.OR:
                    return inputs[0] || inputs[1];
                case LogicGateType.NOT:
                    return !inputs[0];
                case LogicGateType.NAND:
                    return !(inputs[0] && inputs[1]);
                case LogicGateType.NOR:
                    return !(inputs[0] || inputs[1]);
                case LogicGateType.XOR:
                    return inputs[0] != inputs[1];
                case LogicGateType.XNOR:
                    return inputs[0] == inputs[1];
                default:
                    throw new ArgumentOutOfRangeException("gateType", gateType, "Unknown logic gate type.");
            }
        }
    }
}
