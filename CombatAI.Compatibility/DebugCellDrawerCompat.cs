using System;
using System.Collections;
using System.Reflection;

namespace CombatAI.Compatibility;

public static class DebugCellDrawerCompat
{
	public static void ClearDebugCells(object debugDrawerObj)
	{
		if (debugDrawerObj == null)
		{
			return;
		}
		Type t = debugDrawerObj.GetType();
		FieldInfo f = t.GetField("debugCells", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null)
		{
			if (f.GetValue(debugDrawerObj) is IList list)
			{
				list.Clear();
			}
			return;
		}
		PropertyInfo p = t.GetProperty("DebugCells", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null && p.GetValue(debugDrawerObj) is IList list2)
		{
			list2.Clear();
		}
	}
}
