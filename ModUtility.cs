using System.Reflection.Emit;
using HarmonyLib;

namespace CookableStardropTea;

public static class ModUtility
{
    public static bool MatchByIndex(this CodeInstruction codeInstruction, int index)
    {
        if (codeInstruction.operand is int idx) return idx == index;
        if (codeInstruction.operand is byte bIdx) return bIdx == (byte) index;
        if (codeInstruction.operand is sbyte sbIdx) return sbIdx == (sbyte) index;
        if (codeInstruction.operand is LocalBuilder lb) return lb.LocalIndex == index;
        throw new ArgumentException($"Operand {codeInstruction.operand.GetType()} is not supported");
    }
}
