using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace CombatAI.Patches;

public static class Selector_Patch
{
	public static void Patch()
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected O, but got Unknown
		try
		{
			Harmony harmony = Finder.Harmony;
			HarmonyMethod prefix = new HarmonyMethod(typeof(Selector_Patch).GetMethod("SelectPrefix", BindingFlags.Static | BindingFlags.NonPublic));
			Type type = typeof(Selector);
			MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			MethodInfo[] array = methods;
			foreach (MethodInfo m in array)
			{
				if (m.Name == "Select" || m.Name == "SelectInternal")
				{
					Log.Message($"ISMA: Patching Selector.{m.Name} - {m}");
					harmony.Patch((MethodBase)m, prefix, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Error("ISMA: Selector_Patch.Patch failed: " + ex);
		}
	}

	private static bool SelectPrefix(object __instance, object[] __args)
	{
		try
		{
			if (!Finder.Settings.FogOfWar_Enabled)
			{
				return true;
			}
			if (__args == null)
			{
				return true;
			}
			foreach (object a in __args)
			{
				if (a is Pawn { Destroyed: false, Spawned: not false } pawn)
				{
					MapComponent_FogGrid grid = pawn.Map?.GetComp_Fast<MapComponent_FogGrid>();
					if (grid != null && grid.IsFogged(pawn.Position))
					{
						return false;
					}
				}
				else if (a is Thing t && t is Pawn { Destroyed: false, Spawned: not false } p)
				{
					MapComponent_FogGrid grid2 = p.Map?.GetComp_Fast<MapComponent_FogGrid>();
					if (grid2 != null && grid2.IsFogged(p.Position))
					{
						return false;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warning("ISMA: Selector_Patch.SelectPrefix exception: " + ex);
		}
		return true;
	}
}
