using System;
using System.Reflection;

namespace CombatAI.Compatibility;

internal static class ReflectionHelpers
{
	public static FieldInfo Field(Type t, string name, BindingFlags flags)
	{
		return ReflectionCache.GetField(t, name, flags);
	}

	public static PropertyInfo Property(Type t, string name, BindingFlags flags)
	{
		return ReflectionCache.GetProperty(t, name, flags);
	}

	public static MethodInfo Method(Type t, string name, BindingFlags flags, Type[] paramTypes = null)
	{
		return ReflectionCache.GetMethod(t, name, flags, paramTypes);
	}
}
