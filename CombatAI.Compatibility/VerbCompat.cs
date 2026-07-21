using System;
using System.Reflection;
using Verse;

namespace CombatAI.Compatibility;

public static class VerbCompat
{
	private static MethodInfo FindMethodSafe(Type t, string name, Type[] paramTypes)
	{
		try
		{
			return t.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, paramTypes, null);
		}
		catch (AmbiguousMatchException)
		{
		}
		try
		{
			MethodInfo[] methods = t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo mi in methods)
			{
				if (mi.Name != name)
				{
					continue;
				}
				ParameterInfo[] ps = mi.GetParameters();
				if (ps.Length != paramTypes.Length)
				{
					continue;
				}
				bool ok = true;
				for (int j = 0; j < ps.Length; j++)
				{
					Type pType = ps[j].ParameterType;
					Type desired = paramTypes[j];
					if (!(pType == desired) && (!pType.IsByRef || !(pType.GetElementType() == desired)) && !(pType.Name == desired.Name))
					{
						ok = false;
						break;
					}
				}
				if (ok)
				{
					return mi;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	public static bool CanHitCellFromCellIgnoringRange(Verb verb, IntVec3 from, IntVec3 to)
	{
		if (verb == null)
		{
			return false;
		}
		Type t = verb.GetType();
		MethodInfo m = FindMethodSafe(t, "CanHitCellFromCellIgnoringRange", new Type[2]
		{
			typeof(IntVec3),
			typeof(IntVec3)
		});
		if (m != null)
		{
			try
			{
				return (bool)m.Invoke(verb, new object[2] { from, to });
			}
			catch
			{
			}
		}
		m = FindMethodSafe(t, "CanHitCellFromCell", new Type[3]
		{
			typeof(IntVec3),
			typeof(IntVec3),
			typeof(bool)
		});
		if (m != null)
		{
			try
			{
				return (bool)m.Invoke(verb, new object[3] { from, to, true });
			}
			catch
			{
			}
		}
		m = FindMethodSafe(t, "CanHitTargetFrom", new Type[2]
		{
			typeof(IntVec3),
			typeof(LocalTargetInfo)
		});
		if (m != null)
		{
			try
			{
				LocalTargetInfo target = new LocalTargetInfo(to);
				return (bool)m.Invoke(verb, new object[2] { from, target });
			}
			catch
			{
			}
		}
		return false;
	}

	public static bool CanHitFromCellIgnoringRange(Verb verb, IntVec3 from, LocalTargetInfo target, out float dist)
	{
		dist = 0f;
		if (verb == null)
		{
			return false;
		}
		Type t = verb.GetType();
		MethodInfo m = FindMethodSafe(t, "CanHitFromCellIgnoringRange", new Type[3]
		{
			typeof(IntVec3),
			typeof(LocalTargetInfo),
			typeof(float).MakeByRefType()
		});
		if (m != null)
		{
			try
			{
				object[] args = new object[3] { from, target, 0f };
				if (m.Invoke(verb, args) is bool b)
				{
					try
					{
						if (m.GetParameters().Length >= 3 && m.GetParameters()[2].ParameterType.IsByRef)
						{
							dist = (float)args[2];
						}
					}
					catch
					{
					}
					return b;
				}
			}
			catch
			{
			}
		}
		m = FindMethodSafe(t, "CanHitTargetFrom", new Type[2]
		{
			typeof(IntVec3),
			typeof(LocalTargetInfo)
		});
		if (m != null)
		{
			try
			{
				bool r = (bool)m.Invoke(verb, new object[2] { from, target });
				if (r)
				{
					dist = from.DistanceTo(target.Cell);
				}
				return r;
			}
			catch
			{
			}
		}
		return false;
	}
}
