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

    // Never changed once made: a new one replaces it when the ideoligion's precepts change, so a reader holding one always
    // sees an id and a belief that belong together.
    private sealed class Entry
    {
        public Ideo ideo;
        public int cacheId;
        public Belief belief;
    }

    private static readonly Dictionary<Ideo, Entry> entries = new Dictionary<Ideo, Entry>();
    // The last entry used. Most stat reads in a row come from one ideoligion, so this usually skips the dictionary. Ideo
    // objects belong to one game, so an entry from an old game can never match.
    private static Entry last;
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
        int cacheId = ideo.currentCacheId;
        var entry = last;
        if (entry != null && entry.ideo == ideo && entry.cacheId == cacheId) return entry.belief;
        var game = Current.Game;
        if (entriesGame != game)
        {
            entries.Clear();
            entriesGame = game;
        }
        if (!entries.TryGetValue(ideo, out entry) || entry.cacheId != cacheId)
        {
            entry = new Entry { ideo = ideo, cacheId = cacheId, belief = Resolve(ideo) };
            entries[ideo] = entry;
        }
        last = entry;
        return entry.belief;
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
    private static void Postfix()
    {
        BeliefCache.MarkDirty();
        // While a game loads or is being set up, the ideoligions are not all there yet; the game component syncs once they are.
        if (Current.ProgramState == ProgramState.Playing) GearOriginHooks.Sync();
    }
}
