using System;
using System.Reflection;
using CombatAI.Comps;
using HarmonyLib;
using RimWorld;
using Verse;

namespace CombatAI.Patches;

public static class FloatMenuMakerMap_Patch
{
	[HarmonyPatch]
	public static class FloatMenuMakerMap_PawnGotoAction_Patch
	{
		public static MethodInfo TargetMethod()
		{
			MethodInfo mi = AccessTools.Method(typeof(FloatMenuMakerMap), "PawnGotoAction", new Type[3]
			{
				typeof(IntVec3),
				typeof(Pawn),
				typeof(IntVec3)
			}, (Type[])null);
			if (mi != null)
			{
				return mi;
			}
			MethodInfo[] methods = typeof(FloatMenuMakerMap).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo m in methods)
			{
				if (!(m.Name != "PawnGotoAction"))
				{
					ParameterInfo[] ps = m.GetParameters();
					if (ps.Length == 3)
					{
						return m;
					}
				}
			}
			return typeof(FloatMenuMakerMap_PawnGotoAction_Patch).GetMethod("Noop", BindingFlags.Static | BindingFlags.NonPublic);
		}

		private static void Noop(IntVec3 clickCell, Pawn pawn, IntVec3 dest)
		{
		}

		public static void Postfix(IntVec3 clickCell, Pawn pawn, IntVec3 dest)
		{
			if (pawn != null && pawn.Faction.IsPlayerSafe())
			{
				ThingComp_CombatAI comp = pawn.GetComp<ThingComp_CombatAI>();
				if (comp != null)
				{
					comp.forcedTarget = LocalTargetInfo.Invalid;
				}
			}
		}
	}
}
