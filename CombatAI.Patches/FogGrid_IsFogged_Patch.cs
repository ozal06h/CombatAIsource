using System;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;

namespace CombatAI.Patches;

[HarmonyPatch]
public static class FogGrid_IsFogged_Patch
{
	internal static FieldInfo mapField;

	private static Func<FogGrid, Map> _getMap;

	[ThreadStatic]
	private static int suppressDeepFogCounter;

	[ThreadStatic]
	private static int ignoreVanillaUnexploredOnMapEdgeCounter;

	[ThreadStatic]
	private static int suppressAllFogCounter;

	[ThreadStatic]
	private static int suppressCAIFogOnlyCounter;

	private static volatile bool _gravshipCached;

	private static volatile int _gravshipCacheTick;

	public static bool SuppressDeepFogForVanillaChecks => suppressDeepFogCounter > 0;

	public static bool IgnoreVanillaUnexploredOnMapEdge => ignoreVanillaUnexploredOnMapEdgeCounter > 0;

	public static bool SuppressAllFog => suppressAllFogCounter > 0;

	public static bool SuppressCAIFogOnly => suppressCAIFogOnlyCounter > 0;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static Map GetMap(FogGrid fogGrid)
	{
		if (_getMap == null)
		{
			return mapField?.GetValue(fogGrid) as Map;
		}
		return _getMap(fogGrid);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static bool IsGravshipLandingCached()
	{
		try
		{
			int tick = Find.TickManager?.TicksGame ?? 0;
			if (tick != _gravshipCacheTick)
			{
				_gravshipCached = MapComponent_FogGrid.IsGravshipLandingSelectionActive;
				_gravshipCacheTick = tick;
			}
			return _gravshipCached;
		}
		catch
		{
			return false;
		}
	}

	public static void PushSuppressDeepFogForVanillaChecks()
	{
		suppressDeepFogCounter++;
	}

	public static void PopSuppressDeepFogForVanillaChecks()
	{
		if (suppressDeepFogCounter > 0)
		{
			suppressDeepFogCounter--;
		}
	}

	public static void PushIgnoreVanillaUnexploredOnMapEdge()
	{
		ignoreVanillaUnexploredOnMapEdgeCounter++;
	}

	public static void PopIgnoreVanillaUnexploredOnMapEdge()
	{
		if (ignoreVanillaUnexploredOnMapEdgeCounter > 0)
		{
			ignoreVanillaUnexploredOnMapEdgeCounter--;
		}
	}

	public static void PushSuppressAllFog()
	{
		suppressAllFogCounter++;
	}

	public static void PopSuppressAllFog()
	{
		if (suppressAllFogCounter > 0)
		{
			suppressAllFogCounter--;
		}
	}

	public static void PushSuppressCAIFogOnly()
	{
		suppressCAIFogOnlyCounter++;
	}

	public static void PopSuppressCAIFogOnly()
	{
		if (suppressCAIFogOnlyCounter > 0)
		{
			suppressCAIFogOnlyCounter--;
		}
	}

	static FogGrid_IsFogged_Patch()
	{
		_gravshipCacheTick = -9999;
		Type fogGridType = typeof(FogGrid);
		mapField = fogGridType.GetField("map", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (mapField != null)
		{
			try
			{
				ParameterExpression param = Expression.Parameter(typeof(FogGrid), "fg");
				_getMap = Expression.Lambda<Func<FogGrid, Map>>(Expression.Field(param, mapField), new ParameterExpression[1] { param }).Compile();
			}
			catch
			{
			}
		}
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(FogGrid), "IsFogged", new Type[] { typeof(int) })]
	public static void Postfix_Int(FogGrid __instance, int index, ref bool __result)
	{
		try
		{
			if (SuppressAllFog)
			{
				__result = false;
			}
			else
			{
				if (!Finder.Settings.FogOfWar_Enabled)
				{
					return;
				}
				Map map = GetMap(__instance);
				if (map == null)
				{
					return;
				}
				if (SuppressCAIFogOnly)
				{
					if (__result && Finder.Settings.FogOfWar_UseVanillaUnexplored && !IsGravshipLandingCached() && (!Finder.Settings.FogOfWar_DisableOnPlayerMap || !map.IsPlayerHome))
					{
						MapComponent_FogGrid fogComp = map.GetComp_Fast<MapComponent_FogGrid>();
						if (fogComp?.fogState != null && index >= 0 && index < fogComp.fogState.Length && fogComp.fogState[index] == CellFogState.CAIFogged)
						{
							__result = false;
						}
					}
					return;
				}
				if (IgnoreVanillaUnexploredOnMapEdge)
				{
					IntVec3 edgeCell;
					try
					{
						edgeCell = map.cellIndices.IndexToCell(index);
					}
					catch
					{
						edgeCell = IntVec3.Invalid;
					}
					if (edgeCell.IsValid && edgeCell.OnEdge(map))
					{
						__result = false;
					}
				}
				if ((Finder.Settings.FogOfWar_DisableOnPlayerMap && map.IsPlayerHome) || !Finder.Settings.FogOfWar_UseVanillaUnexplored || IsGravshipLandingCached() || SuppressDeepFogForVanillaChecks)
				{
					return;
				}
				MapComponent_FogGrid comp = map.GetComp_Fast<MapComponent_FogGrid>();
				if (comp != null)
				{
					bool deep = false;
					try
					{
						deep = comp.IsFogged(index);
					}
					catch
					{
						deep = false;
					}
					__result |= deep;
				}
			}
		}
		catch
		{
		}
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(FogGrid), "IsFogged", new Type[] { typeof(IntVec3) })]
	public static void Postfix_Cell(FogGrid __instance, IntVec3 c, ref bool __result)
	{
		try
		{
			if (SuppressAllFog)
			{
				__result = false;
			}
			else
			{
				if (!Finder.Settings.FogOfWar_Enabled)
				{
					return;
				}
				Map map = GetMap(__instance);
				if (map == null)
				{
					return;
				}
				if (SuppressCAIFogOnly)
				{
					if (!__result || !Finder.Settings.FogOfWar_UseVanillaUnexplored || IsGravshipLandingCached() || (Finder.Settings.FogOfWar_DisableOnPlayerMap && map.IsPlayerHome))
					{
						return;
					}
					MapComponent_FogGrid fogComp = map.GetComp_Fast<MapComponent_FogGrid>();
					if (fogComp?.fogState == null)
					{
						return;
					}
					try
					{
						int idx = map.cellIndices.CellToIndex(c);
						if (idx >= 0 && idx < fogComp.fogState.Length && fogComp.fogState[idx] == CellFogState.CAIFogged)
						{
							__result = false;
						}
						return;
					}
					catch
					{
						return;
					}
				}
				if (IgnoreVanillaUnexploredOnMapEdge && c.OnEdge(map))
				{
					__result = false;
				}
				if ((Finder.Settings.FogOfWar_DisableOnPlayerMap && map.IsPlayerHome) || !Finder.Settings.FogOfWar_UseVanillaUnexplored || IsGravshipLandingCached() || SuppressDeepFogForVanillaChecks)
				{
					return;
				}
				MapComponent_FogGrid comp = map.GetComp_Fast<MapComponent_FogGrid>();
				if (comp != null)
				{
					bool deep = false;
					try
					{
						deep = comp.IsFogged(c);
					}
					catch
					{
						deep = false;
					}
					__result |= deep;
				}
			}
		}
		catch
		{
		}
	}
}
