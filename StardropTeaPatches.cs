using System.Reflection.Emit;
using HarmonyLib;
using StardewValley;

namespace CookableStardropTea;

[HarmonyPatch]
public class StardropTeaPatches
{

    private const string StardropTeaQualifiedId = "(O)StardropTea";

    private const string Recipe = "WhyBother11.CookableStardropTea_StardropTea";
    private const string ExpectedByGameRecipe = "Stardrop Tea";

    private static string? _ctorOrigName = null;
    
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

    [HarmonyPatch(typeof(CraftingRecipe), MethodType.Constructor, typeof(string), typeof(bool))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> CraftingRecipe_Ctor_Transpiler(
        IEnumerable<CodeInstruction> instructions)
    {
        try
        {
            var matcher = new CodeMatcher(instructions);
            matcher.Start().Insert(
                new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(StardropTeaPatches), nameof(StoreOriginalName)))
            );
            matcher.MatchStartForward(
                new CodeMatch(OpCodes.Ldloc_0),
                new CodeMatch(i => i.opcode == OpCodes.Ldc_I4_S && i.MatchByIndex(47)),
                new CodeMatch(OpCodes.Ldc_I4_0),
                new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(char), nameof(string.Split),
                    new [] { typeof(string), typeof(StringSplitOptions) })),
                new CodeMatch(OpCodes.Stloc_2)
            );
            var labels = matcher.Instruction.ExtractLabels();
            matcher.Insert(
                new CodeInstruction(OpCodes.Ldarg_0).WithLabels(labels),
                new CodeInstruction(OpCodes.Ldflda, AccessTools.Field(typeof(CraftingRecipe), nameof(CraftingRecipe.name))),
                new CodeInstruction(OpCodes.Ldloca, 0),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(StardropTeaPatches), nameof(FixTorchRecipe)))
            );
            return matcher.Instructions();
        }
        catch (Exception e)
        {
            Log.Error("Failed to inject instructions to fix torch recipe in collections menu.", e);
            return instructions;
        }
    }

    private static void StoreOriginalName(string name)
    {
        if (name == ExpectedByGameRecipe) 
            _ctorOrigName = name;
    }

    private static void FixTorchRecipe(ref string craftingRecipeNameField, ref string text)
    {
        if (_ctorOrigName is null) return;
        if (craftingRecipeNameField is not "Torch") return;
        craftingRecipeNameField = Recipe;
        text = CraftingRecipe.cookingRecipes[Recipe];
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
