using System.Collections.Generic;
using System.Linq;
using RimWorld;
using StyleChangeAnytime.Compat;
using UnityEngine;
using Verse;

namespace StyleChangeAnytime;

public static class StyleUtilities
{
    public static string GetRandomStyleString(ThingStyleDef style, string fallbackKey = "StyleChangeAnytimeRandomStyle")
        => style.overrideLabel.CapitalizeFirst() ?? style.LabelCap.RawText ?? fallbackKey.Translate().CapitalizeFirst();

    // Same as GetRandomStyleString, but with a different fallback for VEF's player crafted styles.
    public static string GetRandomStyleStringFor(ThingDef def, ThingStyleDef style)
    {
        if (IsPlayerCraftedStyle(def, style))
            return GetRandomStyleString(style, "StyleChangeAnytimePlayerCraftedStyle");

        return GetRandomStyleString(style);
    }

    // Styles that are also vanilla random styles for this def aren't specific to crafting, so they don't count.
    private static bool IsPlayerCraftedStyle(ThingDef def, ThingStyleDef style)
    {
        if (def.randomStyle != null && def.randomStyle.Any(x => x.StyleDef == style))
            return false;

        var craftedStyles = VanillaExpandedFramework.GetPlayerCraftedStyles(def);
        return craftedStyles != null && craftedStyles.Any(x => x.StyleDef == style);
    }

    public static string GetStyleLabel(ThingDef def, ThingStyleDef style)
    {
        if (style == null)
            return "StyleChangeAnytimeNoStyle".Translate().CapitalizeFirst();

        // Styles from a style category use its label. Other styles (like random styles) normally don't have a category.
        if (style.Category != null)
            return GetCategoryLabel(style.Category);

        return GetRandomStyleStringFor(def, style);
    }

    // RimWorld doesn't enforce labels, so fall back to defName in case a mod forgot to add one.
    public static string GetCategoryLabel(StyleCategoryDef category)
        => (string)category.LabelCap ?? category.defName;

    // Vanilla random styles, followed by VEF's player crafted ones (unless disabled in the settings).
    public static IEnumerable<ThingStyleDef> GetRandomStyles(ThingDef def)
        => (def.randomStyle ?? [])
            .ConcatIfNotNull(GetSelectablePlayerCraftedStyles(def))
            .Select(x => x.StyleDef)
            .Where(x => x != null)
            .Distinct();

    public static bool HasRandomStyles(ThingDef def)
        => !def.randomStyle.NullOrEmpty() || !GetSelectablePlayerCraftedStyles(def).NullOrEmpty();

    private static List<ThingStyleChance> GetSelectablePlayerCraftedStyles(ThingDef def)
        => StyleChangeAnytimeMod.Settings.vanillaExpandedFrameworkCompatibility ? VanillaExpandedFramework.GetPlayerCraftedStyles(def) : null;

    public static Texture2D GetInnerGraphicFor(Graphic graphic, int? index)
        => (Texture2D)graphic.ExtractInnerGraphicFor(null, index).MatAt(Rot4.East).mainTexture;

    public static bool CanBeStyled(ThingDef def, List<StyleCategoryDef> styles)
    {
        if (def.graphicData?.Graphic != null && IsSupportedGraphic(def.graphicData.Graphic))
            return true;
        return def.CanBeStyled() && (!styles.NullOrEmpty() || HasRandomStyles(def));
    }

    public static bool IsSupportedGraphic(Graphic graphic)
    {
        // Consider adding Alpha Craft or whatever had random graphics like that?
        return graphic is Graphic_Random { SubGraphicsCount: > 1 };
    }

    public static List<StyleCategoryDef> FilterCategories(List<StyleCategoryDef> list)
    {
        if (Find.IdeoManager.classicMode || StyleChangeAnytimeMod.Settings.showAllStyles || list.NullOrEmpty())
            return list;

        var ideo = Faction.OfPlayer.ideos;
        if (ideo == null)
            return list;

        var primary = ideo.PrimaryIdeo;

        if (StyleChangeAnytimeMod.Settings.usePrimaryIdeoOnly && primary != null)
            return list.Where(def => primary.thingStyleCategories.Any(x => x.category == def)).ToList();

        var all = ideo.IdeosMinorListForReading
            .SelectMany(i => i.thingStyleCategories.Select(c => c.category))
            .ConcatIfNotNull(primary?.thingStyleCategories.Select(c => c.category))
            .ToList();

        var result = list.Where(def => all.Contains(def)).ToList();
        if (result.Any())
            return result;
        return list;
    }

    // A bit redundant on the checks, but whatever.
    public static StyleChangeAnytimeSettings.ShowRestrictions GetCategoryFor(Thing thing)
        => (thing, thing.def.category) switch
        {
            _ when thing.def.IsWithinCategory(ThingCategoryDefOf.Chunks) => StyleChangeAnytimeMod.Settings.showOnChunks,
            (Frame, _) => StyleChangeAnytimeMod.Settings.showOnFrames,
            (Blueprint, _) => StyleChangeAnytimeMod.Settings.showOnBlueprints,
            (Building, _) => StyleChangeAnytimeMod.Settings.showOnBuildings,
            (Plant, _) => StyleChangeAnytimeMod.Settings.showOnPlants,
            (_, ThingCategory.Item) => StyleChangeAnytimeMod.Settings.showOnItems,
            (_, ThingCategory.Building) => StyleChangeAnytimeMod.Settings.showOnBuildings,
            (_, ThingCategory.Plant) => StyleChangeAnytimeMod.Settings.showOnPlants,
            _ => StyleChangeAnytimeSettings.ShowRestrictions.Never,
        };

    public static bool ShouldShow(Thing thing) => GetCategoryFor(thing).ShouldShow();

    public static bool ShouldShow(this StyleChangeAnytimeSettings.ShowRestrictions restriction)
        => restriction switch
        {
            StyleChangeAnytimeSettings.ShowRestrictions.Never => false,
            StyleChangeAnytimeSettings.ShowRestrictions.ClassicMode when !Find.IdeoManager.classicMode => false,
            _ => true,
        };
}