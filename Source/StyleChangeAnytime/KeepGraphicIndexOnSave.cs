using HarmonyLib;
using Verse;

namespace StyleChangeAnytime;

// Save compression only stores the def and position of a thing (chunks and natural rocks in vanilla), so a picked graphic variant would
// be lost after loading. Save such things in full instead, the same way vanilla does with damaged ones.
// Don't change saveCompressible of the defs instead. Vanilla discards compressed things if their def isn't compressible when loading,
// so every undamaged chunk would disappear from existing saves.
[HarmonyPatch(typeof(CompressibilityDeciderUtility), nameof(CompressibilityDeciderUtility.IsSaveCompressible))]
internal static class KeepGraphicIndexOnSave
{
    // Multiplayer's postfix replaces the result to use its own compression, which doesn't store the graphic index either. Run after it.
    [HarmonyPriority(Priority.Last)]
    private static void Postfix(Thing t, ref bool __result)
    {
        if (t.overrideGraphicIndex != null)
            __result = false;
    }
}
