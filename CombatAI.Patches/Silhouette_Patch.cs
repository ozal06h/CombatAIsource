using HarmonyLib;
using Verse;

namespace CombatAI.Patches;

[HarmonyPatch]
public static class Silhouette_Patch
{
	[HarmonyPrefix]
	[HarmonyPatch(typeof(SilhouetteUtility), "ShouldDrawSilhouette")]
	public static bool Prefix(Thing thing, ref bool __result)
	{
		try
		{
			if (thing == null || thing.Map == null)
			{
				return true;
			}
			MapComponent_FogGrid fog = thing.Map.GetComp_Fast<MapComponent_FogGrid>();
			if (fog != null && Finder.Settings.FogOfWar_Enabled && fog.IsFogged(thing.Position))
			{
				__result = false;
				return false;
			}
		}
		catch
		{
		}
		return true;
	}
}
