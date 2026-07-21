using System;
using System.Reflection;
using Verse;
using Verse.AI;

namespace CombatAI.Compatibility;

public static class PawnPathCompatExtras
{
	public static bool IsPawnMoving(Pawn pawn)
	{
		if (pawn == null)
		{
			return false;
		}
		Pawn_PathFollower pather = pawn.pather;
		if (pather == null)
		{
			return false;
		}
		Type t = pather.GetType();
		PropertyInfo p = t.GetProperty("MovingNow", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null)
		{
			object v = p.GetValue(pather);
			if (v is bool)
			{
				return (bool)v;
			}
		}
		FieldInfo f = t.GetField("moving", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null)
		{
			object v2 = f.GetValue(pather);
			if (v2 is bool)
			{
				return (bool)v2;
			}
		}
		return false;
	}
}
