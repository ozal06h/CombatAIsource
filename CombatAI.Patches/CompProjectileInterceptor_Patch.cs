using HarmonyLib;
using RimWorld;
using Verse;

namespace CombatAI.Patches;

public static class CompProjectileInterceptor_Patch
{
	[HarmonyPatch(typeof(CompProjectileInterceptor), "CompTick")]
	private static class CompProjectileInterceptor_CompTick_Patch
	{
		public static void Postfix(CompProjectileInterceptor __instance)
		{
			ThingWithComps parent = __instance.parent;
			if (parent != null && parent.IsHashIntervalTick(30) && !__instance.parent.Destroyed && __instance.parent.Spawned && __instance.Active)
			{
				MapComponent_CombatAI comp = __instance.parent.Map.GetComp_Fast<MapComponent_CombatAI>();
				if (comp != null && comp.interceptors != null)
				{
					comp.interceptors.TryRegister(__instance);
				}
			}
		}
	}
}
