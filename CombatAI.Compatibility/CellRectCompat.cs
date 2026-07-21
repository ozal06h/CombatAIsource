using System;
using System.Reflection;
using Verse;

namespace CombatAI.Compatibility;

public static class CellRectCompat
{
	public static IntVec3 GetTopRight(CellRect rect)
	{
		try
		{
			Type t = typeof(CellRect);
			PropertyInfo p = t.GetProperty("TopRight", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (p != null)
			{
				return (IntVec3)p.GetValue(rect);
			}
		}
		catch
		{
		}
		return new IntVec3(rect.maxX, 0, rect.maxZ);
	}
}
