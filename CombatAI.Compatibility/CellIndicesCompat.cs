using System;
using System.Reflection;
using UnityEngine;
using Verse;

namespace CombatAI.Compatibility;

public static class CellIndicesCompat
{
	public static int GetMapSizeX(CellIndices indices)
	{
		try
		{
			Type t = typeof(CellIndices);
			FieldInfo f = t.GetField("mapSizeX", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (f != null)
			{
				return (int)f.GetValue(indices);
			}
			PropertyInfo p = t.GetProperty("MapSizeX", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (p != null)
			{
				return (int)p.GetValue(indices);
			}
		}
		catch
		{
		}
		try
		{
			return (indices.NumGridCells > 0) ? ((int)Mathf.Sqrt(indices.NumGridCells)) : 0;
		}
		catch
		{
			return 0;
		}
	}

	public static int GetMapSizeZ(CellIndices indices)
	{
		try
		{
			Type t = typeof(CellIndices);
			FieldInfo f = t.GetField("mapSizeZ", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (f != null)
			{
				return (int)f.GetValue(indices);
			}
			PropertyInfo p = t.GetProperty("MapSizeZ", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (p != null)
			{
				return (int)p.GetValue(indices);
			}
		}
		catch
		{
		}
		try
		{
			return (indices.NumGridCells > 0) ? ((int)Mathf.Sqrt(indices.NumGridCells)) : 0;
		}
		catch
		{
			return 0;
		}
	}
}
