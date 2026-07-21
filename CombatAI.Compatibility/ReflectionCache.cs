using System;
using System.Collections.Concurrent;
using System.Reflection;

namespace CombatAI.Compatibility;

internal static class ReflectionCache
{
	private static readonly ConcurrentDictionary<string, FieldInfo> FieldCache = new ConcurrentDictionary<string, FieldInfo>();

	private static readonly ConcurrentDictionary<string, PropertyInfo> PropertyCache = new ConcurrentDictionary<string, PropertyInfo>();

	private static readonly ConcurrentDictionary<string, MethodInfo> MethodCache = new ConcurrentDictionary<string, MethodInfo>();

	private static string Key(Type t, string name, BindingFlags flags)
	{
		string[] obj = new string[5] { t.FullName, ":", name, ":", null };
		int num = (int)flags;
		obj[4] = num.ToString();
		return string.Concat(obj);
	}

	public static FieldInfo GetField(Type t, string name, BindingFlags flags)
	{
		if (t == null || string.IsNullOrEmpty(name))
		{
			return null;
		}
		string k = Key(t, name, flags);
		return FieldCache.GetOrAdd(k, (string _) => t.GetField(name, flags));
	}

	public static PropertyInfo GetProperty(Type t, string name, BindingFlags flags)
	{
		if (t == null || string.IsNullOrEmpty(name))
		{
			return null;
		}
		string k = Key(t, name, flags);
		return PropertyCache.GetOrAdd(k, (string _) => t.GetProperty(name, flags));
	}

	public static MethodInfo GetMethod(Type t, string name, BindingFlags flags, Type[] paramTypes = null)
	{
		if (t == null || string.IsNullOrEmpty(name))
		{
			return null;
		}
		string sig = ((paramTypes == null) ? "#" : string.Join(",", Array.ConvertAll(paramTypes, (Type p) => p?.FullName ?? "?")));
		string[] obj = new string[7] { t.FullName, ":", name, ":", null, null, null };
		int num = (int)flags;
		obj[4] = num.ToString();
		obj[5] = ":";
		obj[6] = sig;
		string k = string.Concat(obj);
		return MethodCache.GetOrAdd(k, delegate
		{
			try
			{
				if (paramTypes == null)
				{
					return t.GetMethod(name, flags);
				}
				return t.GetMethod(name, flags, null, paramTypes, null);
			}
			catch
			{
				return (MethodInfo)null;
			}
		});
	}
}
