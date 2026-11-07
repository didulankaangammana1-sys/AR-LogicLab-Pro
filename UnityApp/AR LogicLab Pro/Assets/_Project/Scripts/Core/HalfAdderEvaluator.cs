namespace ARLogicLab.Core
{
    public static class HalfAdderEvaluator
    {
        public static void Evaluate(bool inputA, bool inputB, out bool sum, out bool carry)
        {
            sum = inputA != inputB;
            carry = inputA && inputB;
        }
    }
}
