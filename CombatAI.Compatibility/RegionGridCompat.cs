using System;
using System.Reflection;
using Verse;

namespace CombatAI.Compatibility;

public static class RegionGridCompat
{
	public static Region RegionAt(RegionGrid rg, int index)
	{
		if (rg == null)
		{
			return null;
		}
		Type t = rg.GetType();
		FieldInfo f = ReflectionHelpers.Field(t, "regionGrid", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null && f.GetValue(rg) is Array arr && index >= 0 && index < arr.Length)
		{
			return arr.GetValue(index) as Region;
		}
		PropertyInfo p = ReflectionHelpers.Property(t, "Item", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null)
		{
			try
			{
				return p.GetValue(rg, new object[1] { index }) as Region;
			}
			catch
			{
			}
		}
		MethodInfo m = ReflectionHelpers.Method(t, "GetRegionAt", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (m != null)
		{
			try
			{
				return m.Invoke(rg, new object[1] { index }) as Region;
			}
			catch
			{
			}
		}
		return null;
	}
}
