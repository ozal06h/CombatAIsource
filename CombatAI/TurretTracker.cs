using System.Collections.Generic;
using RimWorld;
using Verse;

namespace CombatAI;

public class TurretTracker(Map map) : MapComponent(map)
{
	public HashSet<Building_Turret> Turrets = new HashSet<Building_Turret>();

	public void Register(Building_Turret t)
	{
		if (!Turrets.Contains(t))
		{
			Turrets.Add(t);
		}
		t.Map.GetComp_Fast<SightTracker>()?.Register(t);
	}

	public void DeRegister(Building_Turret t)
	{
		if (Turrets.Contains(t))
		{
			Turrets.Remove(t);
		}
		t.Map.GetComp_Fast<SightTracker>()?.DeRegister(t);
	}
}
