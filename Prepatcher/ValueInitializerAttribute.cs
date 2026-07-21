using System;

namespace Prepatcher;

[AttributeUsage(AttributeTargets.Method)]
public class ValueInitializerAttribute : Attribute
{
	public ValueInitializerAttribute(string initializerMethod)
	{
	}
}
