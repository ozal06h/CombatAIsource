using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;
using Verse.AI;

namespace CombatAI.Patches;

public static class Pawn_PathFollower_Patch
{
	[HarmonyPatch(typeof(Pawn_PathFollower), "SetupMoveIntoNextCell")]
	private static class Pawn_PathFollower__Patch
	{
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
		{
			MethodInfo from = AccessTools.Method(typeof(GenGrid), "WalkableBy", new Type[3]
			{
				typeof(IntVec3),
				typeof(Map),
				typeof(Pawn)
			}, (Type[])null);
			MethodInfo to = AccessTools.Method(typeof(Pawn_PathFollower_Patch), "WalkableBy", (Type[])null, (Type[])null);
			if (from != null && to != null)
			{
				return Transpilers.MethodReplacer(instructions, (MethodBase)from, (MethodBase)to);
			}
			return instructions;
		}
	}

	private static bool WalkableBy(IntVec3 cell, Map map, Pawn pawn)
	{
		if (Finder.Settings.Debug)
		{
			if (map != null)
			{
				return cell.WalkableBy(map, pawn);
			}
			return true;
		}
		return true;
	}
}
