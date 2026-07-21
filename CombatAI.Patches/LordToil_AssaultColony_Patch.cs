using System.Collections.Generic;
using System.Linq;
using CombatAI.Compatibility;
using CombatAI.Comps;
using HarmonyLib;
using RimWorld;
using Verse;

namespace CombatAI.Patches;

public static class LordToil_AssaultColony_Patch
{
	[HarmonyPatch(typeof(LordToil_AssaultColony), "UpdateAllDuties")]
	private static class LordToil_AssaultColony_UpdateAllDuties_Patch
	{
		public static void Postfix(LordToil_AssaultColony __instance)
		{
			if (!Finder.Settings.Enable_Groups || __instance.lord.ownedPawns.Count <= 10)
			{
				return;
			}
			ClearCache();
			Map map = __instance.Map;
			things.AddRange(from b in map.listerThings.ThingsInGroup(ThingRequestGroup.Bed)
				where b is Building_Bed building_Bed && building_Bed.CompAssignableToPawn.AssignedPawns.Any((Pawn pawn) => pawn.Faction == map.ParentFaction)
				select b);
			things.AddRange(from t in map.listerThings.ThingsInGroup(ThingRequestGroup.ResearchBench)
				where t.Faction == map.ParentFaction
				select t);
			things.AddRange(from t in map.listerThings.ThingsInGroup(ThingRequestGroup.FoodDispenser)
				where t.Faction == map.ParentFaction
				select t);
			things.AddRange(map.mapPawns.PrisonersOfColonySpawned);
			foreach (ThingDef def in RaidTargetDatabase.allDefs)
			{
				if (ListerThingsCompat.TryGetThingsByDef(map.listerThings, def, out var found) && found != null)
				{
					if (Finder.Settings.Debug)
					{
						Log.Message($"ISMA: Added things of def {def} to the current raid pool.");
					}
					thingsImportant.AddRange(found);
				}
			}
			if (ModsConfig.BiotechActive)
			{
				things.AddRange(from t in map.listerThings.ThingsInGroup(ThingRequestGroup.MechCharger)
					where t.Faction == map.ParentFaction
					select t);
				things.AddRange(map.listerThings.ThingsInGroup(ThingRequestGroup.GenepackHolder));
			}
			if (ModsConfig.IdeologyActive)
			{
				things.AddRange(map.mapPawns.SlavesOfColonySpawned);
			}
			if (ModsConfig.RoyaltyActive)
			{
				things.AddRange(map.listerThings.ThingsInGroup(ThingRequestGroup.Throne));
			}
			zones.AddRange(__instance.Map.zoneManager.AllZones.Where((Zone z) => z is Zone_Stockpile || z is Zone_Growing));
			int taskForceNum = Maths.Min(__instance.lord.ownedPawns.Count / 5, 10);
			int m = Rand.Range(1, 7);
			int c = 0;
			for (int i = 0; i < __instance.lord.ownedPawns.Count; i++)
			{
				int k = Rand.Range(0, taskForceNum + m);
				if (k < m)
				{
					c++;
				}
				else
				{
					forces[k - m].Add(__instance.lord.ownedPawns[i]);
				}
			}
			if (Finder.Settings.Debug)
			{
				Log.Message($"{__instance.lord.ownedPawns.Count - c} pawns are assigned to attack specific targets and {c} are assigned to assault duties. {__instance.lord.ownedPawns.Count - c}/{__instance.lord.ownedPawns.Count} ");
			}
			for (int i2 = 0; i2 < taskForceNum; i2++)
			{
				List<Pawn> force = forces[i2];
				if (zones.Count != 0 && (Rand.Chance(0.333f) || things.Count == 0))
				{
					Zone zone = zones.RandomElementByWeight((Zone s) => GetZoneTotalMarketValue(s) / 100f + (s.Position.Roofed(__instance.Map) ? 2f : 0f));
					for (int j = 0; j < force.Count; j++)
					{
						ThingComp_CombatAI comp = force[j].AI();
						if (comp == null)
						{
							Pawn p = force[j];
							if (p != null)
							{
								Log.Error($"IMSA: {p} has no ThingComp_CombatAI");
							}
						}
						if (comp == null || comp.duties.Any(CombatAI_DutyDefOf.CombatAI_AssaultPoint))
						{
							continue;
						}
						Pawn_CustomDutyTracker.CustomPawnDuty customDuty = CustomDutyUtility.AssaultPoint(zone.Position, Rand.Range(7, 15), 3600 * Rand.Range(3, 8));
						if (!force[j].TryStartCustomDuty(customDuty))
						{
							continue;
						}
						if (Finder.Settings.Debug)
						{
							Log.Message($"{comp.parent} task force {i2} attacking {zone}");
						}
						if (Rand.Chance(0.33f))
						{
							Pawn_CustomDutyTracker.CustomPawnDuty customDuty2 = CustomDutyUtility.DefendPoint(zone.Position, Rand.Range(30, 60), endOnTookDamage: true, 3600 + Rand.Range(0, 60000));
							force[j].EnqueueFirstCustomDuty(customDuty2);
							if (Finder.Settings.Debug)
							{
								Log.Message($"{comp.parent} task force {i2} occupying area around {zone}");
							}
						}
					}
				}
				else
				{
					if (things.Count == 0)
					{
						continue;
					}
					List<Thing> collection = ((!thingsImportant.NullOrEmpty()) ? (Rand.Chance(0.5f) ? thingsImportant : things) : things);
					Thing thing = collection.RandomElementByWeight((Thing t) => t.GetStatValue_Fast(StatDefOf.MarketValue, 1200) * (float)((!(t is Pawn)) ? 1 : 10));
					if (thing == null)
					{
						continue;
					}
					for (int j2 = 0; j2 < force.Count; j2++)
					{
						ThingComp_CombatAI comp2 = force[j2].AI();
						if (comp2 == null || comp2.duties.Any(CombatAI_DutyDefOf.CombatAI_AssaultPoint))
						{
							continue;
						}
						Pawn_CustomDutyTracker.CustomPawnDuty customDuty3 = CustomDutyUtility.AssaultPoint(thing.Position, Rand.Range(7, 15), 3600 * Rand.Range(3, 8));
						if (!force[j2].TryStartCustomDuty(customDuty3))
						{
							continue;
						}
						if (Finder.Settings.Debug)
						{
							Log.Message($"{comp2.parent} task force {i2} attacking {thing}");
						}
						if (Rand.Chance(0.33f))
						{
							Pawn_CustomDutyTracker.CustomPawnDuty customDuty4 = CustomDutyUtility.DefendPoint(thing.Position, Rand.Range(30, 60), endOnTookDamage: true, 3600 + Rand.Range(0, 60000));
							force[j2].EnqueueFirstCustomDuty(customDuty4);
							if (Finder.Settings.Debug)
							{
								Log.Message($"{comp2.parent} task force {i2} occupying area around {thing}");
							}
						}
					}
				}
			}
			ClearCache();
		}
	}

	private static readonly List<Pawn> rangedLong;

	private static readonly List<Pawn> rangedShort;

	private static readonly List<Pair<Pawn, float>> ranged;

	private static readonly List<Pawn> melee;

	private static readonly List<Pawn>[] forces;

	private static readonly List<Thing> things;

	private static readonly List<Thing> thingsImportant;

	private static readonly List<Zone> zones;

	static LordToil_AssaultColony_Patch()
	{
		rangedLong = new List<Pawn>();
		rangedShort = new List<Pawn>();
		ranged = new List<Pair<Pawn, float>>();
		melee = new List<Pawn>();
		forces = new List<Pawn>[10];
		things = new List<Thing>();
		thingsImportant = new List<Thing>();
		zones = new List<Zone>();
		forces[0] = new List<Pawn>();
		forces[1] = new List<Pawn>();
		forces[2] = new List<Pawn>();
		forces[3] = new List<Pawn>();
		forces[4] = new List<Pawn>();
		forces[5] = new List<Pawn>();
		forces[6] = new List<Pawn>();
		forces[7] = new List<Pawn>();
		forces[8] = new List<Pawn>();
		forces[9] = new List<Pawn>();
	}

	public static void ClearCache()
	{
		zones.Clear();
		things.Clear();
		rangedLong.Clear();
		rangedShort.Clear();
		ranged.Clear();
		melee.Clear();
		thingsImportant.Clear();
		forces[0].Clear();
		forces[1].Clear();
		forces[2].Clear();
		forces[3].Clear();
		forces[4].Clear();
		forces[5].Clear();
		forces[6].Clear();
		forces[7].Clear();
		forces[8].Clear();
		forces[9].Clear();
	}

	private static float GetZoneTotalMarketValue(Zone zone)
	{
		if (!TKVCache<int, Zone_Stockpile, float>.TryGet(zone.ID, out var val, 6000))
		{
			val = zone.AllContainedThings.Sum((Thing t) => t.GetStatValue_Fast(StatDefOf.MarketValue, 1200));
			TKVCache<int, Zone_Stockpile, float>.Put(zone.ID, val);
		}
		return val;
	}
}
