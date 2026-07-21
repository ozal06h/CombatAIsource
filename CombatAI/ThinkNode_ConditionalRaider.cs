using RimWorld;
using Verse;
using Verse.AI;

namespace CombatAI;

public class ThinkNode_ConditionalRaider : ThinkNode_Conditional
{
	protected override bool Satisfied(Pawn pawn)
	{
		if (pawn.Map.ParentFaction != null)
		{
			return pawn.HostileTo(pawn.Map.ParentFaction);
		}
		return false;
	}
}
