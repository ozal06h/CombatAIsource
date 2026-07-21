using System;
using System.Reflection;
using Verse;
using Verse.AI;

namespace CombatAI.Compatibility;

public static class PathFinderCompat
{
	public static PawnPath FindPath(Map map, IntVec3 start, IntVec3 dest, Pawn pawn)
	{
		if (map == null)
		{
			return null;
		}
		try
		{
			Type mapType = map.GetType();
			FieldInfo pfField = ReflectionHelpers.Field(mapType, "pathFinder", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			object pf = ((pfField != null) ? pfField.GetValue(map) : null);
			if (pf == null)
			{
				PropertyInfo pfProp = ReflectionHelpers.Property(mapType, "pathFinder", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (pfProp != null)
				{
					pf = pfProp.GetValue(map);
				}
			}
			if (pf != null)
			{
				Type pfType = pf.GetType();
				MethodInfo m = ReflectionHelpers.Method(pfType, "FindPath", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, new Type[3]
				{
					typeof(IntVec3),
					typeof(IntVec3),
					typeof(Pawn)
				});
				if (m != null)
				{
					return m.Invoke(pf, new object[3] { start, dest, pawn }) as PawnPath;
				}
				m = ReflectionHelpers.Method(pfType, "FindPath", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, new Type[3]
				{
					typeof(IntVec3),
					typeof(IntVec3),
					typeof(TraverseParms)
				});
				if (m != null)
				{
					TraverseParms tp = TraverseParms.For(pawn);
					return m.Invoke(pf, new object[3] { start, dest, tp }) as PawnPath;
				}
				m = ReflectionHelpers.Method(pfType, "FindPath", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (m != null)
				{
					try
					{
						return m.Invoke(pf, new object[3] { start, dest, pawn }) as PawnPath;
					}
					catch
					{
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}
}
