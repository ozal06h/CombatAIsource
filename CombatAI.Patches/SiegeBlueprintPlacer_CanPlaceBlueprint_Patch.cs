using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;

namespace CombatAI.Patches;

public static class SiegeBlueprintPlacer_CanPlaceBlueprint_Patch
{
	private static readonly MethodBase _target = AccessTools.Method(typeof(SiegeBlueprintPlacer), "CanPlaceBlueprintAt", (Type[])null, (Type[])null);

	public static void Register(Harmony harmony)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Expected O, but got Unknown
		//IL_0045: Expected O, but got Unknown
		if (!(_target == null))
		{
			harmony.Patch(_target, new HarmonyMethod(typeof(SiegeBlueprintPlacer_CanPlaceBlueprint_Patch), "Prefix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, new HarmonyMethod(typeof(SiegeBlueprintPlacer_CanPlaceBlueprint_Patch), "Finalizer", (Type[])null));
		}
	}

	public static void Prefix(out bool __state)
	{
		__state = false;
		if (Finder.Settings.FogOfWar_Enabled)
		{
			FogGrid_IsFogged_Patch.PushSuppressCAIFogOnly();
			__state = true;
		}
	}

	public static Exception Finalizer(Exception __exception, bool __state)
	{
		if (__state)
		{
			FogGrid_IsFogged_Patch.PopSuppressCAIFogOnly();
		}
		return __exception;
	}
}
