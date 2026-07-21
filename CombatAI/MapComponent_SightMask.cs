using Verse;

namespace CombatAI;

public class MapComponent_SightMask : MapComponent
{
	public MapComponent_SightMask(Map map)
		: base(map)
	{
	}

	public override void ExposeData()
	{
		try
		{
			base.ExposeData();
		}
		catch
		{
		}
	}
}
