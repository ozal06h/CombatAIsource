using HarmonyLib;
using Verse;

namespace CombatAI.Patches;

[HarmonyPatch(typeof(FogGrid), "ExposeData")]
public static class FogGrid_ExposeData_Patch
{
	[HarmonyPrefix]
	public static void Prefix(FogGrid __instance)
	{
		if (Scribe.mode != LoadSaveMode.Saving)
		{
			return;
		}
		try
		{
			if (FogGrid_IsFogged_Patch.mapField?.GetValue(__instance) is Map map)
			{
				map.GetComp_Fast<MapComponent_FogGrid>()?.ClearCAIFogBitsForSave();
			}
		}
		catch
		{
		}
	}

	[HarmonyPostfix]
	public static void Postfix(FogGrid __instance)
	{
		if (Scribe.mode != LoadSaveMode.Saving)
		{
			return;
		}
		try
		{
			if (FogGrid_IsFogged_Patch.mapField?.GetValue(__instance) is Map map)
			{
				map.GetComp_Fast<MapComponent_FogGrid>()?.RestoreCAIFogBitsAfterSave();
			}
		}
		catch
		{
		}
	}
}
