using HarmonyLib;
using RimWorld;
using Verse;

namespace StyleChangeAnytime;

// If the player picked a specific style for the bill, don't let random styles or the crafter's ideology style replace it.
// Vanilla only applies those over the basic style, since it can't tell if it was picked or if nothing was.
[HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.PostProcessProduct))]
internal static class KeepBillStyle
{
    // Set each time a crafted thing is processed, before any other code can use it. Also used by KeepBillStyleOverVef.
    internal static bool BillHasSpecificStyle { get; private set; }

    private static void Prefix(Thing product, RecipeDef recipeDef, Pawn worker, Precept_ThingStyle precept)
    {
        BillHasSpecificStyle = worker?.CurJob?.bill is { globalStyle: false } bill && bill.recipe == recipeDef;

        // The thing may have already received a random style when it was created. The picked style (if any) is applied after this.
        if (BillHasSpecificStyle && precept == null)
            product.StyleDef = null;
    }

    // Vanilla starts with the style of the crafter's ideology, and only replaces it if the bill has a style.
    // Leave things made for a precept alone, as vanilla ignores the bill's style for those.
    [HarmonyPrefix]
    [HarmonyInfix(typeof(Ideo), nameof(Ideo.GetStyleFor))]
    private static bool PreCrafterIdeoStyle(ref ThingStyleDef __result, [HarmonyOuter] Precept_ThingStyle precept)
    {
        if (!BillHasSpecificStyle || precept != null)
            return true;

        __result = null;
        return false;
    }

    // The only random chance in this method is the one for applying a random style.
    [HarmonyPrefix]
    [HarmonyInfix(typeof(Rand), nameof(Rand.Chance))]
    private static bool PreRandomStyleChance(ref bool __result)
    {
        if (!BillHasSpecificStyle)
            return true;

        __result = false;
        return false;
    }
}
