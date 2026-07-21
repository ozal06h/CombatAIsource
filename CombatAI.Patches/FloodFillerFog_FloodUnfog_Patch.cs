using HarmonyLib;
using Verse;

namespace CombatAI.Patches;

[HarmonyPatch(typeof(FloodFillerFog), "FloodUnfog")]
public static class FloodFillerFog_FloodUnfog_Patch
{
	public static void Prefix(Map map)
	{
		if (!Finder.Settings.FogOfWar_Enabled)
		{
			return;
		}
		try
		{
			map?.GetComp_Fast<MapComponent_FogGrid>()?.ClearCAIFogBitsForSave();
		}
		catch
		{
		}
	}

	public static void Postfix(IntVec3 root, Map map)
	{
		if (!Finder.Settings.FogOfWar_Enabled)
		{
			return;
		}
		try
		{
			MapComponent_FogGrid comp = map?.GetComp_Fast<MapComponent_FogGrid>();
			if (comp != null)
			{
				comp.RestoreCAIFogBitsAfterSave();
				comp.ScheduleOnVanillaFloodUnfog();
			}
		}
		catch
		{
		}
	}
}
