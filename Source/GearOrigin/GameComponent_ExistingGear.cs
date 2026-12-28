using System;
using System.Collections.Generic;
using MakersAndTakers.Model;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace MakersAndTakers.GearOrigin;

/// <summary>
/// Marks the gear a colony already has as neutral, once per game: at a new game's start, or on the first load of a save
/// that never had the mod. A saved flag stops it running again, so loot gained later stays outside.
/// </summary>
public class GameComponent_ExistingGear : GameComponent
{
    // The save key is permanent: every save with the mod holds it.
    private const string SaveKey = "makersAndTakersExistingGearMarked";

    // False on a fresh game and on a save without the mod: FillComponents builds this component and the key is missing.
    public bool marked;

    public GameComponent_ExistingGear(Game game)
    {
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref marked, SaveKey, false);
    }

    // A new game calls FinalizeInit before the scenario's PostGameStart, so this pass runs again at the very end, whatever
    // FinalizeInit already did. Marking is idempotent, so running twice at the start changes nothing.
    public override void StartedNewGame()
    {
        MarkExistingGear();
        GearOriginHooks.Sync();
    }

    // On load, the first time the mod sees this save. Every load also sets the stat hooks for this game's ideoligions.
    public override void FinalizeInit()
    {
        if (!marked) MarkExistingGear();
        GearOriginHooks.Sync();
    }

    /// <summary>Marks every weapon and apparel item the colony has as neutral, leaving ours alone. Returns how many changed.</summary>
    public int MarkExistingGear()
    {
        var gear = ColonyGear();
        int changed = 0;
        foreach (var thing in gear)
        {
            var comp = (thing as ThingWithComps)?.GetComp<CompGearOrigin>();
            if (comp == null) continue;
            var mark = ExistingGear.MarkFor(comp.mark);
            if (mark == comp.mark) continue;
            comp.mark = mark;
            changed++;
        }
        // Last, so a pass that fails runs again on the next load.
        marked = true;
        return changed;
    }

    /// <summary>
    /// Every thing on player home maps, except what other factions' pawns (alive or as corpses) wear or carry and what passing
    /// trade ships hold, plus everything player pawns carry anywhere: in caravans, transporters or on other maps.
    /// </summary>
    public static HashSet<Thing> ColonyGear()
    {
        var all = new HashSet<Thing>();
        foreach (var map in Find.Maps)
        {
            if (map.IsPlayerHome) AddMapContents(map, all, IsColonyHolder);
            // Searched for here because the game's own list of a map's pawns also fails when a container throws.
            var onMap = new HashSet<Thing>();
            AddMapContents(map, onMap, AnyHolder);
            foreach (var thing in onMap)
                if (thing is Pawn { Dead: false } pawn && pawn.Faction == Faction.OfPlayer) AddContents(pawn, all, AnyHolder);
        }
        foreach (var pawn in PawnsFinder.AllCaravansAndTravellingTransporters_Alive)
            if (pawn.Faction == Faction.OfPlayer) AddContents(pawn, all, AnyHolder);
        return all;
    }

    private static bool AnyHolder(IThingHolder holder) => holder != null;

    private static void AddMapContents(Map map, HashSet<Thing> all, Predicate<IThingHolder> passCheck)
    {
        all.UnionWith(map.listerThings.AllThings);
        var holders = new List<IThingHolder>();
        map.GetChildHolders(holders);
        foreach (var holder in holders)
            if (passCheck(holder)) AddContents(holder, all, passCheck);
    }

    // ThingOwnerUtility.GetAllThingsRecursively, except that a container that throws loses only its own contents. The game's
    // version drops the whole search, so one broken container from another mod would leave all the colony's gear unmarked.
    private static void AddContents(IThingHolder root, HashSet<Thing> all, Predicate<IThingHolder> passCheck)
    {
        var pending = new Stack<IThingHolder>();
        var children = new List<IThingHolder>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var holder = pending.Pop();
            children.Clear();
            try
            {
                var held = holder.GetDirectlyHeldThings();
                if (held != null) all.UnionWith(held);
                holder.GetChildHolders(children);
            }
            catch (Exception e)
            {
                string type = holder.GetType().FullName;
                Log.WarningOnce($"[Makers and Takers] Skipped a container while marking the colony's gear neutral: {type} threw {e}", type.GetHashCode()); // not translated
            }
            foreach (var child in children)
                if (passCheck(child)) pending.Push(child);
        }
    }

    // Visitors', traders', raiders' and prisoners' gear is not the colony's yet; a trade ship's stock is for sale.
    private static bool IsColonyHolder(IThingHolder holder) => holder switch
    {
        Pawn pawn => pawn.Faction == Faction.OfPlayer,
        null => false,
        PassingShip => false,
        _ => true,
    };
}
