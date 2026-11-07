using System;
using ARLogicLab.Learning;

namespace ARLogicLab.Quiz
{
    public sealed class QuizQuestionInfo
    {
        public readonly LearningModuleId ModuleId;
        public readonly string Prompt;
        public readonly string[] Answers;
        public readonly int CorrectAnswerIndex;
        public readonly string Explanation;

        public QuizQuestionInfo(LearningModuleId moduleId, string prompt, string[] answers, int correctAnswerIndex, string explanation)
        {
            ModuleId = moduleId;
            Prompt = prompt;
            Answers = answers;
            CorrectAnswerIndex = correctAnswerIndex;
            Explanation = explanation;
        }
    }

    public static class QuizQuestionCatalog
    {
        private static readonly QuizQuestionInfo[] Questions =
        {
            new QuizQuestionInfo(LearningModuleId.BinaryBasics, "If A = 1 and B = 0, what decimal value does binary AB represent?",
                new[] { "1", "2", "3", "0" }, 1, "A is the 2s place, so 10 in binary is decimal 2."),
            new QuizQuestionInfo(LearningModuleId.BinaryBasics, "Which two-bit binary number represents decimal 3?",
                new[] { "00", "01", "10", "11" }, 3, "11 means 2 + 1, which equals 3."),
            new QuizQuestionInfo(LearningModuleId.BinaryBasics, "How many input combinations are there for two binary inputs?",
                new[] { "2", "3", "4", "8" }, 2, "Two inputs have four combinations: 00, 01, 10, and 11."),

            new QuizQuestionInfo(LearningModuleId.BasicGates, "When does an AND gate output 1?",
                new[] { "When both inputs are 1", "When either input is 1", "Only when A is 0", "When inputs are different" }, 0,
                "AND outputs 1 only when both inputs are 1."),
            new QuizQuestionInfo(LearningModuleId.BasicGates, "When does an OR gate output 0?",
                new[] { "When both inputs are 1", "When A is 1 and B is 0", "When both inputs are 0", "When inputs are different" }, 2,
                "OR outputs 0 only for A = 0 and B = 0."),
            new QuizQuestionInfo(LearningModuleId.BasicGates, "What is the output of NOT when its input is 0?",
                new[] { "0", "1", "Both 0 and 1", "There is no output" }, 1,
                "NOT reverses its input, so 0 becomes 1."),

            new QuizQuestionInfo(LearningModuleId.UniversalGates, "When does a NAND gate output 0?",
                new[] { "Only when both inputs are 1", "Only when both inputs are 0", "Whenever either input is 0", "Whenever inputs differ" }, 0,
                "NAND is inverted AND, so it is 0 only when both inputs are 1."),
            new QuizQuestionInfo(LearningModuleId.UniversalGates, "When does a NOR gate output 1?",
                new[] { "When both inputs are 1", "When inputs differ", "Only when both inputs are 0", "Whenever either input is 1" }, 2,
                "NOR is inverted OR, so it is 1 only when both inputs are 0."),
            new QuizQuestionInfo(LearningModuleId.UniversalGates, "Why are NAND and NOR called universal gates?",
                new[] { "They have three outputs", "Either type alone can build any basic logic function", "They only work with 0 inputs", "They store binary data" }, 1,
                "A circuit made from only NAND gates, or only NOR gates, can implement any basic logic function."),

            new QuizQuestionInfo(LearningModuleId.ExclusiveGates, "When does XOR output 1?",
                new[] { "When both inputs are 0", "When both inputs are 1", "When the inputs are different", "When the inputs are the same" }, 2,
                "XOR outputs 1 for 01 and 10, where the inputs differ."),
            new QuizQuestionInfo(LearningModuleId.ExclusiveGates, "When does XNOR output 1?",
                new[] { "When the inputs are the same", "When the inputs are different", "Only when A is 1", "Only when B is 1" }, 0,
                "XNOR is 1 when both inputs match: 00 or 11."),
            new QuizQuestionInfo(LearningModuleId.ExclusiveGates, "For two inputs, when does XOR produce an odd-parity result of 1?",
                new[] { "When zero inputs are 1", "When one input is 1", "When both inputs are 1", "For every input pair" }, 1,
                "With two inputs, XOR is 1 when exactly one input is 1."),

            new QuizQuestionInfo(LearningModuleId.HalfAdder, "Which gates calculate a half-adder's SUM and CARRY?",
                new[] { "SUM = AND, CARRY = XOR", "SUM = OR, CARRY = NOT", "SUM = XOR, CARRY = AND", "SUM = NOR, CARRY = NAND" }, 2,
                "A half adder calculates SUM with XOR and CARRY with AND."),
            new QuizQuestionInfo(LearningModuleId.HalfAdder, "What are the SUM and CARRY for 1 + 1?",
                new[] { "SUM = 1, CARRY = 1", "SUM = 0, CARRY = 1", "SUM = 1, CARRY = 0", "SUM = 0, CARRY = 0" }, 1,
                "1 + 1 is binary 10: SUM is the low bit 0 and CARRY is the high bit 1."),
            new QuizQuestionInfo(LearningModuleId.HalfAdder, "What extra input does a full adder accept that a half adder does not?",
                new[] { "A clock input", "A reset input", "A previous-column carry input", "A third output" }, 2,
                "A full adder also accepts the carry from the previous binary column.")
        };

        public static int Count { get { return Questions.Length; } }

        public static QuizQuestionInfo[] GetAll()
        {
            return (QuizQuestionInfo[])Questions.Clone();
        }
    }
}