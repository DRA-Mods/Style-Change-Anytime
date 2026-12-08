using HarmonyLib;
using RimWorld;
using Verse;

namespace StyleChangeAnytime;

// When a blueprint with a Graphic_Random turns into a frame, vanilla sets the frame's graphic index to the blueprint's thingIDNumber,
// ignoring the blueprint's overrideGraphicIndex. The variant picked on a blueprint would be lost, so use the override when there is one.
// Blueprint_Install already copies overrideGraphicIndex in its own override, so only Blueprint_Build needs this.
[HarmonyPatch(typeof(Blueprint), nameof(Blueprint.TryReplaceWithSolidThing))]
internal static class KeepBlueprintGraphicIndex
{
    [HarmonyPostfix]
    [HarmonyInfix(typeof(Thing), nameof(Thing.thingIDNumber), InnerTargetKind.FieldRead)]
    private static void PostThingIdRead(ref int __result, Thing __instance)
    {
        if (__instance.overrideGraphicIndex is { } index)
            __result = index;
    }
}
