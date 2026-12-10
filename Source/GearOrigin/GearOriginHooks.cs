using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MakersAndTakers.GearOrigin;

/// <summary>
/// Puts the stat parts and the apparel score patch in place only while some ideoligion holds a Gear origin precept, so a
/// game without the precept runs none of the mod's code on stat reads or outfit choice. Checked when precepts change
/// (<see cref="Patch_Ideo_RecachePrecepts"/>) and when a game starts or loads (<see cref="GameComponent_ExistingGear"/>).
/// </summary>
public static class GearOriginHooks
{
    private static readonly List<(StatDef stat, StatPart part)> parts = new List<(StatDef, StatPart)>();

    /// <summary>Whether the stat parts and the apparel patch are in place.</summary>
    public static bool Active { get; private set; }

    internal static void Register(StatDef stat, StatPart part) => parts.Add((stat, part));

    /// <summary>Turns the hooks on or off to match whether any ideoligion in the game holds the precept.</summary>
    public static void Sync() => SetActive(BeliefCache.AnyBelief());

    private static void SetActive(bool on)
    {
        if (on == Active) return;
        Active = on;
        foreach (var (stat, part) in parts)
        {
            // A new list rather than an edit in place, so a stat read already walking the old list finishes on it.
            var list = stat.parts == null ? new List<StatPart>() : new List<StatPart>(stat.parts);
            list.Remove(part);
            if (on) list.Add(part);
            stat.parts = list;
        }
        var original = AccessTools.Method(typeof(JobGiver_OptimizeApparel), nameof(JobGiver_OptimizeApparel.ApparelScoreRaw));
        var harmony = new Harmony(MakersAndTakersMod.HarmonyId);
        if (on)
            harmony.Patch(original,
                prefix: new HarmonyMethod(typeof(OptimizeApparelScorePatch), nameof(OptimizeApparelScorePatch.Prefix)),
                finalizer: new HarmonyMethod(typeof(OptimizeApparelScorePatch), nameof(OptimizeApparelScorePatch.Finalizer)));
        else
            harmony.Unpatch(original, HarmonyPatchType.All, MakersAndTakersMod.HarmonyId);
    }
}
