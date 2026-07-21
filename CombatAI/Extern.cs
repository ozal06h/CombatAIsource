using System.Runtime.CompilerServices;
using CombatAI.Comps;
using Prepatcher;
using Verse;

namespace CombatAI;

[LoadIf("zetrith.prepatcher")]
public static class Extern
{
	public static bool active;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ThingComp_CombatAI AI(this Pawn pawn)
	{
		return pawn.GetComp_Fast<ThingComp_CombatAI>();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static CompAttachBase CompAttachBase(this Pawn pawn)
	{
		if (active)
		{
			return CombatAI_CompAttachBase(pawn);
		}
		return pawn.GetComp_Fast<CompAttachBase>();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static MapComponent_CombatAI AI(this Map map)
	{
		return map.GetComp_Fast<MapComponent_CombatAI>();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static SightTracker Sight(this Map map)
	{
		return map.GetComp_Fast<SightTracker>();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static AvoidanceTracker Avoidance(this Map map)
	{
		return map.GetComp_Fast<AvoidanceTracker>();
	}

	[PrepatcherField]
	[InjectComponent]
	private static extern ThingComp_CombatAI CombatAI_ThingComp(Pawn pawn);

	[PrepatcherField]
	[InjectComponent]
	private static extern CompAttachBase CombatAI_CompAttachBase(Pawn pawn);

	[PrepatcherField]
	[InjectComponent]
	private static extern MapComponent_CombatAI CombatAI_MapComp(Map map);

	[PrepatcherField]
	[InjectComponent]
	private static extern SightTracker CombatAI_Sight(Map map);

	[PrepatcherField]
	[InjectComponent]
	private static extern AvoidanceTracker CombatAI_Avoidance(Map map);
}
