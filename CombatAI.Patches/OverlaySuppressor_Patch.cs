using System;
using Verse;

namespace CombatAI.Patches;

public static class OverlaySuppressor_Patch
{
	private static bool Thing_DrawGUIOverlay_Prefix(Thing __instance)
	{
		try
		{
			if (!Finder.Settings.FogOfWar_Enabled)
			{
				return true;
			}
			if (__instance is Pawn { Spawned: not false, Destroyed: false } pawn)
			{
				MapComponent_FogGrid grid = pawn.Map?.GetComp_Fast<MapComponent_FogGrid>();
				if (grid != null && grid.IsFogged(pawn.Position))
				{
					return false;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warning("ISMA: Thing_DrawGUIOverlay_Prefix exception: " + ex);
		}
		return true;
	}

	private static bool ThingComp_DrawGUIOverlay_Prefix(ThingComp __instance)
	{
		try
		{
			if (!Finder.Settings.FogOfWar_Enabled)
			{
				return true;
			}
			ThingWithComps parent = __instance?.parent;
			if (parent is Pawn { Spawned: not false, Destroyed: false } pawn)
			{
				MapComponent_FogGrid grid = pawn.Map?.GetComp_Fast<MapComponent_FogGrid>();
				if (grid != null && grid.IsFogged(pawn.Position))
				{
					return false;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warning("ISMA: ThingComp_DrawGUIOverlay_Prefix exception: " + ex);
		}
		return true;
	}
}
