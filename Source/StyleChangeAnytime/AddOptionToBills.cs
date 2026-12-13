using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Multiplayer.API;
using RimWorld;
using UnityEngine;
using Verse;

namespace StyleChangeAnytime;

[HarmonyPatch(typeof(Dialog_BillConfig), nameof(Dialog_BillConfig.DoWindowContents))]
public static class AddOptionToBills
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase baseMethod)
    {
        var instr = instructions.ToList();

        var methodToInsert = MethodUtilities.MethodOf(InsertBillMenu);
        var ideologyActiveGetter = typeof(ModsConfig).DeclaredPropertyGetter(nameof(ModsConfig.IdeologyActive));
        var ideoManagerGetter = typeof(Find).DeclaredPropertyGetter(nameof(Find.IdeoManager));

        var patched = 0;

        for (var i = 0; i < instr.Count; i++)
        {
            var ci = instr[i];

            // There's 2 places where ModsConfig.IdeologyActive is called, we need to target only one of them.
            if (i + 2 < instr.Count && ci.Calls(ideologyActiveGetter) && instr[i + 2].Calls(ideoManagerGetter))
            {
                // Insert this
                yield return CodeInstruction.LoadArgument(0);
                // Load the last Listing_Standard
                yield return CodeInstruction.LoadLocal(25);
                // Load the first "rect" argument as ref
                yield return CodeInstruction.LoadLocal(1, true);
                // Call the inserted method
                yield return new CodeInstruction(OpCodes.Call, methodToInsert);

                // Call ModsConfig.IdeologyActive
                yield return ci;

                // Only remove ideology check if ideology is active, no point otherwise.
                if (ModsConfig.IdeologyActive)
                {
                    // Push false (0) onto stack
                    yield return new CodeInstruction(OpCodes.Ldc_I4_0);
                    // Bitwise & the two values together
                    yield return new CodeInstruction(OpCodes.And);
                }

                patched++;
            }
            else yield return ci;
        }

        const int expected = 1;
        if (expected != patched)
            Log.Error($"[{StyleChangeAnytimeMod.ModName}] - removing vanilla style failed, patched {patched} out of {expected} calls. Method: {baseMethod.GetMethodNameWithNamespace()}");
        else if (StyleChangeAnytimeMod.Settings.devModeLogs)
            Log.Message($"[{StyleChangeAnytimeMod.ModName}] - successfully patched {patched} out of {expected} calls for {baseMethod.GetMethodNameWithNamespace()}");
    }

    private static void InsertBillMenu(Dialog_BillConfig instance, Listing_Standard listing, ref Rect rect)
    {
        if (!StyleChangeAnytimeMod.Settings.showOnBillConfig.ShouldShow())
            return;

        var producedThing = instance.bill.recipe.ProducedThingDef;
        if (producedThing == null)
            return;

        listing.Gap(rect.height - listing.CurHeight - 90f);

        var relevantStyleCategories = StyleUtilities.FilterCategories(producedThing.RelevantStyleCategories);

        // If a style was picked before it became unavailable (for example, due to changed settings), still show the button so it can be reset.
        var canBeStyled = StyleUtilities.CanBeStyled(producedThing, relevantStyleCategories);
        if (!canBeStyled && instance.bill.globalStyle)
        {
            var rect4 = listing.GetRect(30f);
            Widgets.DrawHighlight(rect4);
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(rect4, "StyleChangeAnytimeChangeAppearanceDisabledNoCategories".Translate());
            Text.Anchor = TextAnchor.UpperLeft;
            return;
        }

        var global = Faction.OfPlayer.ideos.PrimaryIdeo.style.StyleForThingDef(producedThing);
        string globalStyleLabel = global == null ? "StyleChangeAnytimeNoStyle".Translate().CapitalizeFirst() : StyleUtilities.GetCategoryLabel(global.category);

        // Global style requires Ideology and a style category. For anything else, globalStyle just means that nothing was picked for the bill.
        var canUseGlobalStyle = ModsConfig.IdeologyActive && producedThing.CanBeStyled() && !relevantStyleCategories.NullOrEmpty();

        string buttonText;
        if (instance.bill.globalStyle && canUseGlobalStyle)
            buttonText = $"{"UseGlobalStyle".Translate()} ({globalStyleLabel})";
        else if (instance.bill.globalStyle)
            buttonText = "StyleChangeAnytimeDefaultStyle".Translate().CapitalizeFirst();
        else
        {
            buttonText = StyleUtilities.GetStyleLabel(producedThing, instance.bill.style);
            // The index can be set without a style as well, when the basic graphic has multiple variants.
            if (instance.bill.graphicIndexOverride is { } graphicIndex)
                buttonText = "StyleChangeAnytimeRandomIndexed".Translate(buttonText.Named("LABEL"), (graphicIndex + 1).Named("INDEX"));
        }

        if (!listing.ButtonText(buttonText))
            return;

        var options = new List<FloatMenuOption>();
        var isCurrentStyleAvailable = false;
        var stuff = producedThing.MadeFromStuff ? GenStuff.DefaultStuffFor(producedThing) : null;
        var color = stuff == null ? Color.white : producedThing.GetColorForStuff(stuff);

        // Resets the bill, so things like random styles can apply again. Using the global style does the same when it's available.
        if (!canUseGlobalStyle)
            options.Add(new FloatMenuOption("StyleChangeAnytimeDefaultStyle".Translate().CapitalizeFirst(), () => SetStyle(instance.bill, null, null, true), instance.bill.recipe.UIIconThing, instance.bill.recipe.UIIcon, orderInPriority: 1000));

        // If nothing can be picked, only leave the default option.
        if (canBeStyled)
            AddOptions(producedThing.graphicData.Graphic, null, "StyleChangeAnytimeNoStyle".Translate().CapitalizeFirst());

        if (canBeStyled && producedThing.CanBeStyled())
        {
            if (canUseGlobalStyle)
            {
                options.Add(new FloatMenuOption($"{"UseGlobalStyle".Translate()} ({globalStyleLabel})", () => SetStyle(instance.bill, global?.styleDef, null, true), instance.bill.recipe.UIIconThing, instance.bill.recipe.UIIcon, global?.styleDef, orderInPriority: 1000));

                foreach (var styleCategoryDef in relevantStyleCategories)
                {
                    foreach (var style in styleCategoryDef.thingDefStyles)
                    {
                        if (producedThing != style.ThingDef)
                            continue;

                        AddOptions(style.StyleDef.Graphic, style.StyleDef, StyleUtilities.GetCategoryLabel(styleCategoryDef));
                        break;
                    }
                }
            }

            foreach (var randomStyle in StyleUtilities.GetRandomStyles(producedThing))
            {
                AddOptions(randomStyle.Graphic, randomStyle, StyleUtilities.GetRandomStyleStringFor(producedThing, randomStyle));
            }
        }

        // Show the current style even if it can't be picked anymore, so it's clear why it's not one of the other options.
        if (!instance.bill.globalStyle && !isCurrentStyleAvailable)
        {
            options.Add(new FloatMenuOption(
                "StyleChangeAnytimeStyleUnavailable".Translate(buttonText.Named("LABEL")),
                null,
                Widgets.GetIconFor(producedThing, stuff, instance.bill.style, instance.bill.graphicIndexOverride),
                color)
            {
                tooltip = "StyleChangeAnytimeStyleUnavailableTooltip".Translate(),
            });
        }

        if (options.Empty())
            options.Add(new FloatMenuOption("StyleChangeAnytimeChangeAppearanceDisabledNoCategories".Translate(), () => { }) { Disabled = true});

        Find.WindowStack.Add(new FloatMenu(options));

        void AddOptions(Graphic graphic, ThingStyleDef style, string label)
        {
            if (style == instance.bill.style)
                isCurrentStyleAvailable = true;

            if (graphic is Graphic_Collection collection && StyleUtilities.IsSupportedGraphic(collection))
            {
                for (var i = 0; i < collection.subGraphics.Length; i++)
                {
                    var localIndex = i;
                    var icon = StyleUtilities.GetInnerGraphicFor(graphic, localIndex);

                    if (localIndex == 0)
                    {
                        options.Add(new FloatMenuOption(
                            "StyleChangeAnytimeRandomDefault".Translate(label.Named("LABEL")),
                            () => SetStyle(instance.bill, style, null, false),
                            icon,
                            color));
                    }

                    options.Add(new FloatMenuOption(
                        "StyleChangeAnytimeRandomIndexed".Translate(label.Named("LABEL"), (localIndex + 1).Named("INDEX")),
                        () => SetStyle(instance.bill, style, localIndex, false),
                        icon,
                        color));
                }
            }
            else
            {
                options.Add(new FloatMenuOption(
                    label,
                    () => SetStyle(instance.bill, style, null, false),
                    Widgets.GetIconFor(producedThing, stuff, style),
                    color));
            }
        }
    }

    [SyncMethod]
    private static void SetStyle(Bill bill, ThingStyleDef styleDef, int? index, bool globalStyle)
    {
        bill.style = styleDef;
        bill.globalStyle = globalStyle;
        bill.graphicIndexOverride = index;
    }
}