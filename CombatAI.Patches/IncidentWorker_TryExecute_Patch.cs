using System;
using HarmonyLib;
using RimWorld;

namespace CombatAI.Patches;

[HarmonyPatch(typeof(IncidentWorker), "TryExecute")]
public static class IncidentWorker_TryExecute_Patch
{
	[HarmonyPrefix]
	public static void Prefix(out bool __state)
	{
		__state = false;
		if (Finder.Settings.FogOfWar_Enabled)
		{
			FogGrid_IsFogged_Patch.PushSuppressCAIFogOnly();
			FogGrid_IsFogged_Patch.PushIgnoreVanillaUnexploredOnMapEdge();
			__state = true;
		}
	}

	[HarmonyFinalizer]
	public static Exception Finalizer(Exception __exception, bool __state)
	{
		if (__state)
		{
			FogGrid_IsFogged_Patch.PopIgnoreVanillaUnexploredOnMapEdge();
			FogGrid_IsFogged_Patch.PopSuppressCAIFogOnly();
		}
		return __exception;
	}
}
