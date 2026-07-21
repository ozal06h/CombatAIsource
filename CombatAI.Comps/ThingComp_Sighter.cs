using RimWorld;
using UnityEngine;
using Verse;

namespace CombatAI.Comps;

public class ThingComp_Sighter : ThingComp
{
	private CompMannable _compMannable;

	private CompPowerTrader _compPower;

	public int SightRadius
	{
		get
		{
			if (Props.radiusNight.HasValue)
			{
				return (int)Mathf.Lerp(Props.radiusNight.Value, Props.radius, parent.Map.skyManager.CurSkyGlow);
			}
			return Props.radius;
		}
	}

	public CompProperties_Sighter Props => props as CompProperties_Sighter;

	public CompPowerTrader CompPower
	{
		get
		{
			if (!Props.powered)
			{
				return null;
			}
			return _compPower ?? (_compPower = parent?.GetComp_Fast<CompPowerTrader>() ?? null);
		}
	}

	public CompMannable CompMannable
	{
		get
		{
			if (!Props.mannable)
			{
				return null;
			}
			return _compMannable ?? (_compMannable = parent?.GetComp_Fast<CompMannable>() ?? null);
		}
	}

	public bool Active
	{
		get
		{
			if (Props.powered)
			{
				CompPowerTrader power = CompPower;
				if (power != null && !power.PowerOn)
				{
					return false;
				}
			}
			if (Props.mannable)
			{
				CompMannable mannable = CompMannable;
				if (mannable != null && !mannable.MannedNow)
				{
					return false;
				}
			}
			return true;
		}
	}

	public override void PostSpawnSetup(bool respawningAfterLoad)
	{
		base.PostSpawnSetup(respawningAfterLoad);
		_compPower = parent?.GetComp_Fast<CompPowerTrader>();
		_compMannable = parent?.GetComp_Fast<CompMannable>();
		parent.Map.GetComp_Fast<SightTracker>().Register(parent);
	}
}
