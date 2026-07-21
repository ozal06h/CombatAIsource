using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace CombatAI.Patches;

public static class JobGiver_AIGotoNearestHostile_Patch
{
	[HarmonyPatch]
	private static class JobGiver_AIGotoNearestHostile_TryGiveJob_Patch
	{
		private static MethodInfo TargetMethod()
		{
			return AccessTools.Method(typeof(JobGiver_AIGotoNearestHostile), "TryGiveJob", new Type[1] { typeof(Pawn) }, (Type[])null);
		}

		public static bool Prefix(Pawn pawn, ref Job __result)
		{
			if (pawn.TryGetSightReader(out var reader))
			{
				Thing nearestEnemy = null;
				TraverseParms parms = default(TraverseParms);
				parms.pawn = pawn;
				parms.canBashDoors = pawn.Faction == null || pawn.HostileTo(pawn.Map.ParentFaction);
				parms.canBashFences = !pawn.RaceProps.Animal && parms.canBashDoors;
				parms.mode = TraverseMode.PassDoors;
				parms.maxDanger = Danger.Deadly;
				RegionFlooder.Flood(pawn.Position, pawn.mindState.enemyTarget?.Position ?? IntVec3.Invalid, pawn.Map, delegate(Region region, int score, int depth)
				{
					if (reader.GetRegionAbsVisibilityToEnemies(region) > 0)
					{
						List<Thing> list = region.ListerThings.ThingsInGroup(ThingRequestGroup.Pawn);
						if (list != null)
						{
							for (int i = 0; i < list.Count; i++)
							{
								Thing thing = list[i];
								if (thing is IAttackTarget attackTarget && !attackTarget.ThreatDisabled(pawn) && AttackTargetFinder.IsAutoTargetable(attackTarget) && thing.HostileTo(pawn) && (!(thing is Pawn pawn2) || pawn2.IsCombatant()) && pawn.CanReach(thing, PathEndMode.InteractionCell, Danger.Deadly, canBashDoors: true, canBashFences: true, TraverseMode.PassDoors))
								{
									nearestEnemy = thing;
									return true;
								}
							}
						}
					}
					return false;
				}, (Region region) => region.Allows(parms, isDestination: false), (Region region) => Maths.Min(reader.GetRegionAbsVisibilityToEnemies(region), 8f * Finder.P50) * 10f, null, 0, 512);
				if (nearestEnemy != null && pawn.CanReach(nearestEnemy, PathEndMode.InteractionCell, Danger.Deadly, canBashDoors: true, canBashFences: true, TraverseMode.PassDoors))
				{
					Job job = JobMaker.MakeJob(JobDefOf.Goto, nearestEnemy);
					job.canBashDoors = pawn.Faction == null || pawn.HostileTo(pawn.Map.ParentFaction);
					job.canBashFences = !pawn.RaceProps.Animal && job.canBashDoors;
					job.checkOverrideOnExpire = true;
					job.expiryInterval = 500;
					job.collideWithPawns = true;
					__result = job;
					return false;
				}
			}
			return true;
		}
	}
}
