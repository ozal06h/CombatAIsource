using System;
using System.Collections;
using System.Reflection;
using RimWorld;
using Verse;

namespace CombatAI.Compatibility;

public static class AreaCompat
{
	public static bool InnerGridContains(Area_Home area, IntVec3 cell)
	{
		if (area == null)
		{
			return false;
		}
		Type t = area.GetType();
		try
		{
			FieldInfo f = t.GetField("innerGrid", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (f != null && f.GetValue(area) is IList arr)
			{
				Map map = area.Map;
				if (map == null)
				{
					return false;
				}
				int idx = map.cellIndices.CellToIndex(cell);
				if (idx >= 0 && idx < arr.Count)
				{
					object v = arr[idx];
					if (v is bool b)
					{
						return b;
					}
					if (v is byte by)
					{
						return by != 0;
					}
				}
			}
		}
		catch
		{
		}
		try
		{
			MethodInfo m = t.GetMethod("Contains", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (m != null)
			{
				return (bool)m.Invoke(area, new object[1] { cell });
			}
		}
		catch
		{
		}
		return false;
	}
}
