using System.Collections.Generic;
using HarmonyLib;
using MakersAndTakers.Model;
using RimWorld;
using Verse;

namespace MakersAndTakers.GearOrigin;

/// <summary>
/// Each ideoligion's Gear origin belief, so a stat query never walks the precept list. An entry is refreshed when the
/// ideoligion's <c>currentCacheId</c> changes: vanilla bumps it in <c>RecachePrecepts</c>, which runs whenever a precept is
/// added or removed, an ideoligion is copied or reformed, and on load.
/// </summary>
public static class BeliefCache
{
    // The precept defs that carry a belief. Looked up by name and skipped when missing, so a def that fails to load only disables its own level.
    private static readonly (string defName, Belief belief)[] BeliefDefNames =
    {
        ("GearOrigin_SelfMade_Liked", Belief.SelfMadeLiked),
        ("GearOrigin_SelfMade_Loved", Belief.SelfMadeLoved),
        ("GearOrigin_Gleaner_Liked", Belief.GleanerLiked),
        ("GearOrigin_Gleaner_Loved", Belief.GleanerLoved),
    };

    private static readonly List<(PreceptDef def, Belief belief)> beliefDefs = new List<(PreceptDef, Belief)>();

    private struct Entry
    {
        public int cacheId;
        public Belief belief;
    }

    private static readonly Dictionary<Ideo, Entry> entries = new Dictionary<Ideo, Entry>();
    // Entries belong to one game; a new or loaded game drops the old game's ideoligions.
    private static Game entriesGame;

    internal static void ResolveDefs()
    {
        beliefDefs.Clear();
        foreach (var (defName, belief) in BeliefDefNames)
        {
            var def = DefDatabase<PreceptDef>.GetNamedSilentFail(defName);
            if (def != null) beliefDefs.Add((def, belief));
        }
    }

    public static Belief Of(Pawn pawn)
    {
        var ideo = pawn.Ideo;
        return ideo == null ? Belief.None : Of(ideo);
    }

    public static Belief Of(Ideo ideo)
    {
        var game = Current.Game;
        if (entriesGame != game)
        {
            entries.Clear();
            entriesGame = game;
        }
        if (entries.TryGetValue(ideo, out var entry) && entry.cacheId == ideo.currentCacheId) return entry.belief;
        var belief = Resolve(ideo);
        entries[ideo] = new Entry { cacheId = ideo.currentCacheId, belief = belief };
        return belief;
    }

    // Whether any ideoligion in the game holds a gear origin precept. Most stat reads come from pawns whose ideoligion has
    // none, so a game without the precept skips the per-item work entirely. Marked dirty from RecachePrecepts.
    private static volatile bool anyBeliefDirty = true;
    private static bool anyBelief;
    private static Game anyBeliefGame;

    internal static void MarkDirty() => anyBeliefDirty = true;

    public static bool AnyBelief()
    {
        var game = Current.Game;
        if (!anyBeliefDirty && anyBeliefGame == game) return anyBelief;
        var ideos = game?.World?.ideoManager?.IdeosListForReading;
        // Before the world exists there is nothing to cache; answer yes so nothing is wrongly skipped.
        if (ideos == null) return true;
        // Cleared before the scan, so a precept change during it marks the flag again.
        anyBeliefDirty = false;
        anyBeliefGame = game;
        bool found = false;
        for (int i = 0; i < ideos.Count && !found; i++)
            found = Of(ideos[i]) != Belief.None;
        anyBelief = found;
        return found;
    }

    // HasPrecept is a set lookup; this runs only when an ideoligion's precepts have changed.
    private static Belief Resolve(Ideo ideo)
    {
        for (int i = 0; i < beliefDefs.Count; i++)
            if (ideo.HasPrecept(beliefDefs[i].def)) return beliefDefs[i].belief;
        return Belief.None;
    }
}

[HarmonyPatch(typeof(Ideo), "RecachePrecepts")]
internal static class Patch_Ideo_RecachePrecepts
{
    private static void Postfix() => BeliefCache.MarkDirty();
}
