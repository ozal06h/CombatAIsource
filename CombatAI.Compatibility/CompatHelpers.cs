using System;
using System.Reflection;
using RimWorld;
using Verse;
using Verse.AI;

namespace CombatAI.Compatibility;

public static class CompatHelpers
{
	public static Pawn GetPawn(object owner)
	{
		if (owner == null)
		{
			return null;
		}
		Type t = owner.GetType();
		PropertyInfo p = t.GetProperty("pawn", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null)
		{
			object v = p.GetValue(owner);
			if (v is Pawn pw)
			{
				return pw;
			}
		}
		PropertyInfo p2 = t.GetProperty("Pawn", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p2 != null)
		{
			object v2 = p2.GetValue(owner);
			if (v2 is Pawn pw2)
			{
				return pw2;
			}
		}
		FieldInfo f = t.GetField("pawn", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null)
		{
			object v3 = f.GetValue(owner);
			if (v3 is Pawn pf)
			{
				return pf;
			}
		}
		return null;
	}

	public static Map GetMap(object owner)
	{
		if (owner == null)
		{
			return null;
		}
		Type t = owner.GetType();
		PropertyInfo p = t.GetProperty("map", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null)
		{
			object v = p.GetValue(owner);
			if (v is Map m)
			{
				return m;
			}
		}
		PropertyInfo p2 = t.GetProperty("Map", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p2 != null)
		{
			object v2 = p2.GetValue(owner);
			if (v2 is Map m2)
			{
				return m2;
			}
		}
		FieldInfo f = t.GetField("map", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null)
		{
			object v3 = f.GetValue(owner);
			if (v3 is Map mf)
			{
				return mf;
			}
		}
		return null;
	}

	public static bool IsTurretManned(Building_TurretGun turret)
	{
		if (turret == null)
		{
			return false;
		}
		Type t = turret.GetType();
		PropertyInfo p = t.GetProperty("MannableComp", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		object comp = null;
		if (p != null)
		{
			comp = p.GetValue(turret);
		}
		else
		{
			FieldInfo f = t.GetField("mannableComp", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (f != null)
			{
				comp = f.GetValue(turret);
			}
		}
		if (comp == null)
		{
			return false;
		}
		Type ct = comp.GetType();
		PropertyInfo mp = ct.GetProperty("MannedNow", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (mp != null)
		{
			object v = mp.GetValue(comp);
			if (v is bool)
			{
				return (bool)v;
			}
		}
		FieldInfo mf = ct.GetField("mannedNow", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (mf != null)
		{
			object v2 = mf.GetValue(comp);
			if (v2 is bool)
			{
				return (bool)v2;
			}
		}
		return false;
	}

	public static bool DormantIsAwake(object dormant)
	{
		if (dormant == null)
		{
			return false;
		}
		Type t = dormant.GetType();
		PropertyInfo p = t.GetProperty("Awake", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null)
		{
			object v = p.GetValue(dormant);
			if (v is bool)
			{
				return (bool)v;
			}
		}
		FieldInfo f = t.GetField("awake", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null)
		{
			object v2 = f.GetValue(dormant);
			if (v2 is bool)
			{
				return (bool)v2;
			}
		}
		return false;
	}

	public static bool DormantWaitingToWakeUp(object dormant)
	{
		if (dormant == null)
		{
			return false;
		}
		Type t = dormant.GetType();
		PropertyInfo p = t.GetProperty("WaitingToWakeUp", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null)
		{
			object v = p.GetValue(dormant);
			if (v is bool)
			{
				return (bool)v;
			}
		}
		FieldInfo f = t.GetField("waitingToWakeUp", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null)
		{
			object v2 = f.GetValue(dormant);
			if (v2 is bool)
			{
				return (bool)v2;
			}
		}
		return false;
	}

	public static void RegionwiseBFSWorker_NoOut(IntVec3 root, Map map, ThingRequest request, PathEndMode pe, TraverseParms tp, Predicate<Thing> validator, Func<Thing, float> func, int a, int b, int c)
	{
		try
		{
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly asm in assemblies)
			{
				Type t = asm.GetType("Verse.GenClosest") ?? asm.GetType("GenClosest");
				if (t == null)
				{
					continue;
				}
				MethodInfo[] methods = t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				MethodInfo[] array = methods;
				foreach (MethodInfo m in array)
				{
					if (m.Name != "RegionwiseBFSWorker")
					{
						continue;
					}
					ParameterInfo[] parameters = m.GetParameters();
					if (parameters.Length >= 11)
					{
						object[] args = new object[parameters.Length];
						args[0] = root;
						args[1] = map;
						args[2] = request;
						args[3] = pe;
						args[4] = tp;
						args[5] = validator;
						args[6] = func;
						args[7] = a;
						args[8] = b;
						args[9] = c;
						if (parameters.Length > 10)
						{
							args[10] = 0;
						}
						for (int k = 11; k < parameters.Length; k++)
						{
							args[k] = GetDefault(parameters[k].ParameterType);
						}
						m.Invoke(null, args);
						return;
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Error($"Compat RegionwiseBFSWorker failed: {arg}");
		}
	}

	private static object GetDefault(Type t)
	{
		if (!t.IsValueType)
		{
			return null;
		}
		return Activator.CreateInstance(t);
	}

	public static void SetBoolField(object obj, string name, bool value)
	{
		if (obj == null)
		{
			return;
		}
		Type t = obj.GetType();
		PropertyInfo p = t.GetProperty(name, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null && p.PropertyType == typeof(bool))
		{
			p.SetValue(obj, value);
			return;
		}
		FieldInfo f = t.GetField(name, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null && f.FieldType == typeof(bool))
		{
			f.SetValue(obj, value);
		}
	}
}
