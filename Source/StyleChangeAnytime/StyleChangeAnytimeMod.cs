using System.Reflection;
using HarmonyLib;
using Multiplayer.API;
using StyleChangeAnytime.Compat;
using UnityEngine;
using Verse;

namespace StyleChangeAnytime;

public class StyleChangeAnytimeMod : Mod
{
    public const string ModName = "Style Change Anytime";

    internal static Harmony Harmony => field ??= new Harmony("Dra.StyleChangeAnytime");
    public static StyleChangeAnytimeSettings Settings { get; private set; }

    public StyleChangeAnytimeMod(ModContentPack content) : base(content)
    {
        // Must be done before reading the settings. If the game was restarted to use the host's settings, Multiplayer redirects
        // the settings files of mods that aren't ignored. Ours wouldn't be there, so we'd end up with the default settings.
        // Multiplayer is supposed to load before any other mod, so it should always be loaded by now.
        var ignoredSettingsMismatch = MpUtils.TryIgnoreSettingsMismatch(content.ModMetaData.PackageIdNonUnique);
        Settings = GetSettings<StyleChangeAnytimeSettings>();

        LongEventHandler.ExecuteWhenFinished(() =>
        {
            Harmony.PatchAllUncategorized(Assembly.GetExecutingAssembly());
            if (Settings.rpgStyleInventoryCompatibility)
                RpgStyleInventory.Patch();
            if (Settings.vanillaExpandedFrameworkCompatibility || KeepBillStyleOverVef.IsAlwaysPatched)
                KeepBillStyleOverVef.Patch();
            if (MP.enabled)
            {
                MP.RegisterAll(Assembly.GetExecutingAssembly());
                if (!ignoredSettingsMismatch)
                    Log.Warning($"[{ModName}] - could not add the mod to Multiplayer's ignored configs. Multiplayer will warn if the mod's settings don't match the host's.");
            }
        });
    }

    public override void DoSettingsWindowContents(Rect inRect) => Settings.DoSettingsWindowContents(inRect);

    public override string SettingsCategory() => "Style Change Anytime";
}