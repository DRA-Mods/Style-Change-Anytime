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
    public static StyleChangeAnytimeSettings settings;

    public StyleChangeAnytimeMod(ModContentPack content) : base(content)
    {
        settings = GetSettings<StyleChangeAnytimeSettings>();

        LongEventHandler.ExecuteWhenFinished(() =>
        {
            Harmony.PatchAllUncategorized(Assembly.GetExecutingAssembly());
            if (settings.rpgStyleInventoryCompatibility)
                RpgStyleInventory.Patch();
            if (MP.enabled)
                MP.RegisterAll(Assembly.GetExecutingAssembly());
        });
    }

    public override void DoSettingsWindowContents(Rect inRect) => settings.DoSettingsWindowContents(inRect);

    public override string SettingsCategory() => "Style Change Anytime";
}