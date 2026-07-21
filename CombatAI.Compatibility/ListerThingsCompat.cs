using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace CombatAI.Compatibility;

public static class ListerThingsCompat
{
	public static bool TryGetThingsByDef(ListerThings lister, ThingDef def, out List<Thing> outList)
	{
		outList = null;
		if (lister == null || def == null)
		{
			return false;
		}
		Type t = lister.GetType();
		FieldInfo f = t.GetField("listsByDef", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null && f.GetValue(lister) is IDictionary dict && dict.Contains(def) && dict[def] is List<Thing> v)
		{
			outList = v;
			return true;
		}
		MethodInfo m = t.GetMethod("ThingsOfDef", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (m != null)
		{
			try
			{
				if (m.Invoke(lister, new object[1] { def }) is IEnumerable res)
				{
					outList = res.Cast<Thing>().ToList();
					return true;
				}
			}
			catch
			{
			}
		}
		return false;
	}
}
