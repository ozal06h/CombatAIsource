using System.Collections.Generic;
using System.Reflection;
using Verse;
using Verse.AI;

namespace CombatAI.Compatibility;

internal static class PawnPathCompat
{
	private static readonly FieldInfo nodesField = typeof(PawnPath).GetField("nodes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

	private static readonly FieldInfo curNodeIndexField = typeof(PawnPath).GetField("curNodeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

	public static IList<IntVec3> GetNodes(this PawnPath path)
	{
		if (path == null)
		{
			return null;
		}
		if (nodesField != null)
		{
			object val = nodesField.GetValue(path);
			if (val is IList<IntVec3> list)
			{
				return list;
			}
			if (val is IntVec3[] arr)
			{
				return arr;
			}
		}
		PropertyInfo prop = typeof(PawnPath).GetProperty("Nodes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (prop != null)
		{
			object val2 = prop.GetValue(path);
			if (val2 is IList<IntVec3> list2)
			{
				return list2;
			}
		}
		return null;
	}

	public static int GetCurNodeIndex(this PawnPath path)
	{
		if (path == null)
		{
			return -1;
		}
		if (curNodeIndexField != null)
		{
			object val = curNodeIndexField.GetValue(path);
			if (val is int)
			{
				return (int)val;
			}
		}
		PropertyInfo prop = typeof(PawnPath).GetProperty("CurNodeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (prop != null)
		{
			object val2 = prop.GetValue(path);
			if (val2 is int)
			{
				return (int)val2;
			}
		}
		return -1;
	}
}
