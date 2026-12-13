using System;
using System.Collections.Generic;
using HarmonyLib;
using Verse;

namespace StyleChangeAnytime.Compat;

// Accesses Vanilla Expanded Framework through reflection, so we don't need to reference its assembly.
public static class VanillaExpandedFramework
{
    private const string ExtensionTypeName = "VEF.Things.ThingDefExtension";
    private const string StylesFieldName = "playerCraftedStyles";

    public static readonly bool IsActive = ModLister.AnyModActiveNoSuffix(["OskarPotocki.VanillaFactionsExpanded.Core"]);

    // Both are null if VEF isn't active, or if it doesn't have the field.
    private static readonly Type ExtensionType;
    private static readonly AccessTools.FieldRef<object, List<ThingStyleChance>> PlayerCraftedStylesField;

    static VanillaExpandedFramework()
    {
        if (!IsActive)
            return;

        var type = AccessTools.TypeByName(ExtensionTypeName);
        if (type == null || type.Field(StylesFieldName)?.FieldType != typeof(List<ThingStyleChance>))
        {
            Log.Warning($"[{StyleChangeAnytimeMod.ModName}] - could not find {ExtensionTypeName}:{StylesFieldName}, Vanilla Expanded Framework's player crafted styles won't be available.");
            return;
        }

        ExtensionType = type;
        PlayerCraftedStylesField = type.FieldRefAccess<List<ThingStyleChance>>(StylesFieldName);
    }

    // Styles that VEF can randomly apply to items crafted by the player. Can be null.
    // Returns them even if the compatibility is disabled, so things that already have those styles are labeled correctly.
    public static List<ThingStyleChance> GetPlayerCraftedStyles(ThingDef def)
    {
        if (PlayerCraftedStylesField == null || def.modExtensions == null)
            return null;

        foreach (var extension in def.modExtensions)
        {
            // Same as GetModExtension, only the first matching extension is used.
            if (ExtensionType.IsInstanceOfType(extension))
                return PlayerCraftedStylesField(extension);
        }

        return null;
    }
}
