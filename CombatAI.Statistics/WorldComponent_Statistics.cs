using System;
using System.Text;
using CombatAI.Comps;
using RimWorld.Planet;

namespace CombatAI.Statistics;

public class WorldComponent_Statistics(World world) : WorldComponent(world)
{
	private readonly float[] temp = new float[10];

	private readonly float[] visibleEnemiesInjuryProbability = new float[10];

	private StringBuilder builder = new StringBuilder();

	private int[] visibleEnemiesInjuries = new int[10];

	private int[] visibleEnemiesTicks = new int[10];

	public float[] VisibleEnemiesInjuryProbability
	{
		get
		{
			Array.Copy(visibleEnemiesInjuryProbability, temp, 10);
			return temp;
		}
	}

	public override void WorldComponentTick()
	{
		base.WorldComponentTick();
	}

	public void Proccess(ThingComp_Statistics comp)
	{
	}
}
