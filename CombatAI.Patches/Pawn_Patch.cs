using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace CombatAI.Patches;

public static class Pawn_Patch
{
	[HarmonyPatch(typeof(Pawn), "DrawAt")]
	private static class Pawn_DrawAt_Patch
	{
		public static bool Prefix(Pawn __instance, Vector3 drawLoc)
		{
			try
			{
				if (fogOverlay == null && __instance.Spawned && __instance.Map != null)
				{
					fogOverlay = __instance.Map.GetComp_Fast<MapComponent_FogGrid>();
				}
				return fogOverlay == null || Finder.Settings.Debug || !fogOverlay.IsFogged(drawLoc.ToIntVec3());
			}
			catch
			{
				return true;
			}
		}
	}

	[HarmonyPatch(typeof(Pawn), "DrawGUIOverlay")]
	private static class Pawn_DrawGUIOverlay_Patch
	{
		public static bool Prefix(Pawn __instance)
		{
			if (fogOverlay == null && __instance.Spawned)
			{
				fogOverlay = __instance.Map.GetComp_Fast<MapComponent_FogGrid>() ?? null;
			}
			if (fogOverlay != null)
			{
				if (!fogOverlay.IsFogged(__instance.Position))
				{
					return !Finder.Settings.Debug_DisablePawnGuiOverlay;
				}
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(DynamicDrawManager), "DrawDynamicThings")]
	private static class DynamicDrawManager_DrawDynamicThings_Patch
	{
		public static void Prefix(DynamicDrawManager __instance)
		{
			try
			{
				Map map = null;
				FieldInfo f = __instance.GetType().GetField("map", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (f != null)
				{
					map = f.GetValue(__instance) as Map;
				}
				else
				{
					PropertyInfo p = __instance.GetType().GetProperty("map", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					if (p != null)
					{
						map = p.GetValue(__instance) as Map;
					}
				}
				fogThings = map?.GetComp_Fast<MapComponent_FogGrid>();
			}
			catch
			{
				fogThings = null;
			}
		}

		public static void Postfix()
		{
			fogThings = null;
		}
	}

	[HarmonyPatch(typeof(ThingOverlays), "ThingOverlaysOnGUI")]
	private static class ThingOverlays_ThingOverlaysOnGUI_Patch
	{
		public static void Prefix(ThingOverlays __instance)
		{
			if (Event.current.type == EventType.Repaint)
			{
				fogOverlay = Find.CurrentMap?.GetComp_Fast<MapComponent_FogGrid>() ?? null;
			}
		}

		public static void Postfix()
		{
			fogOverlay = null;
		}
	}

	internal static MapComponent_FogGrid fogThings;

	private static MapComponent_FogGrid fogOverlay;
}
