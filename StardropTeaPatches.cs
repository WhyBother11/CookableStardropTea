using System.Reflection.Emit;
using HarmonyLib;
using StardewValley;

namespace CookableStardropTea;

[HarmonyPatch]
public class StardropTeaPatches
{

    private const string StardropTeaQualifiedId = "(O)StardropTea";
    
    [HarmonyPatch(typeof(NPC), nameof(NPC.receiveGift))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> NPC_receiveGift_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        try
        {
            var matcher = new CodeMatcher(instructions);
            matcher.MatchStartForward(
                new CodeMatch(OpCodes.Ldloc_1),
                new CodeMatch(OpCodes.Switch)
            ).ThrowIfNotMatch("Cannot find instructions for switching farmer's giftTasteForThisItem.");
            matcher.MatchStartForward(
                new CodeMatch(OpCodes.Ldc_I4, 750),
                new CodeMatch(OpCodes.Ldc_R4, 250f)
            ).ThrowIfNotMatch("Cannot find vanilla values for stardrop tea (did some other mod change them?)");
            matcher.MatchStartForward(
                new CodeMatch(OpCodes.Ldarg_0),
                new CodeMatch(OpCodes.Callvirt,
                    AccessTools.Method(typeof(Farmer), nameof(Farmer.changeFriendship)))
            ).ThrowIfNotMatch("Cannot find instructions for changing NPC's friendship with player.");
            matcher.InsertAndAdvance(
                new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Ldarg_S, 4),
                new CodeInstruction(OpCodes.Ldloc_0),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(StardropTeaPatches), nameof(OverrideFriendshipPoints)))
            );
            return matcher.Instructions();
        } catch(Exception e)
        {
            Log.Error("Failed to inject gifting patch.", e);
            return instructions;
        }
    }

    private static int OverrideFriendshipPoints(int amount, SObject obj, float friendshipChangeMultiplier, float mult)
    {
        if (obj.QualifiedItemId is not StardropTeaQualifiedId)
        {
            Log.Trace($"Received gift {obj.QualifiedItemId} while expecting stardrop tea, exited scenario.");
            return amount;
        }
        var overriden = (int)(250 * friendshipChangeMultiplier * mult);
        return Config.MaxStardropTeaFriendship >= 0
            ? Math.Min(Config.MaxStardropTeaFriendship, overriden) : overriden;
    } 
}
