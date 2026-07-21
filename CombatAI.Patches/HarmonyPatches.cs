using System;
using Verse;

namespace CombatAI.Patches;

public static class HarmonyPatches
{
	public static void Initialize()
	{
		LongEventHandler.QueueLongEvent(PatchAll, "CombatAI.Preparing", doAsynchronously: false, null);
		MainMenuDrawer_Patch.Patch();
		PawnRenderer_Patch.Patch();
		Selector_Patch.Patch();
		LabelSuppressor_Patch.Patch();
	}

	private static void PatchAll()
	{
		Log.Message("ISMA: Applying patches");
		Finder.Harmony.PatchAll();
		try
		{
			PathFinder_Patch.Patch(Finder.Harmony);
		}
		catch
		{
		}
		try
		{
			SiegeBlueprintPlacer_CanPlaceBlueprint_Patch.Register(Finder.Harmony);
		}
		catch
		{
		}
		try
		{
			Building_TurretGun_Patch.Register(Finder.Harmony);
		}
		catch (Exception arg)
		{
			Log.Error($"ISMA: Failed to register Building_TurretGun gate patch: {arg}");
		}
	}
}
