using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace CombatAI.Compatibility;

public static class ThingWithCompsCompat
{
	public static IList<ThingComp> GetComps(ThingWithComps thing)
	{
		if (thing == null)
		{
			return null;
		}
		Type t = thing.GetType();
		FieldInfo f = ReflectionHelpers.Field(t, "comps", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null)
		{
			if (f.GetValue(thing) is IList<ThingComp> v)
			{
				return v;
			}
			if (f.GetValue(thing) is ThingComp[] arr)
			{
				return arr.ToList();
			}
		}
		PropertyInfo p = ReflectionHelpers.Property(t, "AllComps", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null && p.GetValue(thing) is IList<ThingComp> v2)
		{
			return v2;
		}
		FieldInfo f2 = ReflectionHelpers.Field(t, "compsByType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f2 != null && f2.GetValue(thing) is IDictionary dict)
		{
			List<ThingComp> outList = new List<ThingComp>();
			{
				foreach (object value in dict.Values)
				{
					if (value is ThingComp[] arr2)
					{
						outList.AddRange(arr2);
					}
					else if (value is IEnumerable<ThingComp> ie)
					{
						outList.AddRange(ie);
					}
				}
				return outList;
			}
		}
		return null;
	}

	public static T GetComp<T>(ThingWithComps thing) where T : ThingComp
	{
		IList<ThingComp> comps = GetComps(thing);
		if (comps == null)
		{
			return null;
		}
		for (int i = 0; i < comps.Count; i++)
		{
			if (comps[i] is T t)
			{
				return t;
			}
		}
		return null;
	}
}
