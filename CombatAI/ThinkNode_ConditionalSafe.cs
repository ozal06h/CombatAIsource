using CombatAI.Comps;
using Verse;
using Verse.AI;

namespace CombatAI;

public class ThinkNode_ConditionalSafe : ThinkNode_Conditional
{
	private bool fallback = true;

	protected override bool Satisfied(Pawn pawn)
	{
		ThingComp_CombatAI comp = pawn.AI();
		if (comp != null && pawn.TryGetSightReader(out var reader))
		{
			if (comp.data.NumEnemies == 0)
			{
				return reader.GetAbsVisibilityToEnemies(pawn.Position) == 0f;
			}
			return false;
		}
		return fallback;
	}

	public override ThinkNode DeepCopy(bool resolve = true)
	{
		ThinkNode_ConditionalSafe obj = (ThinkNode_ConditionalSafe)base.DeepCopy(resolve);
		obj.fallback = fallback;
		return obj;
	}
}
