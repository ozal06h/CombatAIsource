using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RimWorld;
using Verse;

namespace CombatAI;

public class Settings : ModSettings
{
	public class DefKindAISettings : IExposable
	{
		public bool Pather_Enabled = true;

		public bool Pather_KillboxKiller = true;

		public bool Temperature_Enabled = true;

		public bool React_Enabled = true;

		public bool Retreat_Enabled = true;

		public void ExposeData()
		{
			Scribe_Values.Look(ref Pather_Enabled, "Pather_Enabled", defaultValue: true);
			Scribe_Values.Look(ref Pather_KillboxKiller, "Pather_KillboxKiller", defaultValue: true);
			Scribe_Values.Look(ref Temperature_Enabled, "Temperature_Enabled", defaultValue: true);
			Scribe_Values.Look(ref React_Enabled, "React_Enabled", defaultValue: true);
			Scribe_Values.Look(ref Retreat_Enabled, "Retreat_Enabled", defaultValue: true);
		}
	}

	public class SightPerformanceSettings : IExposable
	{
		public int buckets;

		public int carryLimit;

		public int interval;

		public SightPerformanceSettings()
		{
		}

		public SightPerformanceSettings(int interval, int buckets, int carryLimit)
		{
			this.interval = interval;
			this.buckets = buckets;
			this.carryLimit = carryLimit;
		}

		public void ExposeData()
		{
			Scribe_Values.Look(ref interval, $"frequency.{15}", 0);
			Scribe_Values.Look(ref buckets, $"buckets.{15}", 0);
			Scribe_Values.Look(ref carryLimit, $"carryLimit.{15}", 0);
		}
	}

	public class FactionTechSettings : IExposable
	{
		public float retreat;

		public float duck;

		public float cover;

		public float sapping;

		public float pathing;

		public float group;

		public TechLevel tech;

		public FactionTechSettings()
		{
		}

		public FactionTechSettings(TechLevel tech, float retreat, float duck, float cover, float sapping, float pathing, float group)
		{
			this.tech = tech;
			this.retreat = retreat;
			this.duck = duck;
			this.cover = cover;
			this.sapping = sapping;
			this.pathing = pathing;
			this.group = group;
		}

		public void ExposeData()
		{
			Scribe_Values.Look(ref tech, $"tech.{15}", TechLevel.Undefined);
			Scribe_Values.Look(ref retreat, $"retreat.{15}", 0f);
			Scribe_Values.Look(ref duck, $"duck.{15}", 0f);
			Scribe_Values.Look(ref cover, $"cover.{15}", 0f);
			Scribe_Values.Look(ref sapping, $"sapping.{15}", 0f);
			Scribe_Values.Look(ref pathing, $"pathing.{15}", 0f);
			Scribe_Values.Look(ref group, $"group.{15}", 0f);
		}
	}

	private const int version = 15;

	private const int QUICK_SETUP_REQUIRED_REVISION = 1;

	public int Advanced_SightThreadIdleSleepTimeMS = 1;

	public bool AdvancedUser;

	public bool Caster_Enabled = true;

	public bool Personalities_Enabled = true;

	public bool Debug = true;

	public bool Debug_LogJobs = true;

	public bool Debug_DebugDumpData;

	public bool Debug_DebugThingsTracker;

	public bool Debug_DrawAvoidanceGrid_Danger;

	public bool Debug_DrawAvoidanceGrid_Proximity;

	public bool Debug_DrawShadowCasts;

	public bool Debug_DrawShadowCastsVectors;

	public bool Debug_DrawThreatCasts;

	public bool Debug_DisablePawnGuiOverlay;

	public bool Debug_DebugPathfinding;

	public bool Debug_DebugAvailability;

	public bool Debug_ValidateSight;

	public bool Enable_Groups = true;

	public bool Enable_Sprinting = true;

	public bool Flank_Enabled = true;

	public bool LateralSpread_Enabled = true;

	public bool FogOfWar_Allies = true;

	public bool FogOfWar_Animals = true;

	public bool FogOfWar_AnimalsSmartOnly = true;

	public bool FogOfWar_Enabled;

	public bool FogOfWar_DisableOnPlayerMap;

	public bool FogOfWar_UseVanillaUnexplored = true;

	public bool FogOfWar_IndoorVisible = true;

	public float FogOfWar_FogColor = 0.5f;

	public float FogOfWar_RangeFadeMultiplier = 0.5f;

	public float FogOfWar_RangeMultiplier = 1.8f;

	public bool FogOfWar_Turrets = true;

	public bool NewSightSystem_Enabled;

	public float NewSightSystem_BaseRadius = 30f;

	public float NewSightSystem_TurretFactor = 0.5f;

	public bool NewSightSystem_ShowSightRing = true;

	public bool LeanCE_Enabled;

	public bool Pather_DisableL1L2;

	public float Pathfinding_DestWeight = 0.85f;

	public float Pathfinding_SappingMul = 1f;

	public int Pathfinding_SquadPathWidth = 4;

	public bool PerformanceOpt_Enabled = true;

	public bool FinishedQuickSetup;

	public int QuickSetupRevisionCompleted;

	private Dictionary<string, DefKindAISettings> _raceSettings = new Dictionary<string, DefKindAISettings>();

	private Dictionary<(ThingDef, PawnKindDef), DefKindAISettings> _raceSettingsTemp = new Dictionary<(ThingDef, PawnKindDef), DefKindAISettings>();

	private FactionTechSettings FactionSettings_Undefined = new FactionTechSettings(TechLevel.Undefined, 1f, 1f, 1f, 1f, 1f, 1f);

	private List<FactionTechSettings> FactionSettings = new List<FactionTechSettings>();

	public SightPerformanceSettings SightSettings_FriendliesAndRaiders = new SightPerformanceSettings(1, 3, 16);

	public SightPerformanceSettings SightSettings_MechsAndInsects = new SightPerformanceSettings(3, 10, 6);

	public SightPerformanceSettings SightSettings_Wildlife = new SightPerformanceSettings(3, 10, 4);

	public SightPerformanceSettings SightSettings_SettlementTurrets = new SightPerformanceSettings(3, 15, 12);

	public bool Targeter_Enabled = true;

	public void ResetAdvancedAndDebugOptionsToDefaults()
	{
		AdvancedUser = false;
		Debug = false;
		Debug_LogJobs = false;
		Debug_DebugDumpData = false;
		Debug_DebugThingsTracker = false;
		Debug_DrawAvoidanceGrid_Danger = false;
		Debug_DrawAvoidanceGrid_Proximity = false;
		Debug_DrawShadowCasts = false;
		Debug_DrawShadowCastsVectors = false;
		Debug_DrawThreatCasts = false;
		Debug_DisablePawnGuiOverlay = false;
		Debug_DebugPathfinding = false;
		Debug_DebugAvailability = false;
		Debug_ValidateSight = false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public DefKindAISettings GetDefKindSettings(Pawn pawn)
	{
		if (pawn == null)
		{
			return null;
		}
		return GetDefKindSettings(pawn.def, pawn.kindDef);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public DefKindAISettings GetDefKindSettings(ThingDef def, PawnKindDef kind)
	{
		if (def == null)
		{
			return null;
		}
		if (_raceSettingsTemp.TryGetValue((def, kind), out var settings))
		{
			return settings;
		}
		string key = def.defName + "_" + kind?.defName;
		if (_raceSettings.TryGetValue(key, out settings))
		{
			_raceSettingsTemp[(def, kind)] = settings;
			return settings;
		}
		Dictionary<string, DefKindAISettings> raceSettings = _raceSettings;
		DefKindAISettings defKindAISettings = (_raceSettingsTemp[(def, kind)] = new DefKindAISettings());
		return raceSettings[key] = defKindAISettings;
	}

	public FactionTechSettings GetTechSettings(TechLevel level)
	{
		for (int i = 0; i < FactionSettings.Count; i++)
		{
			FactionTechSettings settings = FactionSettings[i];
			if (settings.tech == level)
			{
				return settings;
			}
		}
		Log.Warning($"ISMA: Tech settings for {level} not found. returning default value.");
		return FactionSettings_Undefined;
	}

	public override void ExposeData()
	{
		base.ExposeData();
		Scribe_Deep.Look(ref SightSettings_FriendliesAndRaiders, $"CombatAI.SightSettings_FriendliesAndRaiders2.{15}");
		if (SightSettings_FriendliesAndRaiders == null)
		{
			SightSettings_FriendliesAndRaiders = new SightPerformanceSettings(1, 3, 16);
		}
		Scribe_Deep.Look(ref SightSettings_MechsAndInsects, $"CombatAI.SightSettings_MechsAndInsects2.{15}");
		if (SightSettings_MechsAndInsects == null)
		{
			SightSettings_MechsAndInsects = new SightPerformanceSettings(3, 10, 6);
		}
		Scribe_Deep.Look(ref SightSettings_Wildlife, $"CombatAI.SightSettings_Wildlife2.{15}");
		if (SightSettings_Wildlife == null)
		{
			SightSettings_Wildlife = new SightPerformanceSettings(3, 10, 4);
		}
		Scribe_Deep.Look(ref SightSettings_SettlementTurrets, $"CombatAI.SightSettings_SettlementTurrets2.{15}");
		if (SightSettings_SettlementTurrets == null)
		{
			SightSettings_SettlementTurrets = new SightPerformanceSettings(3, 15, 12);
		}
		Scribe_Values.Look(ref LeanCE_Enabled, $"LeanCE_Enabled.{15}", defaultValue: false);
		Scribe_Values.Look(ref Debug, $"Debug.Debug.{15}", defaultValue: true);
		Scribe_Values.Look(ref Debug_LogJobs, $"Debug.Debug_LogJobs.1.{15}", defaultValue: true);
		if (Scribe.mode == LoadSaveMode.Saving)
		{
			foreach (KeyValuePair<(ThingDef, PawnKindDef), DefKindAISettings> pair in _raceSettingsTemp)
			{
				string k = pair.Key.Item1.defName + "_" + (pair.Key.Item2?.defName ?? string.Empty);
				if (!_raceSettings.ContainsKey(k))
				{
					_raceSettings[k] = pair.Value;
				}
			}
		}
		Scribe_Collections.Look(ref _raceSettings, "raceSettings2");
		if (_raceSettings == null)
		{
			_raceSettings = new Dictionary<string, DefKindAISettings>();
		}
		Scribe_Values.Look(ref FinishedQuickSetup, $"FinishedQuickSetup2.{15}", defaultValue: false);
		Scribe_Values.Look(ref QuickSetupRevisionCompleted, "QuickSetupRevisionCompleted", 0);
		Scribe_Values.Look(ref Personalities_Enabled, $"Personalities_Enabled.{15}", defaultValue: true);
		Scribe_Values.Look(ref Caster_Enabled, $"Caster_Enabled.{15}", defaultValue: true);
		Scribe_Values.Look(ref Targeter_Enabled, $"Targeter_Enabled.{15}", defaultValue: true);
		Scribe_Values.Look(ref Flank_Enabled, $"Flank_Enabled.{15}", defaultValue: true);
		Scribe_Values.Look(ref LateralSpread_Enabled, $"LateralSpread_Enabled.{15}", defaultValue: true);
		Scribe_Values.Look(ref Pathfinding_DestWeight, $"Pathfinding_DestWeight.{15}", 0.85f);
		Scribe_Values.Look(ref Pathfinding_SquadPathWidth, $"Pathfinding_SquadPathWidth.{15}", 4);
		Scribe_Values.Look(ref AdvancedUser, $"AdvancedUser.{15}", defaultValue: false);
		Scribe_Values.Look(ref FogOfWar_FogColor, $"FogOfWar_FogColor.{15}", 0.65f);
		Scribe_Values.Look(ref FogOfWar_RangeFadeMultiplier, $"FogOfWar_RangeFadeMultiplier.{15}", 0.5f);
		Scribe_Values.Look(ref FogOfWar_RangeMultiplier, $"FogOfWar_RangeMultiplier.{15}", 1.8f);
		Scribe_Values.Look(ref PerformanceOpt_Enabled, $"PerformanceOpt_Enabled.{15}", defaultValue: true);
		Scribe_Values.Look(ref FogOfWar_Enabled, $"FogOfWar_Enabled.{15}", defaultValue: false);
		Scribe_Values.Look(ref FogOfWar_DisableOnPlayerMap, $"FogOfWar_DisableOnPlayerMap.{15}", defaultValue: false);
		Scribe_Values.Look(ref FogOfWar_UseVanillaUnexplored, $"FogOfWar_UseVanillaUnexplored.{15}", defaultValue: true);
		Scribe_Values.Look(ref FogOfWar_IndoorVisible, $"FogOfWar_IndoorVisible.{15}", defaultValue: true);
		Scribe_Values.Look(ref Debug_ValidateSight, $"Debug_ValidateSight.{15}", defaultValue: false);
		Scribe_Values.Look(ref Debug_DrawShadowCasts, $"Debug_DrawShadowCasts.{15}", defaultValue: false);
		Scribe_Values.Look(ref Enable_Sprinting, $"Enable_Sprinting.{15}", defaultValue: true);
		Scribe_Values.Look(ref Enable_Groups, $"Enable_Groups.{15}", defaultValue: true);
		Scribe_Values.Look(ref FogOfWar_Turrets, $"FogOfWar_Turrets.{15}", defaultValue: true);
		Scribe_Values.Look(ref FogOfWar_Animals, $"FogOfWar_Animals.{15}", defaultValue: true);
		Scribe_Values.Look(ref FogOfWar_AnimalsSmartOnly, $"FogOfWar_AnimalsSmartOnly.{15}", defaultValue: true);
		Scribe_Values.Look(ref FogOfWar_Allies, $"FogOfWar_Allies.{15}", defaultValue: true);
		Scribe_Values.Look(ref Pathfinding_SappingMul, $"Pathfinding_SappingMul2.{15}", 1f);
		Scribe_Values.Look(ref NewSightSystem_Enabled, $"NewSightSystem_Enabled.{15}", defaultValue: false);
		Scribe_Values.Look(ref NewSightSystem_BaseRadius, $"NewSightSystem_BaseRadius.{15}", 30f);
		Scribe_Values.Look(ref NewSightSystem_TurretFactor, $"NewSightSystem_TurretFactor.{15}", 0.5f);
		Scribe_Values.Look(ref NewSightSystem_ShowSightRing, $"NewSightSystem_ShowSightRing.{15}", defaultValue: true);
		NewSightSystem_BaseRadius = Math.Max(10f, Math.Min(60f, NewSightSystem_BaseRadius));
		NewSightSystem_TurretFactor = Math.Max(0.1f, Math.Min(1f, NewSightSystem_TurretFactor));
		if (!FogOfWar_Enabled)
		{
			NewSightSystem_Enabled = false;
		}
		if (QuickSetupRevisionCompleted < 1)
		{
			FinishedQuickSetup = false;
			QuickSetupRevisionCompleted = 1;
			ResetAdvancedAndDebugOptionsToDefaults();
		}
		Scribe_Collections.Look(ref FactionSettings, $"FactionSettings.{15}", LookMode.Deep);
		if (FactionSettings.NullOrEmpty())
		{
			FactionSettings = new List<FactionTechSettings>();
		}
		foreach (TechLevel tech in Enum.GetValues(typeof(TechLevel)))
		{
			if (!FactionSettings.Any((FactionTechSettings t) => t.tech == tech))
			{
				Log.Error($"Tech level {tech} doesn't have tech settings. Resetting tech settings");
				FactionSettings.Clear();
				break;
			}
		}
		if (FactionSettings.NullOrEmpty())
		{
			ResetTechSettings();
		}
	}

	public void ResetTechSettings()
	{
		FactionSettings.Clear();
		FactionSettings.Add(new FactionTechSettings(TechLevel.Undefined, 1f, 1f, 1f, 1f, 1f, 1f));
		FactionSettings.Add(new FactionTechSettings(TechLevel.Animal, 0f, 0f, 0.25f, 2f, 1.15f, 2f));
		FactionSettings.Add(new FactionTechSettings(TechLevel.Neolithic, 0f, 0f, 0.25f, 0.75f, 1.1f, 2f));
		FactionSettings.Add(new FactionTechSettings(TechLevel.Medieval, 0.25f, 0.25f, 0.5f, 0.5f, 1f, 2f));
		FactionSettings.Add(new FactionTechSettings(TechLevel.Industrial, 0.75f, 0.75f, 1f, 1f, 1f, 1.25f));
		FactionSettings.Add(new FactionTechSettings(TechLevel.Spacer, 0.95f, 0.95f, 1f, 1f, 1f, 1f));
		FactionSettings.Add(new FactionTechSettings(TechLevel.Archotech, 1f, 1f, 1f, 1f, 0.9f, 1f));
		FactionSettings.Add(new FactionTechSettings(TechLevel.Ultra, 1f, 1f, 1f, 0.9f, 1f, 1f));
	}
}
