using System.Reflection;
using CombatAI.Comps;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace CombatAI.Patches;

public static class JobDriver_Wait_Patch
{
	[HarmonyPatch(typeof(JobDriver_Wait), "MakeNewToils")]
	private static class JobDriver_Wait_MakeNewToils_Patch
	{
		public static void Postfix(JobDriver_Wait __instance)
		{
			if (!__instance.job.Is(JobDefOf.Wait_Combat))
			{
				return;
			}
			if (__instance.pawn.Faction.IsPlayerSafe())
			{
				ThingComp_CombatAI comp = __instance.pawn.GetComp<ThingComp_CombatAI>();
				if (comp == null || !comp.IsAIAutoControlled)
				{
					return;
				}
			}
			if (__instance.job.targetC.IsValid)
			{
				__instance.rotateToFace = TargetIndex.C;
			}
			__instance.AddFailCondition(delegate
			{
				int num = 0;
				try
				{
					num = (int)(fStartTick?.GetValue(__instance) ?? ((object)0));
				}
				catch
				{
				}
				if (!__instance.pawn.IsHashIntervalTick(30) || GenTicks.TicksGame - num < 30)
				{
					return false;
				}
				Verb verb = __instance.job.verbToUse ?? __instance.pawn.CurrentEffectiveVerb;
				if (verb != null && !verb.WarmingUp && !verb.Bursting)
				{
					if (__instance.pawn.Faction.IsPlayerSafe())
					{
						ThingComp_CombatAI comp2 = __instance.pawn.GetComp<ThingComp_CombatAI>();
						if (comp2 == null || !comp2.IsAIAutoControlled)
						{
							goto IL_00bc;
						}
					}
					LocalTargetInfo targ = LocalTargetInfo.Invalid;
					try
					{
						if (fVerbCurrentTarget?.GetValue(verb) is LocalTargetInfo { IsValid: not false } localTargetInfo)
						{
							targ = localTargetInfo;
						}
					}
					catch
					{
					}
					if (!targ.IsValid)
					{
						Thing thing = __instance.pawn.mindState?.enemyTarget;
						targ = ((thing != null) ? ((LocalTargetInfo)thing) : LocalTargetInfo.Invalid);
					}
					if (targ.IsValid)
					{
						if (targ.Thing is Pawn { Dead: false, Downed: false } pawn)
						{
							if (verb.CanHitTarget(PawnPathUtility.GetMovingShiftedPosition(pawn, 60f)))
							{
								return false;
							}
						}
						else if (verb.CanHitTarget(targ))
						{
							return false;
						}
						return true;
					}
					return __instance.job.endIfCantShootTargetFromCurPos;
				}
				goto IL_00bc;
				IL_00bc:
				return false;
			});
		}
	}

	private static readonly FieldInfo fStartTick = AccessTools.Field(typeof(JobDriver), "startTick");

	private static readonly FieldInfo fVerbCurrentTarget = AccessTools.Field(typeof(Verb), "currentTarget");
}
