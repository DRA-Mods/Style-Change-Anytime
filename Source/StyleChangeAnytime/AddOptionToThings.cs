using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Multiplayer.API;
using RimWorld;
using StyleChangeAnytime.Compat;
using UnityEngine;
using Verse;

namespace StyleChangeAnytime;

[HarmonyPatch(typeof(ThingWithComps), nameof(ThingWithComps.GetGizmos))]
public static class AddOptionToThings
{
    public static readonly CachedTexture ChangeStyleTex;

    static AddOptionToThings()
    {
        if (ModsConfig.IdeologyActive)
            ChangeStyleTex = new("UI/Gizmos/ChangeStyle");
        else if (ModLister.AnyModActiveNoSuffix(["OskarPotocki.VanillaFactionsExpanded.Core"]))
            ChangeStyleTex = new("UI/VEF_ChangeGraphic");
        else
            ChangeStyleTex = new("UI/Icons/SwitchFaction");
    }

    private static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> gizmos, ThingWithComps __instance)
    {
        foreach (var gizmo in gizmos)
            yield return gizmo;

        var changeStyleGizmo = GetChangeStyleGizmo(__instance);
        if (changeStyleGizmo != null)
            yield return changeStyleGizmo;
    }

    private static Command_Action GetChangeStyleGizmo(ThingWithComps thing)
    {
        thing = thing.GetInnerIfMinified() as ThingWithComps;

        if (thing?.def == null)
            return null;

        // Only stuff owned by the player
        if (!CanModify(thing, MpUtils.CanUseDevMode))
            return null;

        if (!StyleUtilities.ShouldShow(thing))
            return null;

        var def = GenConstruct.BuiltDefOf(thing.def) as ThingDef ?? thing.def;
        if (!StyleUtilities.CanBeStyled(def, def.RelevantStyleCategories))
            return null;

        var relevantStyles = StyleUtilities.FilterCategories(def.RelevantStyleCategories);

        var gizmo = new Command_Action
        {
            defaultLabel = "StyleChangeAnytimeChangeAppearance".Translate().CapitalizeFirst(),
            defaultDesc = "StyleChangeAnytimeChangeAppearanceDesc".Translate(),
            icon = ChangeStyleTex.Texture,
            Order = 15f,
            action = () => DisplayMenuFor(thing, relevantStyles, false),
            // The action already handles everything selected, so don't open a menu for each grouped gizmo.
            alsoClickIfOtherInGroupClicked = false,
        };
        if (!StyleUtilities.CanBeStyled(def, relevantStyles))
            gizmo.Disable("StyleChangeAnytimeChangeAppearanceDisabledNoCategories".Translate());

        return gizmo;
    }

    public static void DisplayMenuFor(ThingWithComps thing, List<StyleCategoryDef> styles, bool onlySpecifiedThing)
    {
        var thingDef = GenConstruct.BuiltDefOf(thing.def) as ThingDef ?? thing.def;
        var stuff = thing.Stuff;
        var color = stuff == null ? Color.white : thingDef.GetColorForStuff(stuff);

        var options = new List<FloatMenuOption>();

        // Use the def's graphic rather than thing.Graphic, which returns the current style's graphic if the thing has one.
        AddOptions(thingDef.graphicData?.Graphic, null, "StyleChangeAnytimeNoStyle".Translate().CapitalizeFirst());

        if (thingDef.CanBeStyled())
        {
            if (ModsConfig.IdeologyActive && !styles.NullOrEmpty())
            {
                foreach (var styleCategoryDef in styles)
                {
                    foreach (var thingDefStyle in styleCategoryDef.thingDefStyles)
                    {
                        if (thingDefStyle.ThingDef != thingDef)
                            continue;

                        AddOptions(thingDefStyle.StyleDef.Graphic, thingDefStyle.StyleDef, thingDefStyle.StyleDef.Category.LabelCap);
                        break;
                    }
                }
            }

            if (!thingDef.randomStyle.NullOrEmpty())
            {
                foreach (var randomStyle in thingDef.randomStyle)
                {
                    AddOptions(randomStyle.StyleDef.Graphic, randomStyle.StyleDef, StyleUtilities.GetRandomStyleString(randomStyle.StyleDef));
                }
            }
        }

        // Should always be true, but check for extra safety
        if (options.Any())
            Find.WindowStack.Add(new FloatMenu(options));

        void AddOptions(Graphic graphic, ThingStyleDef style, string label)
        {
            if (graphic is Graphic_Collection collection && StyleUtilities.IsSupportedGraphic(collection))
            {
                for (var index = 0; index < collection.subGraphics.Length; index++)
                {
                    var localIndex = index;
                    var icon = StyleUtilities.GetInnerGraphicFor(graphic, localIndex);

                    if (localIndex == 0)
                    {
                        options.Add(new FloatMenuOption(
                            "StyleChangeAnytimeRandomDefault".Translate(label.Named("LABEL")),
                            onlySpecifiedThing
                                ? () => ChangeStyleOf(thing, thingDef, style, null, MpUtils.CanUseDevMode)
                                : () => ChangeStyleOfAllAffected(thingDef, style, null, MpUtils.CanUseDevMode),
                            icon,
                            color));
                    }

                    options.Add(new FloatMenuOption(
                        "StyleChangeAnytimeRandomIndexed".Translate(label.Named("LABEL"), (localIndex + 1).Named("INDEX")),
                        onlySpecifiedThing
                            ? () => ChangeStyleOf(thing, thingDef, style, localIndex, MpUtils.CanUseDevMode)
                            : () => ChangeStyleOfAllAffected(thingDef, style, localIndex, MpUtils.CanUseDevMode),
                        icon,
                        color));
                }
            }
            else
            {
                options.Add(new FloatMenuOption(
                    label,
                    onlySpecifiedThing
                        ? () => ChangeStyleOf(thing, thingDef, style, null, MpUtils.CanUseDevMode)
                        : () => ChangeStyleOfAllAffected(thingDef, style, null, MpUtils.CanUseDevMode),
                    Widgets.GetIconFor(thingDef, stuff, style),
                    color));
            }
        }
    }

    [SyncMethod(SyncContext.MapSelected)]
    private static void ChangeStyleOfAllAffected(ThingDef defToChange, ThingStyleDef styleDef, int? index, bool canUseDevMode)
    {
        foreach (var thing in Find.Selector.SelectedObjects.OfType<Thing>())
        {
            var innerThing = thing.GetInnerIfMinified();
            if ((GenConstruct.BuiltDefOf(innerThing.def) as ThingDef ?? innerThing.def) != defToChange)
                continue;

            ChangeStyleOf(thing, defToChange, styleDef, index, canUseDevMode);
        }
    }

    // TODO: May need to handle the thing differently for items carried by pawns. Check once MP updates.
    [SyncMethod]
    private static void ChangeStyleOf(Thing thing, ThingDef defToChange, ThingStyleDef styleDef, int? index, bool canUseDevMode)
    {
        var minified = thing as MinifiedThing;
        if (minified != null)
            thing = minified.InnerThing;

        if (!CanModify(thing, canUseDevMode))
            return;

        thing.StyleDef = styleDef;
        thing.overrideGraphicIndex = index;

        if (minified != null)
            minified.cachedGraphic = null;

        if (thing.Spawned || minified is { Spawned: true })
            thing.DirtyMapMesh(thing.MapHeld);

        // Worn apparel is part of the pawn's cached graphics. Equipped weapons aren't, they always draw using their current graphic.
        if (thing is Apparel { Wearer: { } wearer })
            wearer.Drawer.renderer.SetAllGraphicsDirty();
    }

    private static bool CanModify(Thing thing, bool canUseDevMode)
    {
        if (!thing.def.CanHaveFaction)
            return true;
        if (CanIgnoreFaction(canUseDevMode))
            return true;

        return thing.Faction == Faction.OfPlayer;
    }

    // In MP the faction check can only be ignored with dev mode.
    internal static bool CanIgnoreFaction(bool canUseDevMode)
        => (!MP.IsInMultiplayer || canUseDevMode) && StyleChangeAnytimeMod.settings.ignoreFactionCheck;
}