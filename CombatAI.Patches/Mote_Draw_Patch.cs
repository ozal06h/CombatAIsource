using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace CombatAI.Patches;

[HarmonyPatch]
public static class Mote_Draw_Patch
{
	public static IEnumerable<MethodBase> TargetMethods()
	{
		MethodInfo[] methods = typeof(Mote).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo m in methods)
		{
			if (m.Name == "Draw")
			{
				yield return m;
			}
		}
		methods = typeof(MoteBubble).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo m2 in methods)
		{
			if (m2.Name == "Draw")
			{
				yield return m2;
			}
		}
		MethodInfo noop = typeof(Mote_Draw_Patch).GetMethod("Noop", BindingFlags.Static | BindingFlags.NonPublic);
		if (noop != null)
		{
			yield return noop;
		}
	}

	public static bool Prefix(Mote __instance)
	{
		try
		{
			if (__instance == null)
			{
				return true;
			}
			MapComponent_FogGrid fog = Pawn_Patch.fogThings;
			if (fog == null)
			{
				return true;
			}
			if (fog.map == null || __instance?.Map == null || fog.map != __instance.Map)
			{
				return true;
			}
			try
			{
				return !fog.IsFogged(__instance.Position);
			}
			catch
			{
				return true;
			}
		}
		catch
		{
			return true;
		}
	}

	private static void Noop(Mote __instance)
	{
	}
}
