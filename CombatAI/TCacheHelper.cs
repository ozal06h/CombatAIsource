using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace CombatAI;

public static class TCacheHelper
{
	internal static class IndexGetter<T> where T : notnull
	{
		internal static readonly bool indexable;

		internal unsafe static readonly delegate*<T, int> Default;

		unsafe static IndexGetter()
		{
			MethodInfo[] methods = typeof(Methods).GetMethods(AccessTools.all);
			foreach (MethodInfo method in methods)
			{
				if (method.ReturnType == typeof(int))
				{
					ParameterInfo[] parameterInfos = method.GetParameters();
					if (parameterInfos.Length == 1 && parameterInfos[0].ParameterType.IsAssignableFrom(typeof(T)))
					{
						Default = (delegate*<T, int>)(void*)method.MethodHandle.GetFunctionPointer();
						indexable = true;
						break;
					}
				}
			}
		}
	}

	private static class Methods
	{
		public static int Def(Def def)
		{
			return def.index;
		}

		public static int Thing(Thing thing)
		{
			return thing.thingIDNumber;
		}

		public static int ThingComp(ThingComp comp)
		{
			return comp.parent.thingIDNumber;
		}

		public static int Map(Map map)
		{
			return map.uniqueID;
		}

		public static int DesignationManager(DesignationManager manager)
		{
			return manager.map.uniqueID;
		}

		public static int Room(Room room)
		{
			return room.ID;
		}

		public static int Ideo(Ideo ideo)
		{
			return ideo.id;
		}

		public static int HediffSet(HediffSet set)
		{
			return set.pawn.thingIDNumber;
		}

		public static int Bill(Bill bill)
		{
			if (bill == null)
			{
				return 0;
			}
			Type t = bill.GetType();
			FieldInfo f = t.GetField("loadID", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (f != null)
			{
				object v = f.GetValue(bill);
				if (v is int)
				{
					return (int)v;
				}
			}
			PropertyInfo p = t.GetProperty("loadID", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (p != null)
			{
				object v2 = p.GetValue(bill);
				if (v2 is int)
				{
					return (int)v2;
				}
			}
			return bill.GetHashCode();
		}
	}

	public static readonly List<Action> clearFuncs = new List<Action>();

	public static void ClearCache()
	{
		for (int i = 0; i < clearFuncs.Count; i++)
		{
			Action action = clearFuncs[i];
			action();
		}
	}
}
