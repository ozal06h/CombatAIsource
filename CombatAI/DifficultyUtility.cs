using System;
using System.Linq;
using RimWorld;
using Verse;

namespace CombatAI;

public static class DifficultyUtility
{
	public static void SetDifficulty(Difficulty difficulty)
	{
		float sappingTech = 1f;
		Finder.Settings.ResetTechSettings();
		switch (difficulty)
		{
		case Difficulty.Easy:
			Finder.Settings.Pathfinding_DestWeight = 0.875f;
			Finder.Settings.Caster_Enabled = false;
			foreach (ThingDef def4 in DefDatabase<ThingDef>.AllDefs.Where((ThingDef d) => d.race != null))
			{
				Settings.DefKindAISettings settings4 = Finder.Settings.GetDefKindSettings(def4, null);
				settings4.Temperature_Enabled = true;
				settings4.Pather_Enabled = true;
				settings4.Pather_KillboxKiller = false;
				settings4.React_Enabled = false;
				settings4.Retreat_Enabled = false;
				foreach (PawnKindDef kind4 in DefDatabase<PawnKindDef>.AllDefs.Where((PawnKindDef d) => d.race == def4))
				{
					settings4 = Finder.Settings.GetDefKindSettings(def4, kind4);
					settings4.Temperature_Enabled = true;
					settings4.Pather_Enabled = true;
					settings4.Pather_KillboxKiller = false;
					settings4.React_Enabled = false;
					settings4.Retreat_Enabled = false;
				}
			}
			Finder.Settings.Targeter_Enabled = false;
			Finder.Settings.PerformanceOpt_Enabled = true;
			Finder.Settings.Flank_Enabled = false;
			Finder.Settings.LateralSpread_Enabled = false;
			Finder.Settings.Enable_Sprinting = false;
			Finder.Settings.Enable_Groups = false;
			Finder.Settings.Pathfinding_SappingMul = 1.5f;
			Finder.Settings.Pathfinding_SquadPathWidth = 1;
			Finder.Settings.SightSettings_FriendliesAndRaiders.interval = 1;
			if (Current.ProgramState != ProgramState.Playing)
			{
				Finder.Settings.SightSettings_FriendliesAndRaiders.buckets = 4;
			}
			Finder.Settings.SightSettings_Wildlife.interval = 6;
			if (Current.ProgramState != ProgramState.Playing)
			{
				Finder.Settings.SightSettings_Wildlife.buckets = 10;
			}
			Finder.Settings.SightSettings_MechsAndInsects.interval = 3;
			if (Current.ProgramState != ProgramState.Playing)
			{
				Finder.Settings.SightSettings_MechsAndInsects.buckets = 12;
			}
			break;
		case Difficulty.Normal:
			Finder.Settings.Pathfinding_DestWeight = 0.725f;
			Finder.Settings.Caster_Enabled = true;
			foreach (ThingDef def3 in DefDatabase<ThingDef>.AllDefs.Where((ThingDef d) => d.race != null))
			{
				Settings.DefKindAISettings settings3 = Finder.Settings.GetDefKindSettings(def3, null);
				settings3.Temperature_Enabled = true;
				settings3.Pather_Enabled = true;
				settings3.Pather_KillboxKiller = true;
				settings3.React_Enabled = true;
				settings3.Retreat_Enabled = false;
				foreach (PawnKindDef kind3 in DefDatabase<PawnKindDef>.AllDefs.Where((PawnKindDef d) => d.race == def3))
				{
					settings3 = Finder.Settings.GetDefKindSettings(def3, kind3);
					settings3.Temperature_Enabled = true;
					settings3.Pather_Enabled = true;
					settings3.Pather_KillboxKiller = true;
					settings3.React_Enabled = true;
					settings3.Retreat_Enabled = false;
				}
			}
			Finder.Settings.Targeter_Enabled = true;
			Finder.Settings.PerformanceOpt_Enabled = true;
			Finder.Settings.Flank_Enabled = true;
			Finder.Settings.LateralSpread_Enabled = true;
			Finder.Settings.Enable_Sprinting = false;
			Finder.Settings.Enable_Groups = true;
			Finder.Settings.Pathfinding_SappingMul = 1.3f;
			Finder.Settings.SightSettings_FriendliesAndRaiders.interval = 1;
			Finder.Settings.Pathfinding_SquadPathWidth = 2;
			if (Current.ProgramState != ProgramState.Playing)
			{
				Finder.Settings.SightSettings_FriendliesAndRaiders.buckets = 4;
			}
			Finder.Settings.SightSettings_Wildlife.interval = 3;
			if (Current.ProgramState != ProgramState.Playing)
			{
				Finder.Settings.SightSettings_Wildlife.buckets = 10;
			}
			Finder.Settings.SightSettings_MechsAndInsects.interval = 3;
			if (Current.ProgramState != ProgramState.Playing)
			{
				Finder.Settings.SightSettings_MechsAndInsects.buckets = 5;
			}
			break;
		case Difficulty.Hard:
			Finder.Settings.Pathfinding_DestWeight = 0.625f;
			Finder.Settings.Caster_Enabled = true;
			foreach (ThingDef def2 in DefDatabase<ThingDef>.AllDefs.Where((ThingDef d) => d.race != null))
			{
				Settings.DefKindAISettings settings2 = Finder.Settings.GetDefKindSettings(def2, null);
				settings2.Temperature_Enabled = true;
				settings2.Pather_Enabled = true;
				settings2.Pather_KillboxKiller = true;
				settings2.React_Enabled = true;
				settings2.Retreat_Enabled = true;
				foreach (PawnKindDef kind2 in DefDatabase<PawnKindDef>.AllDefs.Where((PawnKindDef d) => d.race == def2))
				{
					settings2 = Finder.Settings.GetDefKindSettings(def2, kind2);
					settings2.Temperature_Enabled = true;
					settings2.Pather_Enabled = true;
					settings2.Pather_KillboxKiller = true;
					settings2.React_Enabled = true;
					settings2.Retreat_Enabled = true;
				}
			}
			Finder.Settings.Targeter_Enabled = true;
			Finder.Settings.Flank_Enabled = true;
			Finder.Settings.LateralSpread_Enabled = true;
			Finder.Settings.PerformanceOpt_Enabled = true;
			Finder.Settings.Enable_Sprinting = false;
			Finder.Settings.Enable_Groups = true;
			Finder.Settings.Pathfinding_SappingMul = 1f;
			Finder.Settings.Pathfinding_SquadPathWidth = 4;
			Finder.Settings.SightSettings_FriendliesAndRaiders.interval = 1;
			if (Current.ProgramState != ProgramState.Playing)
			{
				Finder.Settings.SightSettings_FriendliesAndRaiders.buckets = 4;
			}
			Finder.Settings.SightSettings_Wildlife.interval = 2;
			if (Current.ProgramState != ProgramState.Playing)
			{
				Finder.Settings.SightSettings_Wildlife.buckets = 5;
			}
			Finder.Settings.SightSettings_MechsAndInsects.interval = 2;
			if (Current.ProgramState != ProgramState.Playing)
			{
				Finder.Settings.SightSettings_MechsAndInsects.buckets = 5;
			}
			break;
		case Difficulty.DeathWish:
			sappingTech = 0.7f;
			Finder.Settings.Pathfinding_DestWeight = 0.45f;
			Finder.Settings.Caster_Enabled = true;
			Finder.Settings.Targeter_Enabled = true;
			foreach (ThingDef def in DefDatabase<ThingDef>.AllDefs.Where((ThingDef d) => d.race != null))
			{
				Settings.DefKindAISettings settings = Finder.Settings.GetDefKindSettings(def, null);
				settings.Temperature_Enabled = true;
				settings.Pather_Enabled = true;
				settings.Pather_KillboxKiller = true;
				settings.React_Enabled = true;
				settings.Retreat_Enabled = true;
				foreach (PawnKindDef kind in DefDatabase<PawnKindDef>.AllDefs.Where((PawnKindDef d) => d.race == def))
				{
					settings = Finder.Settings.GetDefKindSettings(def, kind);
					settings.Temperature_Enabled = true;
					settings.Pather_Enabled = true;
					settings.Pather_KillboxKiller = true;
					settings.React_Enabled = true;
					settings.Retreat_Enabled = true;
				}
			}
			Finder.Settings.Flank_Enabled = true;
			Finder.Settings.LateralSpread_Enabled = true;
			Finder.Settings.PerformanceOpt_Enabled = false;
			Finder.Settings.Enable_Sprinting = true;
			Finder.Settings.Enable_Groups = true;
			Finder.Settings.Pathfinding_SappingMul = 0.8f;
			Finder.Settings.Pathfinding_SquadPathWidth = 6;
			Finder.Settings.SightSettings_FriendliesAndRaiders.interval = 1;
			if (Current.ProgramState != ProgramState.Playing)
			{
				Finder.Settings.SightSettings_FriendliesAndRaiders.buckets = 4;
			}
			Finder.Settings.SightSettings_Wildlife.interval = 2;
			if (Current.ProgramState != ProgramState.Playing)
			{
				Finder.Settings.SightSettings_Wildlife.buckets = 5;
			}
			Finder.Settings.SightSettings_MechsAndInsects.interval = 2;
			if (Current.ProgramState != ProgramState.Playing)
			{
				Finder.Settings.SightSettings_MechsAndInsects.buckets = 5;
			}
			break;
		}
		foreach (TechLevel tech in Enum.GetValues(typeof(TechLevel)))
		{
			Finder.Settings.GetTechSettings(tech).sapping *= sappingTech;
		}
	}
}
