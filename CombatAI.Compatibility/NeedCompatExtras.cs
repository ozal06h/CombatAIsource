using System;
using System.Reflection;
using RimWorld;

namespace CombatAI.Compatibility;

public static class NeedCompatExtras
{
	public static float GetCurLevel(Need need)
	{
		if (need == null)
		{
			return 0f;
		}
		Type t = need.GetType();
		FieldInfo f = t.GetField("curLevelInt", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null)
		{
			object v = f.GetValue(need);
			if (v is float)
			{
				return (float)v;
			}
			if (v is double d)
			{
				return (float)d;
			}
		}
		PropertyInfo p = t.GetProperty("CurLevel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null)
		{
			object v2 = p.GetValue(need);
			if (v2 is float)
			{
				return (float)v2;
			}
			if (v2 is double d2)
			{
				return (float)d2;
			}
		}
		return 0f;
	}
}
