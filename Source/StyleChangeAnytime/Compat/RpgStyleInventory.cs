using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace StyleChangeAnytime.Compat;

public static class RpgStyleInventory
{
    private const string PatchCategory = "RPG Style Inventory";
    private static readonly bool CanPatch;

    public static bool IsPatched { get; private set; } = false;

    static RpgStyleInventory() => CanPatch = AddOptionToWornItem.TargetMethod() != null;

    public static void OnSettingChanged(bool enabled)
    {
        if (enabled)
            Patch();
        else
            Unpatch();
    }

    public static void Patch()
    {
        if (!CanPatch)
            return;

        try
        {
            StyleChangeAnytimeMod.Harmony.PatchCategory(Assembly.GetExecutingAssembly(), PatchCategory);
            IsPatched = true;
        }
        catch (Exception e)
        {
            Log.Error($"[{StyleChangeAnytimeMod.ModName}] - encountered an error trying to patch RPG Style Inventory:\n{e}");
            IsPatched = false;
        }
    }

    public static void Unpatch()
    {
        if (!CanPatch || !IsPatched)
            return;

        try
        {
            StyleChangeAnytimeMod.Harmony.UnpatchCategory(Assembly.GetExecutingAssembly(), PatchCategory);
            IsPatched = false;
        }
        catch (Exception e)
        {
            Log.Error($"[{StyleChangeAnytimeMod.ModName}] - encountered an error trying to unpatch RPG Style Inventory:\n{e}");
        }
    }

    [HarmonyPatch]
    [HarmonyPatchCategory(PatchCategory)]
    private static class AddOptionToWornItem
    {
        private static bool Prepare(MethodBase baseMethod) => baseMethod != null || TargetMethod() != null;

        internal static MethodBase TargetMethod() => AccessTools.DeclaredMethod("Sandy_Detailed_RPG_GearTab:PopupMenu");

        private static void Postfix(List<FloatMenuOption> __result, Pawn __0, Thing __1)
        {
            if (__result == null || __0 == null || __1 == null)
                return;

            // Check the pawn's faction here, since apparel and weapons don't have one for the sync method to check.
            if (__0.Faction != Faction.OfPlayer && !AddOptionToThings.CanIgnoreFaction)
                return;

            if (__1 is not ThingWithComps thing)
                return;

            if (!StyleUtilities.ShouldShow(thing))
                return;

            var relevantStyles = StyleUtilities.FilterCategories(thing.def.RelevantStyleCategories);
            if (!StyleUtilities.CanBeStyled(thing.def, relevantStyles))
                return;

            __result.Add(new FloatMenuOption(
                "StyleChangeAnytimeChangeAppearance".Translate(),
                () => AddOptionToThings.DisplayMenuFor(thing, relevantStyles, true),
                AddOptionToThings.ChangeStyleTex.Texture,
                Color.white));
        }
    }
}