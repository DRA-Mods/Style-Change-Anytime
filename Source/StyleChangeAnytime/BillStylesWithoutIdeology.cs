using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace StyleChangeAnytime;

// Vanilla ignores the bill's style if Ideology is inactive, but other styles (like random styles) don't require it.
// Pretend that it's active for bills with a specific style. Bills using the global style are left alone, as that one does need Ideology.
internal static class BillStylesWithoutIdeology
{
    // Apply the style to the crafted thing.
    [HarmonyPatch]
    private static class CraftedThing
    {
        private static bool Prepare(MethodBase original)
        {
            if (original != null)
                return true;
            if (ModsConfig.IdeologyActive)
                return false;
            if (TargetMethod() != null)
                return true;

            Log.Error($"[{StyleChangeAnytimeMod.ModName}] - could not find the method applying bill styles to crafted things. Styles picked for bills will be ignored.");
            return false;
        }

        // The toil's initAction lambda. Found by what it calls, since the number in its name can change between game versions.
        private static MethodBase TargetMethod()
        {
            var ideologyActiveGetter = typeof(ModsConfig).DeclaredPropertyGetter(nameof(ModsConfig.IdeologyActive));

            return typeof(Toils_Recipe).GetNestedTypes(AccessTools.all)
                .SelectMany(type => type.GetDeclaredMethods())
                .Where(method => method.Name.StartsWith($"<{nameof(Toils_Recipe.FinishRecipeAndStartStoringProduct)}>"))
                .FirstOrDefault(method => PatchProcessor.ReadMethodBody(method).Any(instruction => ideologyActiveGetter.Equals(instruction.Value)));
        }

        [HarmonyPostfix]
        [HarmonyInfix(typeof(ModsConfig), nameof(ModsConfig.IdeologyActive), InnerTargetKind.Getter)]
        private static void PostIdeologyActive(ref bool __result, [HarmonyOuter, HarmonyArgument("toil", ArgumentMode.Captured)] Toil toil)
            => __result |= !toil.actor.jobs.curJob.bill.globalStyle;
    }

    // Display the style on the icon in the bill's window.
    [HarmonyPatch(typeof(Dialog_BillConfig), nameof(Dialog_BillConfig.LateWindowOnGUI))]
    private static class BillIcon
    {
        private static bool Prepare() => !ModsConfig.IdeologyActive;

        [HarmonyPostfix]
        [HarmonyInfix(typeof(ModsConfig), nameof(ModsConfig.IdeologyActive), InnerTargetKind.Getter)]
        private static void PostIdeologyActive(ref bool __result, [HarmonyOuter] Dialog_BillConfig __instance)
            => __result |= !__instance.bill.globalStyle;
    }
}
