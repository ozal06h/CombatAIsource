using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace CombatAI.Compatibility;

public static class WindowStackCompat
{
	public static IEnumerable<Window> Windows(WindowStack ws)
	{
		if (ws == null)
		{
			return Enumerable.Empty<Window>();
		}
		Type t = ws.GetType();
		FieldInfo f = ReflectionHelpers.Field(t, "windows", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null)
		{
			if (f.GetValue(ws) is IEnumerable<Window> e)
			{
				return e;
			}
			if (f.GetValue(ws) is IEnumerable ie)
			{
				return ie.Cast<Window>();
			}
		}
		PropertyInfo p = ReflectionHelpers.Property(t, "Windows", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null && p.GetValue(ws) is IEnumerable<Window> e2)
		{
			return e2;
		}
		return Enumerable.Empty<Window>();
	}
}
