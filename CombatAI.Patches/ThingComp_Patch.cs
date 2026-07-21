using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace CombatAI.Patches;

public static class ThingComp_Patch
{
	[HarmonyPatch]
	private static class ThingComp_PostDraw_Patch
	{
		public static IEnumerable<MethodBase> TargetMethods()
		{
			HashSet<MethodBase> methods = new HashSet<MethodBase>();
			foreach (Type t in typeof(ThingComp).AllSubclasses())
			{
				MethodInfo method = t.GetMethod("PostDraw");
				if (method != null && method != null && !methods.Contains(method) && !method.IsStatic && !method.IsAbstract && MethodBaseExtensions.HasMethodBody((MethodBase)method) && method.Name == "PostDraw" && method.DeclaringType == t)
				{
					Log.Message("ISMA: Patched ThingComp type " + t.FullName + ":" + method.Name);
					methods.Add(method);
				}
			}
			return methods;
		}

		public static bool Prefix(ThingComp __instance)
		{
			if (Finder.Settings.FogOfWar_Enabled)
			{
				ThingWithComps parent = __instance.parent;
				if (parent is Pawn pawn && parent.Spawned && !pawn.Dead)
				{
					return !(pawn.Map.GetComp_Fast<MapComponent_FogGrid>()?.IsFogged(__instance.parent.Position) ?? false);
				}
			}
			return true;
		}
	}
}
