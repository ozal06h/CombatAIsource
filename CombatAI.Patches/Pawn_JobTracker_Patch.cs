using System.Collections.Generic;
using CombatAI.Compatibility;
using CombatAI.Comps;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace CombatAI.Patches;

public class Pawn_JobTracker_Patch
{
	[HarmonyPatch(typeof(Pawn_JobTracker), "TryTakeOrderedJob")]
	public static class Pawn_JobTracker_TryTakeOrderedJob_Patch
	{
		public static void Postfix(Pawn_JobTracker __instance)
		{
			Pawn __pawn = CompatHelpers.GetPawn(__instance);
			if (__pawn != null && __pawn.Faction.IsPlayerSafe())
			{
				ThingComp_CombatAI comp = __pawn.GetComp<ThingComp_CombatAI>();
				if (comp != null)
				{
					comp.forcedTarget = LocalTargetInfo.Invalid;
				}
			}
		}
	}

	[HarmonyPatch(typeof(Pawn_JobTracker), "StartJob")]
	public static class Pawn_StartJob_Patch
	{
		public static void Postfix(Pawn_JobTracker __instance, Job newJob, JobCondition lastJobEndCondition, ThinkNode jobGiver, bool cancelBusyStances)
		{
			Pawn __pawn2 = CompatHelpers.GetPawn(__instance);
			if (!Finder.Settings.Debug_LogJobs || !Finder.Settings.Debug || __pawn2 == null || newJob == null)
			{
				return;
			}
			ThingComp_CombatAI comp = __pawn2.GetComp<ThingComp_CombatAI>();
			if (comp != null)
			{
				ThingComp_CombatAI thingComp_CombatAI = comp;
				if (thingComp_CombatAI.jobLogs == null)
				{
					thingComp_CombatAI.jobLogs = new List<JobLog>();
				}
				if (!comp.jobLogs.Any((JobLog j) => j.id == newJob.loadID))
				{
					comp.jobLogs.Insert(0, JobLog.For(__pawn2, newJob, "unknown"));
				}
			}
		}
	}
}
