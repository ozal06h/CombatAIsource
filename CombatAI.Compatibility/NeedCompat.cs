using System;
using System.Reflection;
using RimWorld;

namespace CombatAI.Compatibility;

public static class NeedCompat
{
	public static long GetLastRestTick(Need need)
	{
		if (need == null)
		{
			return 0L;
		}
		Type t = need.GetType();
		FieldInfo f = t.GetField("lastRestTick", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null)
		{
			object v = f.GetValue(need);
			if (v is long)
			{
				return (long)v;
			}
			if (v is int i)
			{
				return i;
			}
		}
		PropertyInfo p = t.GetProperty("LastRestTick", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null)
		{
			object v2 = p.GetValue(need);
			if (v2 is long)
			{
				return (long)v2;
			}
			if (v2 is int i2)
			{
				return i2;
			}
		}
		return 0L;
	}
}
