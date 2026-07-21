using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace CombatAI.Patches;

public static class FleckMaker_Patch
{
	[HarmonyPatch(typeof(FleckMaker), "Static", new Type[]
	{
		typeof(IntVec3),
		typeof(Map),
		typeof(FleckDef),
		typeof(float)
	})]
	private static class FleckMaker_Static_Patch
	{
		public static void Prefix(IntVec3 cell, Map map, FleckDef fleckDef, float scale)
		{
			if (Finder.Settings.FogOfWar_Enabled && fleckDef == FleckDefOf.ShotFlash && cell != FleckMakerCE_Patch.Current)
			{
				map?.GetComp_Fast<MapComponent_FogGrid>()?.RevealShotSpot(cell, scale);
			}
		}
	}

	[HarmonyPatch(typeof(FleckMaker), "ThrowMetaIcon")]
	private static class FleckMaker_ThrowMetaIcon_Patch
	{
		public static bool Prefix(IntVec3 cell, Map map)
		{
			Settings settings = Finder.Settings;
			if (settings == null || !settings.FogOfWar_Enabled)
			{
				return true;
			}
			if (map == null)
			{
				return true;
			}
			return !(map.GetComp_Fast<MapComponent_FogGrid>()?.IsFogged(cell) ?? false);
		}
	}

	[HarmonyPatch(typeof(FleckMaker), "PlaceFootprint")]
	private static class FleckMaker_PlaceFootprint_Patch
	{
		public static bool Prefix(IntVec3 loc, Map map)
		{
			Settings settings = Finder.Settings;
			if (settings == null || !settings.FogOfWar_Enabled)
			{
				return true;
			}
			if (map == null)
			{
				return true;
			}
			return !(map.GetComp_Fast<MapComponent_FogGrid>()?.IsFogged(loc) ?? false);
		}
	}

	[HarmonyPatch(typeof(FleckMaker), "ThrowBreathPuff")]
	private static class FleckMaker_ThrowBreathPuff_Patch
	{
		public static bool Prefix(IntVec3 loc, Map map)
		{
			if (!Finder.Settings.FogOfWar_Enabled)
			{
				return true;
			}
			if (map == null)
			{
				return true;
			}
			MapComponent_FogGrid comp = map.GetComp_Fast<MapComponent_FogGrid>();
			if (comp == null)
			{
				return true;
			}
			return !comp.IsFogged(loc);
		}
	}

	[HarmonyPatch(typeof(FleckMaker), "ThrowBreathPuff", new Type[]
	{
		typeof(Vector3),
		typeof(Map),
		typeof(float),
		typeof(Vector3)
	})]
	private static class FleckMaker_ThrowBreathPuff_Vector_Patch
	{
		public static bool Prefix(Vector3 loc, Map map, float throwAngle, Vector3 inheritVelocity)
		{
			IntVec3 cell = loc.ToIntVec3();
			if (!Finder.Settings.FogOfWar_Enabled)
			{
				return true;
			}
			if (map == null)
			{
				return true;
			}
			MapComponent_FogGrid comp = map.GetComp_Fast<MapComponent_FogGrid>();
			if (comp == null)
			{
				return true;
			}
			return !comp.IsFogged(cell);
		}
	}
}
