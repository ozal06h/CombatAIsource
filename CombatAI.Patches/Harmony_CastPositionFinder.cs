using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using CombatAI.Comps;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace CombatAI.Patches;

public static class Harmony_CastPositionFinder
{
	[HarmonyPatch(typeof(JobGiver_AIFightEnemies), "TryFindShootingPosition")]
	public static class JobGiver_AIFightEnemies_TryFindShootingPosition_Patch
	{
		public static void Prefix()
		{
			ai_fightEnemies = true;
		}
	}

	[HarmonyPatch(typeof(CastPositionFinder), "TryFindCastPosition")]
	public static class CastPositionFinder_TryFindCastPosition_Patch
	{
		private static readonly FieldInfo fBestSpotPref = AccessTools.Field(typeof(CastPositionFinder), "bestSpotPref");

		public static void Prefix(ref CastPositionRequest newReq)
		{
			if (ai_fightEnemies)
			{
				ai_fightEnemies = false;
				newReq.maxRangeFromTarget = 0f;
			}
			skipped = true;
			if (newReq.caster != null && Finder.Settings.Caster_Enabled && newReq.target != null && (newReq.maxRangeFromTarget == 0f || newReq.maxRangeFromTarget * newReq.maxRangeFromTarget > (float)newReq.caster.Position.DistanceToSquared(newReq.target.Position)) && newReq.maxRangeFromLocus == 0f && (pawn = newReq.caster) != null)
			{
				RaceProperties raceProps = pawn.RaceProps;
				if (raceProps != null && !raceProps.Animal && (pawn.mindState?.duty == null || (pawn.mindState.duty.def != DutyDefOf.Sapper && pawn.mindState.duty.def != DutyDefOf.Breaching)))
				{
					if (pawn.Faction.IsPlayerSafe())
					{
						ThingComp_CombatAI thingComp_CombatAI = pawn.AI();
						if (thingComp_CombatAI != null && !thingComp_CombatAI.forcedTarget.IsValid)
						{
							goto IL_0296;
						}
					}
					map = newReq.caster?.Map;
					verb = newReq.verb;
					range = verb.EffectiveRange;
					map = pawn.Map;
					avoidanceTracker = pawn.Map.GetComp_Fast<AvoidanceTracker>();
					avoidanceTracker.TryGetReader(pawn, out avoidanceReader);
					dutyDest = pawn.TryGetNextDutyDest(request.maxRangeFromCaster);
					if (avoidanceReader != null)
					{
						grid = map.GetFloatGrid();
						grid.Reset();
						newReq.caster.TryGetSightReader(out sightReader);
						if (sightReader != null)
						{
							sightReader.armor = pawn.GetArmorReport();
							request = newReq;
							interceptors = map.GetComp_Fast<MapComponent_CombatAI>().interceptors;
							warmupTime = verb?.verbProps.warmupTime ?? 1f;
							warmupTime = Mathf.Clamp(warmupTime, 0.5f, 0.8f);
							target = newReq.target;
							targetPosition = target.Position;
							newReq.wantCoverFromTarget = true;
							skipped = false;
							return;
						}
					}
				}
			}
			goto IL_0296;
			IL_0296:
			pawn = null;
			grid = null;
			avoidanceTracker = null;
			avoidanceReader = null;
			sightReader = null;
			verb = null;
			target = null;
			map = null;
			skipped = true;
		}

		public static void Postfix(IntVec3 dest, bool __result)
		{
			if (__result && avoidanceTracker != null)
			{
				avoidanceTracker.Notify_CoverPositionSelected(pawn, dest);
			}
			if (grid != null)
			{
				grid.Reset();
			}
			skipped = true;
			grid = null;
			interceptors = null;
			avoidanceTracker = null;
			avoidanceReader = null;
			sightReader = null;
			pawn = null;
			verb = null;
			target = null;
			map = null;
		}

		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
		{
			List<CodeInstruction> codes = instructions.ToList();
			bool finished = false;
			for (int i = 0; i < codes.Count; i++)
			{
				yield return codes[i];
				if (finished || !CodeInstructionExtensions.OperandIs(codes[i], (MemberInfo)fBestSpotPref))
				{
					continue;
				}
				finished = true;
				for (int j = i + 1; j < codes.Count; j++)
				{
					OpCode op = codes[j].opcode;
					int? localIndex = null;
					if (op == OpCodes.Stloc || op == OpCodes.Stloc_S)
					{
						if (codes[j].operand is LocalBuilder lb)
						{
							localIndex = lb.LocalIndex;
						}
						else if (codes[j].operand is int idx)
						{
							localIndex = idx;
						}
						else if (codes[j].operand is short s)
						{
							localIndex = s;
						}
					}
					else if (op == OpCodes.Stloc_0)
					{
						localIndex = 0;
					}
					else if (op == OpCodes.Stloc_1)
					{
						localIndex = 1;
					}
					else if (op == OpCodes.Stloc_2)
					{
						localIndex = 2;
					}
					else if (op == OpCodes.Stloc_3)
					{
						localIndex = 3;
					}
					if (localIndex.HasValue)
					{
						for (int k = i + 1; k <= j; k++)
						{
							yield return codes[k];
						}
						yield return new CodeInstruction(OpCodes.Ldloc, (object)localIndex.Value);
						yield return new CodeInstruction(OpCodes.Call, (object)AccessTools.Method(typeof(CastPositionFinder_TryFindCastPosition_Patch), "FloodCellRect", (Type[])null, (Type[])null));
						i = j;
						break;
					}
				}
			}
		}

		private static void FloodCellRect(CellRect rect)
		{
			if (skipped || sightReader == null)
			{
				return;
			}
			IntVec3 root = pawn.Position;
			float rootVis = sightReader.GetVisibilityToEnemies(root);
			float rootThreat = sightReader.GetThreat(request.locus);
			Verb verb = Harmony_CastPositionFinder.verb;
			float effectiveRange = ((verb != null && verb.EffectiveRange > 0f) ? Harmony_CastPositionFinder.verb.EffectiveRange : (-1f));
			float rootDutyDestDist = (dutyDest.IsValid ? dutyDest.DistanceTo(pawn.Position) : (-1f));
			map.GetCellFlooder().Flood(root, delegate(CellFlooder.Node node)
			{
				float num = (node.dist - node.distAbs) / (node.distAbs + 1f) * 2f + (sightReader.GetVisibilityToEnemies(node.cell) - rootVis) * 0.5f + Maths.Min(avoidanceReader.GetProximity(node.cell), 2f) + Maths.Min(avoidanceReader.GetDanger(node.cell), 1f) - (float)(interceptors.grid.Get(node.cell) * 4) + (sightReader.GetThreat(node.cell) - rootThreat) * 0.5f;
				if (rootDutyDestDist > 0f)
				{
					num += Mathf.Clamp(((float)Maths.Sqrt_Fast(dutyDest.DistanceToSquared(node.cell), 3) - rootDutyDestDist) * 0.25f, -0.5f, 0.5f);
				}
				if (effectiveRange > 0f)
				{
					num += 2f * Mathf.Abs(effectiveRange - (float)Maths.Sqrt_Fast(node.cell.DistanceToSquared(targetPosition), 5)) / effectiveRange;
				}
				grid[node.cell] = num;
			}, (IntVec3 cell) => (sightReader.GetVisibilityToEnemies(cell) - rootVis) * 2.5f - (float)(int)interceptors.grid.Get(cell) + (sightReader.GetThreat(cell) - rootThreat) * 0.25f, (IntVec3 cell) => rect.Contains(cell) && cell.WalkableBy(map, pawn) && map.reservationManager.CanReserve(pawn, cell), Maths.Max(rect.Height, rect.Width) * 2);
		}
	}

	[HarmonyPatch(typeof(CastPositionFinder), "CastPositionPreference")]
	public static class CastPositionFinder_CastPositionPreference_Patch
	{
		public static void Postfix(IntVec3 c, ref float __result)
		{
			if (!skipped && __result != -1f && sightReader != null)
			{
				if (!grid.IsSet(c))
				{
					__result = -1f;
				}
				else
				{
					__result = __result - grid[c] * Finder.P50 + 1.5f;
				}
			}
		}
	}

	private static bool ai_fightEnemies;

	private static Verb verb;

	private static Pawn pawn;

	private static Thing target;

	private static Map map;

	private static bool skipped;

	private static IntVec3 targetPosition;

	private static IntVec3 dutyDest;

	private static float warmupTime;

	private static float range;

	private static CastPositionRequest request;

	private static ISGrid<float> grid;

	private static InterceptorTracker interceptors;

	private static AvoidanceTracker avoidanceTracker;

	private static AvoidanceTracker.AvoidanceReader avoidanceReader;

	private static SightTracker.SightReader sightReader;
}
