using HarmonyLib;
using Verse;

namespace CombatAI.Patches;

public static class Game_Patch
{
	[HarmonyPatch(typeof(Game), "DeinitAndRemoveMap")]
	private static class Game_DeinitAndRemoveMap_Patch
	{
		public static void Prefix(Map map)
		{
			CompCache.Notify_MapRemoved(map);
			CacheUtility.ClearAllCache(mapRemoved: true);
		}
	}

	[HarmonyPatch(typeof(Game), "ClearCaches")]
	private static class Game_ClearCaches_Patch
	{
		public static void Prefix()
		{
			CacheUtility.ClearAllCache();
		}
	}

	[HarmonyPatch(typeof(Game), "FinalizeInit")]
	private static class Game_FinalizeInit_Patch
	{
		private static bool debugWindowShowen;

		public static void Prefix()
		{
		}
	}
}
