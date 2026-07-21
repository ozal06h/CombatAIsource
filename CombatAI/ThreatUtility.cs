using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace CombatAI;

public static class ThreatUtility
{
	public static void CalculateThreat(Pawn selPawn, List<Thing> inEnemies, out float possibleDmg, out float possibleDmgDistance, out float possibleDmgWarmup, out Thing nearestEnemy, out float nearestEnemyDist, out Pawn nearestEnemyMelee, out float nearestEnemyMeleeDist, ref int progress)
	{
		CalculateThreat(selPawn, inEnemies, selPawn.GetArmorReport(), null, null, out possibleDmg, out possibleDmgDistance, out possibleDmgWarmup, out nearestEnemy, out nearestEnemyDist, out nearestEnemyMelee, out nearestEnemyMeleeDist, ref progress);
	}

	public static void CalculateThreat(Pawn selPawn, List<Thing> inEnemies, ArmorReport inArmorReport, List<Thing> outEnemiesRanged, List<Thing> outEnemiesMelee, out float possibleDmg, out float possibleDmgDistance, out float possibleDmgWarmup, out Thing nearestEnemy, out float nearestEnemyDist, out Pawn nearestEnemyMelee, out float nearestEnemyMeleeDist, ref int progress)
	{
		nearestEnemyDist = 1000000f;
		nearestEnemy = null;
		nearestEnemyMeleeDist = 1000000f;
		nearestEnemyMelee = null;
		IntVec3 selPos = selPawn.Position;
		possibleDmg = 0f;
		possibleDmgWarmup = 0f;
		possibleDmgDistance = 0f;
		for (int i = 0; i < inEnemies.Count; i++)
		{
			Thing enemy = inEnemies[i];
			progress = 80;
			if (GetEnemyAttackTargetId(enemy) != selPawn.thingIDNumber)
			{
				continue;
			}
			DamageReport damageReport = DamageUtility.GetDamageReport(enemy);
			Pawn enemyPawn = enemy as Pawn;
			if (!damageReport.IsValid)
			{
				continue;
			}
			if (enemyPawn != null)
			{
				Pawn_MindState mindState = enemyPawn.mindState;
				if (mindState == null || mindState.MeleeThreatStillThreat)
				{
					continue;
				}
			}
			float dist = ((enemyPawn == null) ? selPawn.DistanceTo_Fast(enemy) : selPos.DistanceTo_Fast(PawnPathUtility.GetMovingShiftedPosition(enemyPawn, 120f)));
			if (dist < nearestEnemyDist)
			{
				nearestEnemyDist = dist;
				nearestEnemy = enemy;
			}
			if (!damageReport.primaryIsRanged)
			{
				if (dist < nearestEnemyMeleeDist)
				{
					nearestEnemyMeleeDist = dist;
					nearestEnemyMelee = enemyPawn;
				}
				outEnemiesMelee?.Add(enemy);
			}
			progress = 81;
			float damage = damageReport.SimulatedDamage(inArmorReport);
			if (!damageReport.primaryIsRanged)
			{
				damage *= (5f - Mathf.Clamp(Maths.Sqrt_Fast(dist * dist, 4), 0f, 5f)) / 5f;
			}
			possibleDmg += damage;
			possibleDmgDistance += dist;
			if (damageReport.primaryIsRanged)
			{
				possibleDmgWarmup += damageReport.primaryVerbProps.warmupTime;
				outEnemiesRanged?.Add(enemy);
			}
			progress = 82;
		}
	}

	internal static int GetEnemyAttackTargetId(Thing enemy)
	{
		if (!TKVCache<Thing, LocalTargetInfo, int>.TryGet(enemy, out var attackTarget, 15) || attackTarget == -1)
		{
			Verb enemyVerb;
			try
			{
				enemyVerb = enemy.TryGetAttackVerb();
			}
			catch
			{
				return -1;
			}
			if (enemyVerb == null || enemyVerb is Verb_CastPsycast || enemyVerb is Verb_CastAbility)
			{
				attackTarget = -1;
			}
			else
			{
				if (!enemyVerb.IsMeleeAttack)
				{
					LocalTargetInfo currentTarget = enemyVerb.CurrentTarget;
					if (currentTarget.IsValid && currentTarget.HasThing && ((enemyVerb.WarmingUp && enemyVerb.WarmupTicksLeft < 60) || enemyVerb.Bursting))
					{
						attackTarget = enemyVerb.CurrentTarget.Thing.thingIDNumber;
						goto IL_00e5;
					}
				}
				attackTarget = ((!enemyVerb.IsMeleeAttack || !(enemy is Pawn enemyPawn) || !enemyPawn.CurJobDef.Is(JobDefOf.AttackMelee) || !enemyPawn.CurJob.targetA.IsValid) ? (-1) : enemyPawn.CurJob.targetA.Thing.thingIDNumber);
			}
			goto IL_00e5;
		}
		goto IL_00ec;
		IL_00e5:
		TKVCache<Thing, LocalTargetInfo, int>.Put(enemy, attackTarget);
		goto IL_00ec;
		IL_00ec:
		return attackTarget;
	}
}
