using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Verse;

namespace CombatAI;

public static class HeuristicDistanceUtility
{
	private static Map map;

	private static bool saveRegions;

	private static float _distCell;

	private static IntVec3 _targetCell;

	private static readonly HashSet<Region> _regions = new HashSet<Region>(64);

	private static Region _origin;

	private static Region _target;

	private static int _dist;

	private static void DistanceTo_CellWise_Delegate(IntVec3 cell, IntVec3 parent, float dist)
	{
		if (cell == _targetCell)
		{
			_distCell = dist;
		}
	}

	private static bool Validator_CellWise_Delegate(IntVec3 cell)
	{
		Region region = cell.GetRegion(map);
		if (region != null)
		{
			return _regions.Contains(region);
		}
		return false;
	}

	private static bool DistanceTo_RegionWise_Delegate(Region region, int cost, int depth)
	{
		if (saveRegions)
		{
			_regions.Add(region);
		}
		int a = _origin.id;
		int b = region.id;
		if (b < a)
		{
			int num = b;
			b = a;
			a = num;
		}
		if (region == _target)
		{
			_dist = depth;
			return true;
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int HeuristicDistanceTo_RegionWise(this Thing first, Thing second)
	{
		return first.Position.HeuristicDistanceTo_RegionWise(second.Position, first.Map);
	}

	public static int HeuristicDistanceTo_RegionWise(this IntVec3 first, IntVec3 second, Map map, bool useCache = true)
	{
		MapComponent_CombatAI comp = map.AI();
		Region origin = first.GetRegion(map);
		if (origin == null)
		{
			return 32767;
		}
		Region target = second.GetRegion(map);
		if (target == null)
		{
			return 32767;
		}
		int a = origin.id;
		int b = target.id;
		if (b < a)
		{
			int num = b;
			b = a;
			a = num;
		}
		Pair<int, int> key = new Pair<int, int>(a, b);
		if (!useCache || !comp.regionWiseDist.TryGetValue(key, out _dist))
		{
			_dist = int.MaxValue;
			_origin = origin;
			_target = target;
			RegionFlooder.Flood(first, second, map, DistanceTo_RegionWise_Delegate, null, null, null, 0, 9999, 9999f, depthCost: true, 2f);
			comp.regionWiseDist[new Pair<int, int>(a, b)] = _dist;
			_origin = null;
			_target = null;
		}
		return _dist;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float HeuristicDistanceTo(this Thing first, Thing second)
	{
		return first.Position.HeuristicDistanceTo(second.Position, first.Map);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float HeuristicDistanceTo(this IntVec3 first, IntVec3 second, Map map)
	{
		return first.HeuristicDistanceTo(second, map, 9999);
	}

	public static float HeuristicDistanceTo(this IntVec3 first, IntVec3 second, Map map, int skipIfRegionWiseLarger)
	{
		MapComponent_CombatAI comp = map.AI();
		if (!first.IsValid)
		{
			return 32767f;
		}
		if (!second.IsValid)
		{
			return 32767f;
		}
		_regions.Clear();
		saveRegions = true;
		HeuristicDistanceUtility.map = map;
		Exception er = null;
		try
		{
			int hd = first.HeuristicDistanceTo_RegionWise(second, map, useCache: false);
			if (hd < skipIfRegionWiseLarger)
			{
				_distCell = 2.1474836E+09f;
				_targetCell = second;
				comp.flooder_heursitic.Flood(first, second, DistanceTo_CellWise_Delegate, null, Validator_CellWise_Delegate, 9999);
			}
		}
		catch (Exception ex)
		{
			er = ex;
		}
		finally
		{
			_regions.Clear();
			HeuristicDistanceUtility.map = null;
			saveRegions = false;
		}
		if (er != null)
		{
			throw er;
		}
		return _distCell;
	}
}
