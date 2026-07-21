using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace CombatAI.Patches;

public static class FleckMakerCE_Patch
{
	[HarmonyPatch]
	private static class FleckMakerCE_Static_Patch
	{
		private static MethodBase mStatic = AccessTools.Method("FleckMakerCE:Static", new Type[4]
		{
			typeof(IntVec3),
			typeof(Map),
			typeof(FleckDef),
			typeof(float)
		}, (Type[])null);

		public static bool Prepare()
		{
			return mStatic != null;
		}

		public static MethodBase TargetMethod()
		{
			return mStatic;
		}

		public static void Prefix(IntVec3 cell, Map map, FleckDef fleckDef, float scale)
		{
			Settings settings = Finder.Settings;
			if (settings != null && settings.FogOfWar_Enabled && map != null && fleckDef == FleckDefOf.ShotFlash)
			{
				MapComponent_FogGrid grid = map.GetComp_Fast<MapComponent_FogGrid>();
				if (grid != null)
				{
					Current = cell;
					grid.RevealShotSpot(cell, scale);
				}
			}
		}

		public static void Postfix()
		{
			Current = IntVec3.Invalid;
		}
	}

	public static IntVec3 Current = IntVec3.Invalid;
}
