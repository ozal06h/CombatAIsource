using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;

namespace CombatAI;

[LoadIf("brrainz.zombieland")]
public class Mod_ZombieLand
{
	private class Zombie_Patch
	{
		public static bool Render(Pawn __instance)
		{
			if (Finder.Settings.FogOfWar_Enabled && __instance.Spawned)
			{
				MapComponent_FogGrid grid = __instance.Map.GetComp_Fast<MapComponent_FogGrid>();
				if (grid != null)
				{
					return !grid.IsFogged(__instance.Position);
				}
			}
			return true;
		}
	}

	public static bool active;

	[LoadNamed("ZombieLand.Zombie", null)]
	public static Type Zombie;

	[LoadNamed("ZombieLand.Zombie:Render", LoadableType.Method, null)]
	public static MethodInfo Zombie_Render;

	[RunIf(true)]
	private static void OnActive()
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Expected O, but got Unknown
		Finder.Harmony.Patch((MethodBase)Zombie_Render, new HarmonyMethod(AccessTools.Method(typeof(Zombie_Patch), "Render", (Type[])null, (Type[])null)), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsZombie(Pawn pawn)
	{
		if (active)
		{
			return Zombie?.IsInstanceOfType(pawn) ?? false;
		}
		return false;
	}
}
