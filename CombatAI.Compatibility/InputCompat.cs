using System;
using System.Reflection;
using UnityEngine;

namespace CombatAI.Compatibility;

public static class InputCompat
{
	public static bool AnyKey()
	{
		try
		{
			Type t = TryGetInputType();
			if (t == null)
			{
				return false;
			}
			PropertyInfo p = t.GetProperty("anyKey", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (p != null)
			{
				return (bool)p.GetValue(null);
			}
			FieldInfo f = t.GetField("anyKey", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (f != null)
			{
				return (bool)f.GetValue(null);
			}
		}
		catch
		{
		}
		return false;
	}

	public static bool GetKey(KeyCode key)
	{
		try
		{
			Type t = TryGetInputType();
			if (t == null)
			{
				return false;
			}
			MethodInfo m = t.GetMethod("GetKey", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[1] { typeof(KeyCode) }, null);
			if (m != null)
			{
				return (bool)m.Invoke(null, new object[1] { key });
			}
			m = t.GetMethod("GetKey", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[1] { typeof(string) }, null);
			if (m != null)
			{
				return (bool)m.Invoke(null, new object[1] { key.ToString() });
			}
		}
		catch
		{
		}
		return false;
	}

	private static Type TryGetInputType()
	{
		string[] candidates = new string[4] { "UnityEngine.Input, UnityEngine.InputLegacyModule", "UnityEngine.Input, UnityEngine", "UnityEngine.InputLegacyModule.Input, UnityEngine.InputLegacyModule", "UnityEngine.Input, UnityEngine.CoreModule" };
		string[] array = candidates;
		foreach (string name in array)
		{
			try
			{
				Type t = Type.GetType(name);
				if (t != null)
				{
					return t;
				}
			}
			catch
			{
			}
		}
		return null;
	}
}
