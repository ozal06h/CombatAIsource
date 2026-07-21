using CombatAI.Comps;
using Verse;
using Verse.AI;

namespace CombatAI;

public class ThinkNode_ConditionalReacted : ThinkNode_Conditional
{
	private bool fallback = true;

	private int ticks;

	protected override bool Satisfied(Pawn pawn)
	{
		ThingComp_CombatAI comp = pawn.GetComp_Fast<ThingComp_CombatAI>();
		if (comp != null && comp.data != null)
		{
			if (!comp.data.InterruptedRecently(ticks))
			{
				return comp.data.RetreatedRecently(ticks);
			}
			return true;
		}
		return fallback;
	}

	public override ThinkNode DeepCopy(bool resolve = true)
	{
		ThinkNode_ConditionalReacted obj = (ThinkNode_ConditionalReacted)base.DeepCopy(resolve);
		obj.ticks = ticks;
		obj.fallback = fallback;
		return obj;
	}
}
