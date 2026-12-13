using HarmonyLib;
using RimWorld;

namespace StyleChangeAnytime;

// Vanilla copies the bill's style, but not graphicIndexOverride. The variant picked for a bill would be lost when copying and pasting it.
[HarmonyPatch(typeof(Bill), nameof(Bill.Clone))]
internal static class KeepBillGraphicIndexOnCopy
{
    private static void Postfix(Bill __instance, Bill __result) => __result.graphicIndexOverride = __instance.graphicIndexOverride;
}
