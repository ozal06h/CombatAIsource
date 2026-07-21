using System;
using System.Reflection;
using RimWorld;

namespace CombatAI.Compatibility;

public static class DoorCompat
{
	public static float GetOpenPct(Building_Door door)
	{
		if (door == null)
		{
			return 0f;
		}
		Type t = door.GetType();
		PropertyInfo p = t.GetProperty("OpenPct", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null)
		{
			object v = p.GetValue(door);
			if (v is float)
			{
				return (float)v;
			}
			if (v is double d)
			{
				return (float)d;
			}
		}
		FieldInfo ffield = t.GetField("openPct", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (ffield != null)
		{
			object v2 = ffield.GetValue(door);
			if (v2 is float)
			{
				return (float)v2;
			}
			if (v2 is double dd)
			{
				return (float)dd;
			}
		}
		return 0f;
	}
}
