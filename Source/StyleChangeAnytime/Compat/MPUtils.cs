using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using JetBrains.Annotations;
using Multiplayer.API;
using Verse;

namespace StyleChangeAnytime.Compat;

public static class MpUtils
{
    public static bool CanUseDevMode
    {
        [Pure]
        get => MP.enabled && CanUseDevModeInternal;
    }

    // Do not inline, as `MP.CanUseDevMode` may not exist if a mod was loaded before with outdated MP API.
    // If this got inlined we would end up with errors.
    private static bool CanUseDevModeInternal
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        get => MP.CanUseDevMode;
    }

    // Makes Multiplayer skip our settings when comparing them with the host's, and when replacing them with the host's.
    // This is only safe as long as no setting is used while ticking or inside of sync methods.
    // Returns false if Multiplayer isn't loaded, or if its list of ignored mods changed.
    public static bool TryIgnoreSettingsMismatch(string packageId)
    {
        var field = LoadedModManager.RunningMods
            .SelectMany(mod => mod.assemblies.loadedAssemblies)
            .FirstOrDefault(assembly => assembly.GetName().Name == "Multiplayer")
            ?.GetType("Multiplayer.Client.JoinData")
            ?.DeclaredField("ignoredConfigsModIds");

        if (field is not { IsStatic: true, IsInitOnly: false } || field.GetValue(null) is not string[] ignoredIds)
            return false;

        if (!ignoredIds.Contains(packageId))
            field.SetValue(null, ignoredIds.AddToArray(packageId));
        return true;
    }
}