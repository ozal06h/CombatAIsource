using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace CombatAI.Patches;

public static class JobGiver_AITrashBuildingsDistant_Patch
{
	[HarmonyPatch(typeof(JobGiver_AITrashBuildingsDistant), "TryGiveJob")]
	private static class JobGiver_AITrashBuildingsDistant_TryGiveJob_Patch
	{
		public static bool Prefix(Pawn pawn)
		{
			if (pawn == null)
			{
				return true;
			}
			if (lastGaveById.TryGetValue(pawn.thingIDNumber, out var ticks) && GenTicks.TicksGame - ticks < 30)
			{
				return false;
			}
			try
			{
				if (pawn.TryGetSightReader(out var reader) && reader.GetVisibilityToEnemies(pawn.Position) > 0f)
				{
					return false;
				}
			}
			catch
			{
			}
			return true;
		}

		public static void Postfix(Pawn pawn, Job __result)
		{
			if (pawn != null)
			{
				if (__result != null)
				{
					lastGaveById[pawn.thingIDNumber] = GenTicks.TicksGame;
				}
				else
				{
					lastGaveById[pawn.thingIDNumber] = GenTicks.TicksGame + 20;
				}
			}
		}
	}

	private static readonly Dictionary<int, int> lastGaveById = new Dictionary<int, int>();

	public static void ClearCache()
	{
		lastGaveById.Clear();
	}
}
