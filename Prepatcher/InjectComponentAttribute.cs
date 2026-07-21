using System;

namespace Prepatcher;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Field)]
public class InjectComponentAttribute : Attribute
{
}
