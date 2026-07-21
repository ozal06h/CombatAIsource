using System;
using HarmonyLib;
using Verse;

namespace CombatAI.Patches;

[HarmonyPatch(typeof(MouseoverReadout), "MouseoverReadoutOnGUI")]
public static class MouseoverReadout_Patch
{
	public static bool Prefix(MouseoverReadout __instance)
	{
		try
		{
			if (!Finder.Settings.FogOfWar_Enabled)
			{
				return true;
			}
			Map map = Find.CurrentMap;
			if (map == null)
			{
				return true;
			}
			MapComponent_FogGrid comp = map.GetComp_Fast<MapComponent_FogGrid>();
			if (comp == null)
			{
				return true;
			}
			IntVec3 mouseCell = UI.MouseCell();
			if (!mouseCell.IsValid)
			{
				return true;
			}
			return !comp.IsFogged(mouseCell);
		}
		catch (Exception ex)
		{
			Log.Warning("ISMA: MouseoverReadout_Patch exception: " + ex);
			return true;
		}
	}
}
