using HarmonyLib;
using RimWorld;
using Verse;

namespace StyleChangeAnytime;

[HarmonyPatch(typeof(Blueprint_Build), nameof(Blueprint_Build.GetGizmos), MethodType.Enumerator)]
internal static class RemoveVanillaGizmo
{
    // Only remove classic mode check if ideology is active, no point otherwise.
    private static bool Prepare() => ModsConfig.IdeologyActive;

    // Disable vanilla gizmo, we don't want both our and vanilla gizmo on at the same time.
    [HarmonyPostfix]
    [HarmonyInfix(typeof(IdeoManager), nameof(IdeoManager.classicMode), InnerTargetKind.FieldRead)]
    private static void PostClassicModeCall(ref bool __result) => __result = false;
}