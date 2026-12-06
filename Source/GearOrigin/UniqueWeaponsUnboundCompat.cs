using System.Reflection;
using HarmonyLib;
using Verse;

namespace MakersAndTakers.GearOrigin;

/// <summary>
/// Unique Weapons Unbound swaps a weapon between its base and unique defs by making a new weapon and destroying the old one,
/// copying only the state it knows about. This carries the origin mark across, so customising keeps who made it.
/// Skipped when the mod is not loaded.
/// </summary>
[HarmonyPatch]
public static class Patch_UniqueWeaponsUnbound_ConvertWeaponDef
{
    private static MethodBase target;

    public static bool Prepare()
    {
        if (!ModsConfig.IsActive("shunter.uniqueweaponsunbound")) return false;
        target = AccessTools.Method(AccessTools.TypeByName("UniqueWeaponsUnbound.WeaponDefConversion"), "ConvertWeaponDef");
        return target != null;
    }

    public static MethodBase TargetMethod() => target;

    public static void Postfix(Thing oldWeapon, Thing __result)
    {
        var from = (oldWeapon as ThingWithComps)?.GetComp<CompGearOrigin>();
        var to = (__result as ThingWithComps)?.GetComp<CompGearOrigin>();
        if (from != null && to != null) to.mark = from.mark;
    }
}
