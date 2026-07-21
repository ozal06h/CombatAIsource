using System;
using System.Reflection;
using Verse;
using Verse.AI;

namespace CombatAI.Compatibility;

public static class ThinkNodeCompat
{
	public static ThinkTreeDef GetTreeDef(ThinkNode_Subtree subtree)
	{
		if (subtree == null)
		{
			return null;
		}
		Type t = subtree.GetType();
		PropertyInfo p = t.GetProperty("treeDef", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null && p.GetValue(subtree) is ThinkTreeDef v)
		{
			return v;
		}
		FieldInfo f = t.GetField("treeDef", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null && f.GetValue(subtree) is ThinkTreeDef v2)
		{
			return v2;
		}
		PropertyInfo p2 = t.GetProperty("TreeDef", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p2 != null && p2.GetValue(subtree) is ThinkTreeDef v3)
		{
			return v3;
		}
		return null;
	}
}
