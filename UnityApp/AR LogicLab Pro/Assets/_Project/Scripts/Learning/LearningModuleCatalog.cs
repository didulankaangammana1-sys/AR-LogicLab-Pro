using System;
using ARLogicLab.Core;

namespace ARLogicLab.Learning
{
    public enum LearningModuleId
    {
        BinaryBasics,
        BasicGates,
        UniversalGates,
        ExclusiveGates,
        HalfAdder
    }

    public sealed class LearningModuleInfo
    {
        public readonly LearningModuleId Id;
        public readonly string Title;
        public readonly string Subtitle;
        public readonly string Objective;
        public readonly string[] PageTitles;
        public readonly string[] PageBodies;
        public readonly LogicGateType[] PracticeGates;
        public readonly string PracticePrompt;

        public LearningModuleInfo(
            LearningModuleId id,
            string title,
            string subtitle,
            string objective,
            string[] pageTitles,
            string[] pageBodies,
            LogicGateType[] practiceGates,
            string practicePrompt)
        {
            Id = id;
            Title = title;
            Subtitle = subtitle;
            Objective = objective;
            PageTitles = pageTitles;
            PageBodies = pageBodies;
            PracticeGates = practiceGates;
            PracticePrompt = practicePrompt;
        }
    }

    public static class LearningModuleCatalog
    {
        private static readonly LearningModuleInfo[] Modules =
        {
            new LearningModuleInfo(
                LearningModuleId.BinaryBasics,
                "01  Digital Logic and Binary",
                "Learn how circuits represent information with 0 and 1.",
                "Recognize digital signals and read a two-bit binary number.",
                new[] { "Two digital states", "Read two bits", "Truth tables" },
                new[]
                {
                    "A digital input has two useful states: 0 (OFF/LOW) and 1 (ON/HIGH). A switch in this app represents one such input.",
                    "For two bits, A is the 2s place and B is the 1s place. Add their place values: 00 = 0, 01 = 1, 10 = 2, and 11 = 3.",
                    "A truth table lists every possible input combination and the output for each one. Two inputs have four combinations: 00, 01, 10, and 11."
                },
                new LogicGateType[0],
                "Toggle A and B. A is worth 2; B is worth 1. The explorer shows the binary digits and their decimal value."),

            new LearningModuleInfo(
                LearningModuleId.BasicGates,
                "02  AND, OR, and NOT",
                "Combine inputs or invert a single input.",
                "Predict the output of the three basic logic gates.",
                new[] { "AND needs both", "OR needs either", "NOT flips" },
                new[]
                {
                    "AND outputs 1 only when A and B are both 1. Its Boolean expression is Y = A AND B.",
                    "OR outputs 1 when at least one input is 1. It outputs 0 only for A=0 and B=0. Its expression is Y = A OR B.",
                    "NOT uses one input and reverses it: input 0 becomes output 1, and input 1 becomes output 0. Its expression is Y = NOT A."
                },
                new[] { LogicGateType.AND, LogicGateType.OR, LogicGateType.NOT },
                "Choose AND, OR, or NOT, then toggle the inputs and compare the output with the gate rule."),

            new LearningModuleInfo(
                LearningModuleId.UniversalGates,
                "03  NAND and NOR",
                "Build inverted AND and OR functions.",
                "Explain how NAND and NOR relate to AND and OR.",
                new[] { "NAND is inverted AND", "NOR is inverted OR", "Universal building blocks" },
                new[]
                {
                    "NAND means NOT-AND. First calculate A AND B, then invert the result. NAND is 0 only when both inputs are 1.",
                    "NOR means NOT-OR. First calculate A OR B, then invert the result. NOR is 1 only when both inputs are 0.",
                    "NAND gates alone can be combined to create any basic logic function. NOR gates can also be used this way, so both are called universal gates."
                },
                new[] { LogicGateType.NAND, LogicGateType.NOR },
                "Choose NAND or NOR. Change A and B to see the inverted output."),

            new LearningModuleInfo(
                LearningModuleId.ExclusiveGates,
                "04  XOR and XNOR",
                "Check whether two inputs are different or the same.",
                "Use input equality to predict XOR and XNOR outputs.",
                new[] { "XOR checks difference", "XNOR checks equality", "A parity example" },
                new[]
                {
                    "XOR outputs 1 when the inputs are different (01 or 10). When the inputs match (00 or 11), XOR outputs 0.",
                    "XNOR is the inverse of XOR. It outputs 1 when both inputs are the same and 0 when they are different.",
                    "XOR is useful for checking odd parity. For two inputs, the output is 1 when an odd number of inputs are 1. XNOR checks even parity."
                },
                new[] { LogicGateType.XOR, LogicGateType.XNOR },
                "Choose XOR or XNOR, then try equal and different input pairs."),

            new LearningModuleInfo(
                LearningModuleId.HalfAdder,
                "05  Half Adder",
                "Add two single binary digits and read both result bits.",
                "Explain the SUM and CARRY outputs for A + B.",
                new[] { "Add two bits", "Read SUM and CARRY", "Why it is half" },
                new[]
                {
                    "A half adder adds two one-bit inputs, A and B. It has two outputs because the result can need two binary digits.",
                    "SUM = A XOR B. CARRY = A AND B. For 1 + 1, SUM is 0 and CARRY is 1, so the two-bit result is 10 in binary.",
                    "A half adder does not accept a carry from an earlier column. A full adder adds that extra carry input, which is why this circuit is called a half adder."
                },
                new LogicGateType[0],
                "Toggle A and B. Read the SUM as the low bit and CARRY as the high bit." )
        };

        public static LearningModuleInfo[] GetAll()
        {
            return (LearningModuleInfo[])Modules.Clone();
        }

        public static int Count { get { return Modules.Length; } }

        public static LearningModuleInfo Get(LearningModuleId id)
        {
            for (int i = 0; i < Modules.Length; i++)
                if (Modules[i].Id == id) return Modules[i];
            throw new ArgumentOutOfRangeException("id", id, "Unknown learning module.");
        }
    }

    public sealed class LearningPracticeResult
    {
        public readonly string PrimaryLabel;
        public readonly string PrimaryValue;
        public readonly string SecondaryLabel;
        public readonly string SecondaryValue;
        public readonly string Explanation;

        public LearningPracticeResult(string primaryLabel, string primaryValue, string secondaryLabel, string secondaryValue, string explanation)
        {
            PrimaryLabel = primaryLabel;
            PrimaryValue = primaryValue;
            SecondaryLabel = secondaryLabel;
            SecondaryValue = secondaryValue;
            Explanation = explanation;
        }
    }

    public static class LearningModuleEvaluator
    {
        public static LearningPracticeResult Evaluate(LearningModuleInfo module, int gateIndex, bool inputA, bool inputB)
        {
            if (module == null) throw new ArgumentNullException("module");

            if (module.Id == LearningModuleId.BinaryBasics)
            {
                int value = (inputA ? 2 : 0) + (inputB ? 1 : 0);
                string bits = (inputA ? "1" : "0") + (inputB ? "1" : "0");
                return new LearningPracticeResult("Binary AB", bits, "Decimal", value.ToString(), "A contributes 2 and B contributes 1.");
            }

            if (module.Id == LearningModuleId.HalfAdder)
            {
                bool sum;
                bool carry;
                HalfAdderEvaluator.Evaluate(inputA, inputB, out sum, out carry);
                return new LearningPracticeResult("SUM", sum ? "1" : "0", "CARRY", carry ? "1" : "0", "The two-bit result is CARRY followed by SUM.");
            }

            if (module.PracticeGates == null || module.PracticeGates.Length == 0)
                throw new InvalidOperationException("This learning module has no practice gates.");

            int safeIndex = Math.Max(0, Math.Min(gateIndex, module.PracticeGates.Length - 1));
            LogicGateType gateType = module.PracticeGates[safeIndex];
            bool output = gateType == LogicGateType.NOT
                ? LogicGateEvaluator.Evaluate(gateType, inputA)
                : LogicGateEvaluator.Evaluate(gateType, inputA, inputB);
            return new LearningPracticeResult(gateType.ToString() + " output", output ? "1" : "0", "", "", "The output follows the selected gate rule.");
        }
    }
}