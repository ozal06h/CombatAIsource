using System;
using CombatAI.Compatibility;
using CombatAI.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace CombatAI;

public static class SightUtility
{
	private const float DOWNED_SIGHT_FACTOR = 0.35f;

	private const int DOWNED_MIN_SIGHT = 2;

	private static StatDef cachedNightVisionEfficiencyStat;

	private static StatDef cachedNightVisionEfficiencyApparelStat;

	private static bool nightVisionStatsResolved;

	private static bool NewSightSystemActive
	{
		get
		{
			if (Finder.Settings.FogOfWar_Enabled)
			{
				return Finder.Settings.NewSightSystem_Enabled;
			}
			return false;
		}
	}

	public static float GetSightRadius_Fast(Thing thing)
	{
		if (!TKVCache<Thing, SightGrid.ISightRadius, float>.TryGet(thing, out var val, 12000))
		{
			TKVCache<Thing, SightGrid.ISightRadius, float>.Put(thing, val = GetSightRadius(thing).sight);
		}
		return val;
	}

	public static SightGrid.ISightRadius GetSightRadius(Thing thing)
	{
		bool useNewSightSystem = NewSightSystemActive;
		bool isSmartPawn = false;
		ThingComp_Sighter sighter = thing.GetComp_Fast<ThingComp_Sighter>();
		SightGrid.ISightRadius result;
		if (sighter != null)
		{
			result = GetSightRadius_Sighter(sighter);
			Faction f = thing.Faction;
			if (f != null && (f.IsPlayerSafe() || (!f.HostileTo(Faction.OfPlayer) && Finder.Settings.FogOfWar_Allies)))
			{
				result.fog = (useNewSightSystem ? result.sight : Maths.Max(Mathf.CeilToInt(GetFogRadius(thing, result.sight) * Finder.Settings.FogOfWar_RangeMultiplier), 3));
			}
		}
		else if (thing is Pawn pawn)
		{
			result = GetSightRadius_Pawn(pawn);
			Faction f2 = thing.Faction;
			isSmartPawn = !useNewSightSystem && !pawn.RaceProps.Animal && !pawn.Dead && !pawn.Downed;
			if (f2 != null && (f2.IsPlayerSafe() || (!f2.HostileTo(Faction.OfPlayer) && Finder.Settings.FogOfWar_Allies)) && (!pawn.RaceProps.Animal || (Finder.Settings.FogOfWar_Animals && (!Finder.Settings.FogOfWar_AnimalsSmartOnly || pawn.RaceProps.trainability != TrainabilityDefOf.None))))
			{
				result.fog = (useNewSightSystem ? result.sight : Maths.Max(Mathf.CeilToInt(GetFogRadius(thing, result.sight) * Finder.Settings.FogOfWar_RangeMultiplier), 3));
			}
		}
		else
		{
			if (!(thing is Building_Turret turret))
			{
				throw new Exception($"ISMA: GetSightRadius got an object that is niether a pawn, turret nor does it have sighter. {thing}");
			}
			result = GetSightRadius_Turret(turret);
			if (!Finder.Settings.FogOfWar_Turrets)
			{
				CompMannable mannable = turret.GetComp_Fast<CompMannable>();
				if (mannable == null || !mannable.MannedNow)
				{
					goto IL_0232;
				}
			}
			Faction f3 = thing.Faction;
			if (f3 != null && (f3.IsPlayerSafe() || (!f3.HostileTo(Faction.OfPlayer) && Finder.Settings.FogOfWar_Allies)))
			{
				result.fog = (useNewSightSystem ? result.sight : Maths.Max(Mathf.CeilToInt(GetFogRadius(thing, result.sight) * Finder.Settings.FogOfWar_RangeMultiplier), 3));
			}
		}
		goto IL_0232;
		IL_0232:
		if (isSmartPawn)
		{
			result.scan += 16;
			result.sight += 8;
		}
		result.createdAt = GenTicks.TicksGame;
		TKVCache<int, SightGrid.ISightRadius, float>.Put(thing.thingIDNumber, result.sight);
		return result;
	}

	private static SightGrid.ISightRadius GetSightRadius_Pawn(Pawn pawn)
	{
		SightGrid.ISightRadius result = default(SightGrid.ISightRadius);
		if (NewSightSystemActive)
		{
			float baseRadius = Mathf.Clamp(Finder.Settings.NewSightSystem_BaseRadius, 10f, 60f);
			float dynamicRadius = GetFogRadius(pawn, baseRadius);
			dynamicRadius = Mathf.Max(dynamicRadius, GetMinimumSightRadiusForDefeatSensitiveMap(pawn));
			result.sight = Mathf.CeilToInt(Mathf.Max(dynamicRadius, 3f));
			result.scan = result.sight;
			ApplyDownedSightPenalty(pawn, ref result);
			return result;
		}
		if (pawn.RaceProps.Animal && pawn.Faction == null)
		{
			result.sight = Mathf.FloorToInt(Mathf.Clamp(pawn.BodySize * 3f, 2f, 10f));
			result.scan = result.sight;
			ApplyDownedSightPenalty(pawn, ref result);
			return result;
		}
		Verb verb = pawn.TryGetAttackVerb();
		if (verb == null || !verb.Available())
		{
			result.sight = 4;
			result.scan = 0;
			ApplyDownedSightPenalty(pawn, ref result);
			return result;
		}
		if (pawn.RaceProps.Insect || pawn.RaceProps.IsMechanoid || pawn.RaceProps.Animal)
		{
			if (verb.IsMeleeAttack)
			{
				result.sight = 10;
				result.scan = 0;
				ApplyDownedSightPenalty(pawn, ref result);
				return result;
			}
			result.scan = Mathf.CeilToInt(verb.EffectiveRange + 10f);
			result.sight = Maths.Max((int)verb.EffectiveRange, 5);
			ApplyDownedSightPenalty(pawn, ref result);
			return result;
		}
		if (verb.IsMeleeAttack)
		{
			SkillRecord melee = pawn.skills?.GetSkill(SkillDefOf.Melee) ?? null;
			if (melee != null)
			{
				result.sight = Maths.Max((int)((float)Mathf.Clamp(melee.Level, 5, 13) * ((pawn.equipment?.Primary?.def.IsMeleeWeapon ?? ((bool?)null)).HasValue ? 1.5f : 0.85f)), 15);
				result.scan = Maths.Max(result.sight, 15);
			}
			else
			{
				result.sight = 5;
				result.scan = 0;
			}
			ApplyDownedSightPenalty(pawn, ref result);
			return result;
		}
		result.scan = Mathf.CeilToInt(verb.EffectiveRange);
		result.sight = Mathf.CeilToInt(verb.EffectiveRange * 0.75f);
		SkillRecord shooting = pawn.skills?.GetSkill(SkillDefOf.Shooting) ?? null;
		float skill = 5f;
		if (shooting != null)
		{
			skill = shooting.Level;
		}
		result.sight = Mathf.CeilToInt(Maths.Max((float)result.sight * Mathf.Clamp(skill / 7.5f, 0.778f, 1.425f), 4f));
		ApplyDownedSightPenalty(pawn, ref result);
		return result;
	}

	private static void ApplyDownedSightPenalty(Pawn pawn, ref SightGrid.ISightRadius result)
	{
		if (pawn != null && pawn.Downed)
		{
			int reducedSight = Mathf.CeilToInt((float)result.sight * 0.35f);
			result.sight = Mathf.Max(2, reducedSight);
			if (result.scan > 0)
			{
				int reducedScan = Mathf.CeilToInt((float)result.scan * 0.35f);
				result.scan = Mathf.Max(2, reducedScan);
			}
			result.scan = Mathf.Min(result.scan, result.sight);
		}
	}

	private static SightGrid.ISightRadius GetSightRadius_Turret(Building_Turret turret)
	{
		SightGrid.ISightRadius result = default(SightGrid.ISightRadius);
		if (NewSightSystemActive)
		{
			float baseRadius = Mathf.Clamp(Finder.Settings.NewSightSystem_BaseRadius, 10f, 60f);
			float turretFactor = Mathf.Clamp(Finder.Settings.NewSightSystem_TurretFactor, 0.1f, 1f);
			result.scan = (result.sight = Mathf.CeilToInt(Mathf.Max(baseRadius * turretFactor, 3f)));
			return result;
		}
		Verb verb = turret.AttackVerb;
		if (verb != null)
		{
			result.sight = Mathf.CeilToInt(verb.EffectiveRange);
			result.scan = Mathf.CeilToInt(verb.EffectiveRange);
		}
		return result;
	}

	private static SightGrid.ISightRadius GetSightRadius_Sighter(ThingComp_Sighter sighter)
	{
		SightGrid.ISightRadius result = default(SightGrid.ISightRadius);
		result.sight = sighter.SightRadius;
		result.scan = result.sight;
		return result;
	}

	private static float GetFogRadius(Thing thing, float sightRadius)
	{
		Pawn pawn = thing as Pawn;
		if (pawn == null)
		{
			CompMannable mannable = thing.GetComp_Fast<CompMannable>();
			if (mannable != null)
			{
				pawn = mannable.ManningPawn;
			}
		}
		if (pawn != null)
		{
			if (pawn.Downed)
			{
				return 3f;
			}
			float vision = Maths.Sqr(pawn.health.capacities?.GetLevel(PawnCapacityDefOf.Sight) ?? 1f);
			float consciousness = Maths.Sqr(pawn.health.capacities?.GetLevel(PawnCapacityDefOf.Consciousness) ?? 1f);
			float hearing = Mathf.Lerp(0.8f, 1f, pawn.health.capacities?.GetLevel(PawnCapacityDefOf.Hearing) ?? 1f);
			float rest = Mathf.Lerp(0.4f, 1f, (pawn.needs?.rest == null) ? 1f : NeedCompatExtras.GetCurLevel(pawn.needs.rest));
			float mul = Mathf.Clamp(Maths.Min(rest, Maths.Min(hearing, vision, consciousness)) * 0.8f + Maths.Max(rest, Maths.Max(hearing, vision, consciousness)) * 0.2f, 0.15f, 2.5f);
			return Maths.Max(Maths.Max(sightRadius, 10f) * mul, 3f);
		}
		return sightRadius;
	}

	internal static float GetNightVisionLutReduction(Thing thing)
	{
		if (thing == null)
		{
			return 0f;
		}
		Pawn pawn = thing as Pawn;
		if (pawn == null && thing is Building_Turret turret)
		{
			CompMannable mannable = turret.GetComp_Fast<CompMannable>();
			if (mannable != null)
			{
				pawn = mannable.ManningPawn;
			}
		}
		return GetNightVisionEfficiency(pawn);
	}

	private static float GetNightVisionEfficiency(Pawn pawn)
	{
		if (pawn == null)
		{
			return 0f;
		}
		EnsureNightVisionStatDefs();
		float bestEfficiency = 0f;
		bool foundStat = false;
		if (cachedNightVisionEfficiencyStat != null)
		{
			bestEfficiency = Mathf.Max(bestEfficiency, pawn.GetStatValue(cachedNightVisionEfficiencyStat));
			foundStat = true;
		}
		if (cachedNightVisionEfficiencyApparelStat != null)
		{
			bestEfficiency = Mathf.Max(bestEfficiency, pawn.GetStatValue(cachedNightVisionEfficiencyApparelStat));
			foundStat = true;
		}
		if (!foundStat)
		{
			return 0f;
		}
		return Mathf.Clamp01(bestEfficiency);
	}

	private static void EnsureNightVisionStatDefs()
	{
		if (!nightVisionStatsResolved)
		{
			nightVisionStatsResolved = true;
			cachedNightVisionEfficiencyStat = DefDatabase<StatDef>.GetNamedSilentFail("NightVisionEfficiency");
			cachedNightVisionEfficiencyApparelStat = DefDatabase<StatDef>.GetNamedSilentFail("NightVisionEfficiency_Apparel");
		}
	}

	private static float GetMinimumSightRadiusForDefeatSensitiveMap(Pawn pawn)
	{
		Map map = pawn?.MapHeld;
		if (map == null)
		{
			return 0f;
		}
		if (map.IsPlayerHome)
		{
			return 0f;
		}
		Faction faction = pawn.Faction;
		if (faction == null || !faction.IsPlayerSafe())
		{
			return 0f;
		}
		MapGeneratorDef generatorDef = map.generatorDef;
		if (generatorDef != null && generatorDef.defeatRequiresCantReachUnfogged)
		{
			return 8f;
		}
		return 0f;
	}

	public static void ClearCache()
	{
	}
}
