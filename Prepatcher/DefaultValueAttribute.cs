using System;

namespace Prepatcher;

[AttributeUsage(AttributeTargets.Field)]
public class DefaultValueAttribute : Attribute
{
	public DefaultValueAttribute(object value)
	{
	}
}
