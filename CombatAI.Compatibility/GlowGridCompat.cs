using System;
using System.Reflection;
using Verse;

namespace CombatAI.Compatibility;

public static class GlowGridCompat
{
	public static ColorInt[] GetGlowGrid(object glowGrid)
	{
		if (glowGrid == null)
		{
			return null;
		}
		Type t = glowGrid.GetType();
		FieldInfo f = t.GetField("glowGrid", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null && f.GetValue(glowGrid) is ColorInt[] v)
		{
			return v;
		}
		PropertyInfo p = t.GetProperty("GlowGrid", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null && p.GetValue(glowGrid) is ColorInt[] v2)
		{
			return v2;
		}
		return null;
	}
}
