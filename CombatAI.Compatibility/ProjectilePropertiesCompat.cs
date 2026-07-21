using System;
using System.Reflection;

namespace CombatAI.Compatibility;

public static class ProjectilePropertiesCompat
{
	public static float GetDamageAmount(object projProps)
	{
		if (projProps == null)
		{
			return 0f;
		}
		Type t = projProps.GetType();
		FieldInfo f = t.GetField("damageAmountBase", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null)
		{
			object v = f.GetValue(projProps);
			if (v is float)
			{
				return (float)v;
			}
			if (v is double d)
			{
				return (float)d;
			}
		}
		PropertyInfo p = t.GetProperty("damageAmount", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null)
		{
			object v2 = p.GetValue(projProps);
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

	public static float GetArmorPenetration(object projProps)
	{
		if (projProps == null)
		{
			return 0f;
		}
		Type t = projProps.GetType();
		MethodInfo[] methods = t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		MethodInfo[] array = methods;
		foreach (MethodInfo m in array)
		{
			if (m.Name != "GetArmorPenetration")
			{
				continue;
			}
			ParameterInfo[] ps = m.GetParameters();
			try
			{
				if (ps.Length == 0)
				{
					object r = m.Invoke(projProps, null);
					if (r is float f)
					{
						return f;
					}
					if (r is double d)
					{
						return (float)d;
					}
					if (r is int i2)
					{
						return i2;
					}
				}
				else if (ps.Length == 1)
				{
					Type p0 = ps[0].ParameterType;
					object arg = null;
					arg = ((!(p0 == typeof(int)) && !(p0 == typeof(float)) && !(p0 == typeof(double))) ? null : Convert.ChangeType(1, p0));
					object r2 = m.Invoke(projProps, new object[1] { arg });
					if (r2 is float f2)
					{
						return f2;
					}
					if (r2 is double d2)
					{
						return (float)d2;
					}
					if (r2 is int i3)
					{
						return i3;
					}
				}
			}
			catch
			{
			}
		}
		return 0f;
	}
}
