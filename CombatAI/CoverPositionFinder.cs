using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace CombatAI;

[StaticConstructorOnStartup]
public static class CoverPositionFinder
{
	private static int checks;

	private static int checksSkipped;

	private static readonly CellMetrics metric_cover;

	private static readonly CellMetrics metric_coverPath;

	private static readonly CellMetrics metric_retreat;

	private static readonly CellMetrics metric_retreatPath;

	private static readonly CellMetrics metric_duck;

	private static readonly CellMetrics metric_duckPath;

	private static readonly List<Func<IntVec3, bool>> enemyVerbs;

	private static readonly Dictionary<IntVec3, IntVec3> parentTree;

	private static readonly Dictionary<IntVec3, float> scores;

	static CoverPositionFinder()
	{
		checks = 0;
		checksSkipped = 0;
		metric_cover = new CellMetrics();
		metric_coverPath = new CellMetrics();
		metric_retreat = new CellMetrics();
		metric_retreatPath = new CellMetrics();
		metric_duck = new CellMetrics();
		metric_duckPath = new CellMetrics();
		enemyVerbs = new List<Func<IntVec3, bool>>();
		parentTree = new Dictionary<IntVec3, IntVec3>(512);
		scores = new Dictionary<IntVec3, float>(512);
		metric_cover.Add("visibilityEnemies", (SightTracker.SightReader reader, IntVec3 cell) => reader.GetVisibilityToEnemies(cell), 0.25f);
		metric_cover.Add("threat", (SightTracker.SightReader reader, IntVec3 cell) => reader.GetThreat(cell), 0.25f);
		metric_coverPath.Add("visibilityEnemies", (SightTracker.SightReader reader, IntVec3 cell) => reader.GetVisibilityToEnemies(cell), 4f);
		metric_coverPath.Add("traverse", (Map map, IntVec3 cell) => ((float?)cell.GetEdifice(map)?.def.pathCost / 22f).GetValueOrDefault() + ((float?)cell.GetTerrain(map)?.pathCost / 22f).GetValueOrDefault(), 1f, comperative: false);
		metric_coverPath.Add("visibilityFriendlies", (SightTracker.SightReader reader, IntVec3 cell) => reader.GetVisibilityToFriendlies(cell), -0.05f);
		metric_retreat.Add("visibilityEnemies", (SightTracker.SightReader reader, IntVec3 cell) => reader.GetVisibilityToEnemies(cell));
		metric_retreat.Add("threat", (SightTracker.SightReader reader, IntVec3 cell) => reader.GetThreat(cell), 0.25f);
		metric_retreat.Add("visibilityFriendlies", (SightTracker.SightReader reader, IntVec3 cell) => reader.GetVisibilityToFriendlies(cell), -0.1f);
		metric_retreatPath.Add("visibilityEnemies", (SightTracker.SightReader reader, IntVec3 cell) => reader.GetVisibilityToEnemies(cell), 4f);
		metric_retreatPath.Add("traverse", (Map map, IntVec3 cell) => ((float?)cell.GetEdifice(map)?.def.pathCost / 22f).GetValueOrDefault() + ((float?)cell.GetTerrain(map)?.pathCost / 22f).GetValueOrDefault(), 1f, comperative: false);
		metric_retreatPath.Add("visibilityFriendlies", (SightTracker.SightReader reader, IntVec3 cell) => reader.GetVisibilityToFriendlies(cell), -0.05f);
		metric_retreatPath.Add("danger", (AvoidanceTracker.AvoidanceReader reader, IntVec3 cell) => reader.GetDanger(cell), 0.05f);
		metric_duck.Add("visibilityEnemies", (SightTracker.SightReader reader, IntVec3 cell) => reader.GetVisibilityToEnemies(cell), 0.25f);
		metric_duck.Add("threat", (SightTracker.SightReader reader, IntVec3 cell) => reader.GetThreat(cell), 0.25f);
		metric_duckPath.Add("visibilityEnemies", (SightTracker.SightReader reader, IntVec3 cell) => reader.GetVisibilityToEnemies(cell), 4f);
		metric_duckPath.Add("traverse", (Map map, IntVec3 cell) => ((float?)cell.GetEdifice(map)?.def.pathCost / 22f).GetValueOrDefault() + ((float?)cell.GetTerrain(map)?.pathCost / 22f).GetValueOrDefault(), 1f, comperative: false);
		metric_duckPath.Add("visibilityFriendlies", (SightTracker.SightReader reader, IntVec3 cell) => reader.GetVisibilityToFriendlies(cell), -0.05f);
	}

	public static bool TryFindCoverPosition(CoverPositionRequest request, out IntVec3 coverCell, Action<IntVec3, float> callback = null)
	{
		checks = 0;
		checksSkipped = 0;
		request.caster.TryGetSightReader(out var sightReader);
		request.caster.TryGetAvoidanceReader(out var avoidanceReader);
		if (sightReader == null || avoidanceReader == null)
		{
			coverCell = IntVec3.Invalid;
			return false;
		}
		Map map = request.caster.Map;
		Pawn caster = request.caster;
		sightReader.armor = caster.GetArmorReport();
		if (request.locus == IntVec3.Zero)
		{
			request.locus = request.caster.Position;
			request.maxRangeFromLocus = request.maxRangeFromCaster;
		}
		if (request.maxRangeFromLocus == 0f)
		{
			request.maxRangeFromLocus = float.MaxValue;
		}
		enemyVerbs.Clear();
		int enemiesWarmingUp = 0;
		if (request.majorThreats != null)
		{
			for (int i = 0; i < request.majorThreats.Count; i++)
			{
				Verb verb = request.majorThreats[i].TryGetAttackVerb();
				if (verb != null && !verb.IsMeleeAttack)
				{
					enemyVerbs.Add(GetCanHitTargetFunc(request.majorThreats[i], verb));
					if (verb.WarmingUp || verb.Bursting)
					{
						enemiesWarmingUp++;
					}
				}
			}
		}
		metric_cover.Begin(map, sightReader, avoidanceReader, request.locus);
		metric_coverPath.Begin(map, sightReader, avoidanceReader, request.locus);
		IntVec3 dutyDest = caster.TryGetNextDutyDest(request.maxRangeFromCaster);
		InterceptorTracker interceptors = map.GetComp_Fast<MapComponent_CombatAI>().interceptors;
		float maxDistSqr = request.maxRangeFromLocus * request.maxRangeFromLocus;
		CellFlooder flooder = map.GetCellFlooder();
		IntVec3 enemyLoc = request.target.Cell;
		IntVec3 bestCell = IntVec3.Invalid;
		float bestCellVisibility = 100000000f;
		float bestCellScore = 100000000f;
		float effectiveRange = ((request.verb != null && request.verb.EffectiveRange > 0f) ? (request.verb.EffectiveRange * 0.8f) : (-1f));
		float rootDutyDestDist = (dutyDest.IsValid ? dutyDest.DistanceTo(caster.Position) : (-1f));
		flooder.Flood(request.locus, delegate(CellFlooder.Node node)
		{
			if ((request.verb == null || (!((float)sightReader.GetNearestEnemy(node.cell).DistanceToSquared(enemyLoc) > Maths.Sqr(effectiveRange)) && request.verb.CanHitTargetFrom(node.cell, enemyLoc))) && !(maxDistSqr < (float)request.locus.DistanceToSquared(node.cell)) && map.reservationManager.CanReserve(caster, node.cell))
			{
				float num = (node.dist - node.distAbs) / (node.distAbs + 1f) * 2f - (float)(interceptors.grid.Get(node.cell) * 2) + metric_cover.Score(node.cell);
				if (node.cell == request.locus)
				{
					num += (float)enemiesWarmingUp / 10f;
				}
				if (rootDutyDestDist > 0f)
				{
					num += Mathf.Clamp(((float)Maths.Sqrt_Fast(dutyDest.DistanceToSquared(node.cell), 3) - rootDutyDestDist) * 0.25f, -1f, 1f);
				}
				if (effectiveRange > 0f)
				{
					num += 2f * Mathf.Abs(effectiveRange - (float)Maths.Sqrt_Fast(node.cell.DistanceToSquared(enemyLoc), 5)) / effectiveRange;
				}
				if (enemyVerbs.Count > 0)
				{
					for (int j = 0; j < enemyVerbs.Count; j++)
					{
						if (enemyVerbs[j](node.cell))
						{
							num += 1f;
						}
					}
				}
				if (bestCellScore - num >= 0.05f)
				{
					float visibilityToEnemies = sightReader.GetVisibilityToEnemies(node.cell);
					if (visibilityToEnemies < bestCellVisibility)
					{
						bestCellScore = num;
						bestCellVisibility = visibilityToEnemies;
						bestCell = node.cell;
					}
				}
				if (callback != null)
				{
					callback(node.cell, num);
				}
				if (num > 5000f)
				{
					Log.Message($"cell {node.cell} has exploding val {num} {Maths.Sqrt_Fast(dutyDest.DistanceToSquared(node.cell), 3)} {Maths.Sqrt_Fast(node.cell.DistanceToSquared(enemyLoc), 3)}, ");
					metric_cover.Print(node.cell);
				}
			}
		}, delegate(IntVec3 cell)
		{
			float num = metric_coverPath.Score(cell);
			if (num > 5000f)
			{
				Log.Message($"cell path {cell} has exploding val {num}");
				metric_coverPath.Print(cell);
			}
			return num - (float)(int)interceptors.grid.Get(cell);
		}, (IntVec3 cell) => (request.validator == null || request.validator(cell)) && cell.WalkableBy(map, caster), (int)Maths.Min(request.maxRangeFromLocus, 30f));
		coverCell = bestCell;
		return bestCell.IsValid;
	}

	public static bool TryFindRetreatPosition(CoverPositionRequest request, out IntVec3 coverCell, Action<IntVec3, float> callback = null)
	{
		checks = 0;
		checksSkipped = 0;
		request.caster.TryGetSightReader(out var sightReader);
		request.caster.TryGetAvoidanceReader(out var avoidanceReader);
		if (sightReader == null || avoidanceReader == null)
		{
			coverCell = IntVec3.Invalid;
			return false;
		}
		Map map = request.caster.Map;
		Pawn caster = request.caster;
		sightReader.armor = caster.GetArmorReport();
		if (request.locus == IntVec3.Zero)
		{
			request.locus = request.caster.Position;
			request.maxRangeFromLocus = request.maxRangeFromCaster;
		}
		if (request.maxRangeFromLocus == 0f)
		{
			request.maxRangeFromLocus = float.MaxValue;
		}
		enemyVerbs.Clear();
		int enemiesWarmingUp = 0;
		if (request.majorThreats != null)
		{
			for (int i = 0; i < request.majorThreats.Count; i++)
			{
				Verb verb = request.majorThreats[i].TryGetAttackVerb();
				if (verb != null && !verb.IsMeleeAttack)
				{
					enemyVerbs.Add(GetCanHitTargetFunc(request.majorThreats[i], verb));
					if (verb.WarmingUp || verb.Bursting)
					{
						enemiesWarmingUp++;
					}
				}
			}
		}
		parentTree.Clear();
		scores.Clear();
		metric_retreat.Begin(map, sightReader, avoidanceReader, request.locus);
		metric_retreatPath.Begin(map, sightReader, avoidanceReader, request.locus);
		IntVec3 dutyDest = caster.TryGetNextDutyDest(request.maxRangeFromCaster);
		float rootDutyDestDist = (dutyDest.IsValid ? dutyDest.DistanceTo(request.locus) : (-1f));
		IntVec3 enemyLoc = request.target.Cell;
		InterceptorTracker interceptors = map.GetComp_Fast<MapComponent_CombatAI>().interceptors;
		float adjustedMaxDist = request.maxRangeFromLocus * 2f;
		float adjustedMaxDistSqr = adjustedMaxDist * adjustedMaxDist;
		CellFlooder flooder = map.GetCellFlooder();
		IntVec3 bestCell = IntVec3.Invalid;
		float bestCellDist = 0f;
		float bestCellScore = 100000000f;
		flooder.Flood(request.locus, delegate(CellFlooder.Node node)
		{
			parentTree[node.cell] = node.parent;
			if (!(adjustedMaxDistSqr < (float)request.locus.DistanceToSquared(node.cell)) && map.reservationManager.CanReserve(caster, node.cell))
			{
				float num = (node.dist - node.distAbs) / (node.distAbs + 1f) - (float)(int)interceptors.grid.Get(node.cell) + metric_retreat.Score(node.cell);
				if (node.cell == request.locus)
				{
					num += (float)enemiesWarmingUp / 10f;
				}
				float num2 = node.cell.DistanceToSquared(enemyLoc);
				if (bestCellScore - num >= 0.05f && num2 > bestCellDist)
				{
					bestCellScore = num;
					bestCellDist = num2;
					bestCell = node.cell;
				}
				if (callback != null)
				{
					callback(node.cell, num);
				}
				scores[node.cell] = num;
			}
		}, delegate(IntVec3 ıntVec)
		{
			float num = metric_retreatPath.Score(ıntVec) - (float)(int)interceptors.grid.Get(ıntVec);
			if (enemyVerbs.Count > 0)
			{
				for (int j = 0; j < enemyVerbs.Count; j++)
				{
					if (enemyVerbs[j](ıntVec))
					{
						num += 1f;
					}
				}
			}
			return num;
		}, (IntVec3 ıntVec) => (request.validator == null || request.validator(ıntVec)) && ıntVec.WalkableBy(map, caster), (int)Maths.Min(adjustedMaxDist, 45f));
		if (!bestCell.IsValid)
		{
			coverCell = IntVec3.Invalid;
			return false;
		}
		int distSqr = Mathf.CeilToInt(request.maxRangeFromLocus * request.maxRangeFromLocus);
		if (bestCellDist > (float)distSqr)
		{
			IntVec3 cell = bestCell;
			IntVec3 parent;
			while (parentTree.TryGetValue(cell, out parent) && parent != cell && parent.DistanceToSquared(request.locus) > distSqr)
			{
				cell = parent;
			}
			bestCell = cell;
		}
		coverCell = bestCell;
		return bestCell.IsValid;
	}

	public static bool TryFindDuckPosition(CoverPositionRequest request, out IntVec3 coverCell, Action<IntVec3, float> callback = null)
	{
		checks = 0;
		checksSkipped = 0;
		request.caster.TryGetSightReader(out var sightReader);
		request.caster.TryGetAvoidanceReader(out var avoidanceReader);
		if (sightReader == null || avoidanceReader == null)
		{
			coverCell = IntVec3.Invalid;
			return false;
		}
		Map map = request.caster.Map;
		Pawn caster = request.caster;
		sightReader.armor = caster.GetArmorReport();
		if (request.locus == IntVec3.Zero)
		{
			request.locus = request.caster.Position;
			request.maxRangeFromLocus = request.maxRangeFromCaster;
		}
		if (request.maxRangeFromLocus == 0f)
		{
			request.maxRangeFromLocus = float.MaxValue;
		}
		enemyVerbs.Clear();
		int enemiesWarmingUp = 0;
		if (request.majorThreats != null)
		{
			for (int i = 0; i < request.majorThreats.Count; i++)
			{
				Verb verb = request.majorThreats[i].TryGetAttackVerb();
				if (verb != null && !verb.IsMeleeAttack)
				{
					enemyVerbs.Add(GetCanHitTargetFunc(request.majorThreats[i], verb));
					if (verb.WarmingUp || verb.Bursting)
					{
						enemiesWarmingUp++;
					}
				}
			}
		}
		if (enemyVerbs.Count == 0)
		{
			Log.Warning("TryFindDuckPosition got no major threats nor a target thing. Locs num is 0.");
			coverCell = IntVec3.Invalid;
			return false;
		}
		metric_duck.Begin(map, sightReader, avoidanceReader, request.locus);
		metric_duckPath.Begin(map, sightReader, avoidanceReader, request.locus);
		IntVec3 dutyDest = caster.TryGetNextDutyDest(request.maxRangeFromCaster);
		float rootDutyDestDist = (dutyDest.IsValid ? dutyDest.DistanceTo(request.locus) : (-1f));
		InterceptorTracker interceptors = map.GetComp_Fast<MapComponent_CombatAI>().interceptors;
		float maxDistSqr = request.maxRangeFromLocus * request.maxRangeFromLocus;
		CellFlooder flooder = map.GetCellFlooder();
		IntVec3 bestCell = IntVec3.Invalid;
		float bestCellScore = 100000000f;
		float rootVis = sightReader.GetVisibilityToEnemies(request.locus);
		float rootThreat = sightReader.GetThreat(request.locus);
		int bestVisibleTo = 256;
		flooder.Flood(request.locus, delegate(CellFlooder.Node node)
		{
			if (!(maxDistSqr < (float)request.locus.DistanceToSquared(node.cell)) && map.reservationManager.CanReserve(caster, node.cell))
			{
				float num = (node.dist - node.distAbs) / (node.distAbs + 1f) - (float)(interceptors.grid.Get(node.cell) * 2) + metric_duck.Score(node.cell);
				int num2 = 0;
				for (int j = 0; j < enemyVerbs.Count; j++)
				{
					if (enemyVerbs[j](node.cell))
					{
						num += 1f;
						num2++;
					}
				}
				if (node.cell == request.locus)
				{
					num += (float)enemiesWarmingUp / 5f;
				}
				if (bestCellScore - num >= 0.05f && num2 <= bestVisibleTo)
				{
					bestCellScore = num;
					bestCell = node.cell;
					bestVisibleTo = num2;
				}
				if (callback != null)
				{
					callback(node.cell, num);
				}
			}
		}, (IntVec3 cell) => metric_duckPath.Score(cell) - (float)(int)interceptors.grid.Get(cell), (IntVec3 cell) => (request.validator == null || request.validator(cell)) && cell.WalkableBy(map, caster), (int)Maths.Min(request.maxRangeFromLocus, 30f));
		coverCell = bestCell;
		if (bestCell.IsValid)
		{
			return bestVisibleTo == 0;
		}
		return false;
	}

	private static Func<IntVec3, bool> GetCanHitTargetFunc(Thing thing, Verb verb)
	{
		IntVec3 position = thing.Position;
		if (thing.Map.Sight().TryGetReader(thing, out var reader))
		{
			ulong thingFlags = thing.GetThingFlags();
			float minDistSqr = Maths.Min(reader.GetNearestEnemy(position).DistanceToSquared(position), Maths.Sqr(verb.EffectiveRange + 5f));
			return delegate(IntVec3 cell)
			{
				if ((float)cell.DistanceToSquared(position) < minDistSqr && (reader.GetDynamicFriendlyFlags(cell) & thingFlags) != 0L)
				{
					checks++;
					return verb.CanHitTarget(cell);
				}
				checksSkipped++;
				return false;
			};
		}
		float minDistSqr2 = Maths.Sqr(verb.EffectiveRange);
		return delegate(IntVec3 cell)
		{
			if ((float)cell.DistanceToSquared(position) < minDistSqr2)
			{
				checks++;
				return verb.CanHitTarget(cell);
			}
			checksSkipped++;
			return false;
		};
	}
}
