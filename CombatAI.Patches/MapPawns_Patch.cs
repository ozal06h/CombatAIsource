using CombatAI.Compatibility;
using HarmonyLib;
using Verse;

namespace CombatAI.Patches;

public static class MapPawns_Patch
{
	[HarmonyPatch(typeof(MapPawns), "RegisterPawn")]
	public static class MapPawns_RegisterPawn_Patch
	{
		public static void Prefix(MapPawns __instance, Pawn p)
		{
			Map map = CompatHelpers.GetMap(__instance);
			if (map != null)
			{
				map.GetComp_Fast<SightTracker>()?.Register(p);
				map.GetComp_Fast<AvoidanceTracker>()?.Register(p);
			}
		}
	}

	[HarmonyPatch(typeof(MapPawns), "DeRegisterPawn")]
	public static class MapPawns_DeRegisterPawn_Patch
	{
		public static void Prefix(MapPawns __instance, Pawn p)
		{
			Map map = CompatHelpers.GetMap(__instance);
			if (map != null)
			{
				map.GetComp_Fast<SightTracker>()?.DeRegister(p);
				map.GetComp_Fast<AvoidanceTracker>()?.DeRegister(p);
			}
			CacheUtility.ClearThingCache(p);
		}
	}
}
