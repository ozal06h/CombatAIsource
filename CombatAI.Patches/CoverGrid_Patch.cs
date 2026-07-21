using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace CombatAI.Patches;

public static class CoverGrid_Patch
{
	[HarmonyPatch(typeof(CoverGrid), "Register")]
	public static class CoverGrid_Register_Patch
	{
		public static void Prefix(CoverGrid __instance, Thing t, out bool __state)
		{
			Map map = (Map)AccessTools.Field(typeof(CoverGrid), "map").GetValue(__instance);
			bool shouldUpdate = false;
			if (t != null)
			{
				if (t.def.fillPercent > 0f)
				{
					shouldUpdate = true;
				}
				if (t is Building)
				{
					shouldUpdate = true;
				}
				if (t.def.passability == Traversability.Impassable)
				{
					shouldUpdate = true;
				}
				if (t.def.Fillage == FillCategory.Full)
				{
					shouldUpdate = true;
				}
			}
			__state = shouldUpdate;
			grid = (shouldUpdate ? map.GetComp_Fast<WallGrid>() : null);
		}

		public static void Postfix(CoverGrid __instance, Thing t, bool __state)
		{
			Map map = (Map)AccessTools.Field(typeof(CoverGrid), "map").GetValue(__instance);
			if (__state)
			{
				map.GetComp_Fast<WallGrid>()?.RecalculateCell(t.Position, t);
			}
			grid = null;
		}
	}

	[HarmonyPatch(typeof(CoverGrid), "DeRegister")]
	public static class CoverGrid_DeRegister_Patch
	{
		public static void Prefix(CoverGrid __instance, Thing t, out object __state)
		{
			Map map = (Map)AccessTools.Field(typeof(CoverGrid), "map").GetValue(__instance);
			bool shouldUpdate = false;
			IntVec3 pos = IntVec3.Invalid;
			if (t != null)
			{
				pos = t.Position;
				if (t.def.fillPercent > 0f)
				{
					shouldUpdate = true;
				}
				if (t is Building)
				{
					shouldUpdate = true;
				}
				if (t.def.passability == Traversability.Impassable)
				{
					shouldUpdate = true;
				}
				if (t.def.Fillage == FillCategory.Full)
				{
					shouldUpdate = true;
				}
			}
			grid = (shouldUpdate ? map.GetComp_Fast<WallGrid>() : null);
			__state = (pos, shouldUpdate);
		}

		public static void Postfix(CoverGrid __instance, Thing t, object __state)
		{
			grid = null;
			Map map = (Map)AccessTools.Field(typeof(CoverGrid), "map").GetValue(__instance);
			(IntVec3, bool) tup = ((IntVec3, bool))__state;
			if (tup.Item2)
			{
				map.GetComp_Fast<WallGrid>()?.RecalculateCell(tup.Item1, null);
			}
			if (t.def.passability == Traversability.Impassable)
			{
				map.GetComp_Fast<WallCCTVTracker>()?.Notify_CellChanged(tup.Item1);
			}
		}
	}

	public static WallGrid grid;

	public static MethodBase mCellToIndex = AccessTools.Method(typeof(CellIndices), "CellToIndex", new Type[1] { typeof(IntVec3) }, (Type[])null);

	public static MethodBase mCellToIndex2 = AccessTools.Method(typeof(CellIndices), "CellToIndex", new Type[2]
	{
		typeof(int),
		typeof(int)
	}, (Type[])null);

	public static void Set(IntVec3 cell, Thing t)
	{
		if (grid != null)
		{
			grid.RecalculateCell(cell, t);
		}
	}
}
