using Verse;
using Verse.AI;

namespace CombatAI;

public class ThinkNode_ConditionalSight : ThinkNode_Conditional
{
	private bool fallback = true;

	private int visibilityToEnemies;

	protected override bool Satisfied(Pawn pawn)
	{
		if (pawn.TryGetSightReader(out var reader))
		{
			return reader.GetVisibilityToEnemies(pawn.Position) <= (float)visibilityToEnemies;
		}
		return fallback;
	}

	public override ThinkNode DeepCopy(bool resolve = true)
	{
		ThinkNode_ConditionalSight obj = (ThinkNode_ConditionalSight)base.DeepCopy(resolve);
		obj.fallback = fallback;
		obj.visibilityToEnemies = visibilityToEnemies;
		return obj;
	}
}
