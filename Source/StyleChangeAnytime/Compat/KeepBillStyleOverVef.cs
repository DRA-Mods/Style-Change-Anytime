using System.Reflection;
using HarmonyLib;
using Verse;

namespace StyleChangeAnytime.Compat;

// VEF can replace the style of things crafted by the player with a random one, and clears the graphic index when it does.
// Prevent that if the player picked a specific style for the bill, as it would replace their choice.
// VEF's patch only receives the product, so it can't tell which bill it's for. KeepBillStyle checks that before it runs.
[HarmonyPatch]
internal static class KeepBillStyleOverVef
{
    private const string VefPatchMethod = "VEF.Things.GenRecipe_PostProcessProduct_Patch:Postfix";

    private static bool Prepare(MethodBase original)
    {
        if (original != null)
            return true;
        if (!VanillaExpandedFramework.IsActive)
            return false;
        if (TargetMethod() != null)
            return true;

        Log.Warning($"[{StyleChangeAnytimeMod.ModName}] - could not find {VefPatchMethod}, Vanilla Expanded Framework's player crafted styles may replace the styles picked for bills.");
        return false;
    }

    private static MethodBase TargetMethod() => AccessTools.DeclaredMethod(VefPatchMethod);

    private static bool Prefix() => !KeepBillStyle.BillHasSpecificStyle;
}
