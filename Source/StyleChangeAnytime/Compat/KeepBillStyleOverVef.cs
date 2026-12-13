using System;
using System.Reflection;
using HarmonyLib;
using Multiplayer.API;
using Verse;

namespace StyleChangeAnytime.Compat;

// VEF can replace the style of things crafted by the player with a random one, and clears the graphic index when it does.
// Prevent that if the player picked a specific style for the bill, as it would replace their choice.
// VEF's patch only receives the product, so it can't tell which bill it's for. KeepBillStyle checks that before it runs.
public static class KeepBillStyleOverVef
{
    private const string PatchCategory = "Vanilla Expanded Framework";
    private const string VefPatchMethod = "VEF.Things.GenRecipe_PostProcessProduct_Patch:Postfix";
    private static readonly bool CanPatch;

    public static bool IsPatched { get; private set; } = false;

    // The patch affects the game state while ticking, and players can have different settings in Multiplayer.
    // If Multiplayer is active (even outside of a session), always apply the patch and never remove it, so it's the same for everyone.
    public static bool IsAlwaysPatched => MP.enabled;

    static KeepBillStyleOverVef()
    {
        if (!VanillaExpandedFramework.IsActive)
            return;

        CanPatch = SkipVefPatch.TargetMethod() != null;
        if (!CanPatch)
            Log.Warning($"[{StyleChangeAnytimeMod.ModName}] - could not find {VefPatchMethod}, Vanilla Expanded Framework's player crafted styles may replace the styles picked for bills.");
    }

    public static void OnSettingChanged(bool enabled)
    {
        // The patch was already applied on startup, so the setting only affects the menus.
        if (IsAlwaysPatched)
            return;

        if (enabled)
            Patch();
        else
            Unpatch();
    }

    public static void Patch()
    {
        if (!CanPatch || IsPatched)
            return;

        try
        {
            StyleChangeAnytimeMod.Harmony.PatchCategory(Assembly.GetExecutingAssembly(), PatchCategory);
            IsPatched = true;
        }
        catch (Exception e)
        {
            Log.Error($"[{StyleChangeAnytimeMod.ModName}] - encountered an error trying to patch Vanilla Expanded Framework:\n{e}");
        }
    }

    public static void Unpatch()
    {
        if (!CanPatch || !IsPatched || IsAlwaysPatched)
            return;

        try
        {
            StyleChangeAnytimeMod.Harmony.UnpatchCategory(Assembly.GetExecutingAssembly(), PatchCategory);
            IsPatched = false;
        }
        catch (Exception e)
        {
            Log.Error($"[{StyleChangeAnytimeMod.ModName}] - encountered an error trying to unpatch Vanilla Expanded Framework:\n{e}");
        }
    }

    [HarmonyPatch]
    [HarmonyPatchCategory(PatchCategory)]
    private static class SkipVefPatch
    {
        internal static MethodBase TargetMethod() => AccessTools.DeclaredMethod(VefPatchMethod);

        private static bool Prefix() => !KeepBillStyle.BillHasSpecificStyle;
    }
}
