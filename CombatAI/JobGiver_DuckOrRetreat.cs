using System.Collections.Generic;
using CombatAI.Comps;
using Verse;
using Verse.AI;

namespace CombatAI;

public class JobGiver_DuckOrRetreat : ThinkNode_JobGiver
{
	private int radius = 8;

	protected override Job TryGiveJob(Pawn pawn)
	{
		Verb verb = pawn.TryGetAttackVerb();
		if (verb == null || !verb.IsMeleeAttack)
		{
			ThingComp_CombatAI comp = pawn.AI();
			if (comp != null)
			{
				List<Thing> list = comp.data.BeingTargetedBy;
				if (!list.NullOrEmpty())
				{
					if (!CoverPositionFinder.TryFindDuckPosition(new CoverPositionRequest
					{
						caster = pawn,
						maxRangeFromCaster = radius,
						majorThreats = list,
						checkBlockChance = true
					}, out var cell))
					{
						return null;
					}
					return JobMaker.MakeJob(CombatAI_JobDefOf.CombatAI_Goto_Retreat, cell);
				}
			}
		}
		return null;
	}

	public override ThinkNode DeepCopy(bool resolve = true)
	{
		JobGiver_DuckOrRetreat node = (JobGiver_DuckOrRetreat)base.DeepCopy(resolve);
		node.radius = radius;
		return node;
	}
}
