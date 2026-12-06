using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace MakersAndTakers.GearOrigin;

/// <summary>
/// Runs once after defs load: adds the origin comp to every weapon and apparel def, modded ones included, with whether a
/// loaded recipe makes it, and adds the stat part to the stats quality scales.
/// </summary>
[StaticConstructorOnStartup]
public static class GearOriginSetup
{
    // The weapon and apparel stats that carry StatPart_Quality. The cooldown stats carry none, so they are left alone.
    public static readonly string[] JudgedStats =
    {
        "ArmorRating_Sharp", "ArmorRating_Blunt", "ArmorRating_Heat",
        "Insulation_Cold", "Insulation_Heat",
        "AccuracyTouch", "AccuracyShort", "AccuracyMedium", "AccuracyLong",
        "MeleeWeapon_DamageMultiplier", "RangedWeapon_DamageMultiplier",
    };

    static GearOriginSetup()
    {
        AddComps();
        AddStatParts();
        BeliefCache.ResolveDefs();
    }

    public static bool IsJudgedGear(ThingDef def) =>
        (def.IsApparel || (def.IsWeapon && def.equipmentType == EquipmentType.Primary)) &&
        typeof(ThingWithComps).IsAssignableFrom(def.thingClass);

    private static void AddComps()
    {
        // Implied Make_ recipes are generated before this runs, so they are included.
        var craftable = new HashSet<ThingDef>();
        foreach (var recipe in DefDatabase<RecipeDef>.AllDefsListForReading)
        {
            if (recipe.products == null) continue;
            foreach (var product in recipe.products)
                if (product.thingDef != null) craftable.Add(product.thingDef);
        }

        foreach (var def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (!IsJudgedGear(def)) continue;
            bool made = craftable.Contains(def);
            // An Odyssey unique weapon has no recipe of its own, but the colony can make its base weapon and customise it
            // (Unique Weapons Unbound does), so it is judged as craftable when its base weapon is.
            if (!made && UniqueBaseOf(def) is { } baseDef) made = craftable.Contains(baseDef);
            def.comps ??= new List<CompProperties>();
            def.comps.Add(new CompProperties_GearOrigin { craftable = made });
        }
    }

    // The same pairing Unique Weapons Unbound uses: a hyperlinked non-unique weapon first, then the {Base}_Unique name.
    private static ThingDef UniqueBaseOf(ThingDef def)
    {
        if (!def.HasComp(typeof(CompUniqueWeapon))) return null;
        if (def.descriptionHyperlinks != null)
            foreach (var link in def.descriptionHyperlinks)
                if (link.def is ThingDef linked && linked.IsWeapon && !linked.HasComp(typeof(CompUniqueWeapon)))
                    return linked;
        const string suffix = "_Unique";
        return def.defName.EndsWith(suffix)
            ? DefDatabase<ThingDef>.GetNamedSilentFail(def.defName.Substring(0, def.defName.Length - suffix.Length))
            : null;
    }

    private static void AddStatParts()
    {
        foreach (var name in JudgedStats)
        {
            var stat = DefDatabase<StatDef>.GetNamedSilentFail(name);
            if (stat == null) continue;
            stat.parts ??= new List<StatPart>();
            stat.parts.Add(new StatPart_GearOrigin { parentStat = stat });
        }

        var dps = DefDatabase<StatDef>.GetNamedSilentFail("MeleeWeapon_AverageDPS");
        if (dps != null)
        {
            dps.parts ??= new List<StatPart>();
            dps.parts.Add(new StatPart_GearOriginNote { parentStat = dps });
        }
    }
}
