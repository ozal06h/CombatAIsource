using System;
using System.Collections.Generic;
using System.Reflection;
using CombatAI.Compatibility;
using HarmonyLib;
using UnityEngine;
using Verse;
using Verse.AI;

namespace CombatAI.Patches;

public static class PathFinder_Patch
{
	public static bool FlashSearch { get; set; }

	public static bool FlashSapperPath { get; set; }

	public static void Patch(Harmony harmony)
	{
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Expected O, but got Unknown
		try
		{
			Type pfType = typeof(PathFinder);
			MethodInfo target = null;
			MethodInfo[] methods = pfType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo m in methods)
			{
				if (!(m.Name != "FindPath"))
				{
					ParameterInfo[] ps = m.GetParameters();
					if (ps.Length >= 2 && ps[0].ParameterType == typeof(IntVec3) && ps[1].ParameterType == typeof(LocalTargetInfo))
					{
						target = m;
						break;
					}
				}
			}
			if (!(target == null))
			{
				HarmonyMethod postfix = new HarmonyMethod(typeof(PathFinder_Patch).GetMethod("PostfixMethod", BindingFlags.Static | BindingFlags.NonPublic));
				harmony.Patch((MethodBase)target, (HarmonyMethod)null, postfix, (HarmonyMethod)null, (HarmonyMethod)null);
			}
		}
		catch (Exception)
		{
		}
	}

	private static void PostfixMethod(object __instance, IntVec3 start, LocalTargetInfo dest)
	{
		try
		{
			if (!FlashSearch)
			{
				return;
			}
			FieldInfo mapField = __instance.GetType().GetField("map", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			Map map = null;
			if (mapField != null)
			{
				map = mapField.GetValue(__instance) as Map;
			}
			if (map == null)
			{
				return;
			}
			IntVec3 destCell = (dest.HasThing ? dest.Thing.Position : dest.Cell);
			PawnPath path = PathFinderCompat.FindPath(map, start, destCell, null);
			if (path == null)
			{
				return;
			}
			IList<IntVec3> nodes = path.GetNodes();
			if (nodes != null)
			{
				for (int i = 0; i < nodes.Count; i++)
				{
					map.debugDrawer.FlashCell(nodes[i], Mathf.Clamp01((float)i / (float)Math.Max(1, nodes.Count)), $"{nodes.Count - i}", 30);
				}
			}
		}
		catch
		{
		}
		finally
		{
			FlashSearch = false;
		}
	}
}
