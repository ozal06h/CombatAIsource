using Verse;

namespace CombatAI.R;

public static class Keyed
{
	private static TaggedString _CombatAI = null;

	private static TaggedString _CombatAI_Sym_Empty = null;

	private static TaggedString _CombatAI_Close = null;

	private static TaggedString _CombatAI_Apply = null;

	private static TaggedString _CombatAI_Open = null;

	private static TaggedString _CombatAI_Hide = null;

	private static TaggedString _CombatAI_Expand = null;

	private static TaggedString _CombatAI_Quick_Welcome = null;

	private static TaggedString _CombatAI_DefKindSettings_Title = null;

	private static TaggedString _CombatAI_DefKindSettings_Description = null;

	private static TaggedString _CombatAI_DefKindSettings_Selected = null;

	private static TaggedString _CombatAI_Gizmos_AttackMove = null;

	private static TaggedString _CombatAI_Gizmos_AttackMove_Warning = null;

	private static TaggedString _CombatAI_Gizmos_AttackMove_Cancel = null;

	private static TaggedString _CombatAI_Quick_Welcome_Description = null;

	private static TaggedString _CombatAI_Quick_QuickSetup = null;

	private static TaggedString _CombatAI_Quick_Difficulty = null;

	private static TaggedString _CombatAI_Quick_Difficulty_Selected = null;

	private static TaggedString _CombatAI_Quick_Difficulty_Selected_Warning = null;

	private static TaggedString _CombatAI_Quick_NewSight_Title = null;

	private static TaggedString _CombatAI_Quick_NewSight_Description = null;

	private static TaggedString _CombatAI_PlaceWorker_WallMounted = null;

	private static TaggedString _CombatAI_Preparing = null;

	private static TaggedString _CombatAI_Animator_Controller = null;

	private static TaggedString _CombatAI_Animator_Controller_Description = null;

	private static TaggedString _CombatAI_Settings_Basic = null;

	private static TaggedString _CombatAI_Settings_Basic_RandomizedPersonality = null;

	private static TaggedString _CombatAI_Settings_Basic_Presets = null;

	private static TaggedString _CombatAI_Settings_Basic_Presets_Easy = null;

	private static TaggedString _CombatAI_Settings_Basic_Presets_Normal = null;

	private static TaggedString _CombatAI_Settings_Basic_Presets_Hard = null;

	private static TaggedString _CombatAI_Settings_Basic_Temperature = null;

	private static TaggedString _CombatAI_Settings_Basic_Presets_Deathwish = null;

	private static TaggedString _CombatAI_Settings_Basic_Presets_Applied = null;

	private static TaggedString _CombatAI_Settings_Basic_Presets_Description = null;

	private static TaggedString _CombatAI_Settings_Basic_Sprinting = null;

	private static TaggedString _CombatAI_Settings_Basic_Sprinting_Description = null;

	private static TaggedString _CombatAI_Settings_Basic_Groups = null;

	private static TaggedString _CombatAI_Settings_Basic_Groups_Description = null;

	private static TaggedString _CombatAI_Settings_Basic_SappingMul = null;

	private static TaggedString _CombatAI_Settings_Basic_SappingMul_Description = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_Enable = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_NewSight_Enable = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_NewSight_Enable_Description = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_NewSight_RequireFog = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_NewSight_BaseRadius = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_NewSight_BaseRadius_Readout = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_NewSight_ShowRing = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_NewSight_ShowRing_Description = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_OldShader = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_OldShader_Restart = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_Allies = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_Animals = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_Animals_SmartOnly = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_Turrets = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_CloseInColony = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_CloseInColony_Description = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_UseVanillaUnexplored = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_UseVanillaUnexplored_Description = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_IndoorVisible = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_IndoorVisible_Description = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_Density = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_Density_Readouts = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_RangeMul = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_RangeMul_Readouts = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_FadeMul = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_FadeMul_Readouts = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_Reinit_Button = null;

	private static TaggedString _CombatAI_Settings_Basic_FogOfWar_Reinit_Description = null;

	private static TaggedString _CombatAI_Settings_Basic_KillBoxKiller = null;

	private static TaggedString _CombatAI_Settings_Basic_CELean = null;

	private static TaggedString _CombatAI_Settings_Basic_PerformanceOpt = null;

	private static TaggedString _CombatAI_Settings_Basic_PerformanceOpt_Warning = null;

	private static TaggedString _CombatAI_Settings_Basic_PerformanceOpt_Description = null;

	private static TaggedString _CombatAI_Settings_Basic_Caster = null;

	private static TaggedString _CombatAI_Settings_Basic_Targeter = null;

	private static TaggedString _CombatAI_Settings_Basic_Flanking = null;

	private static TaggedString _CombatAI_Settings_Basic_LateralSpread = null;

	private static TaggedString _CombatAI_Settings_Basic_Reaction = null;

	private static TaggedString _CombatAI_Settings_Basic_Retreat = null;

	private static TaggedString _CombatAI_Settings_Basic_Pather = null;

	private static TaggedString _CombatAI_Settings_Basic_DestWeight = null;

	private static TaggedString _CombatAI_Settings_Basic_DestWeight_Description = null;

	private static TaggedString _CombatAI_Settings_Basic_DestWeight_Warning = null;

	private static TaggedString _CombatAI_Settings_Debugging = null;

	private static TaggedString _CombatAI_Settings_Debugging_Enable = null;

	private static TaggedString _CombatAI_Settings_Advance = null;

	private static TaggedString _CombatAI_Settings_Advance_SquadPathWidth = null;

	private static TaggedString _CombatAI_Settings_Advance_SquadPathWidth_Description = null;

	private static TaggedString _CombatAI_Settings_Advance_Warning = null;

	private static TaggedString _CombatAI_Settings_Advance_Enable = null;

	private static TaggedString _CombatAI_Settings_Advance_Sight_Performance = null;

	private static TaggedString _CombatAI_Settings_Advance_Sight_Performance_Description = null;

	private static TaggedString _CombatAI_Settings_Advance_Sight_Performance_FrienldiesAndEnemies = null;

	private static TaggedString _CombatAI_Settings_Advance_Sight_Performance_MechsAndInsect = null;

	private static TaggedString _CombatAI_Settings_Advance_Sight_Performance_WildLife = null;

	private static TaggedString _CombatAI_Settings_Advance_Sight_Performance_Turrets = null;

	private static TaggedString _CombatAI_Settings_Advance_Sight_Performance_Readouts_Frequency = null;

	private static TaggedString _CombatAI_Settings_Advance_Sight_Performance_Readouts_Buckets = null;

	private static TaggedString _CombatAI_Settings_Advance_Sight_Performance_Readouts_Interval = null;

	private static TaggedString _CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit = null;

	private static TaggedString _CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit_Description = null;

	private static TaggedString _CombatAI_Settings_FactionTech = null;

	private static TaggedString _CombatAI_Settings_FactionTech_Desciption = null;

	private static TaggedString _CombatAI_Settings_FactionTech_Tech = null;

	private static TaggedString _CombatAI_Settings_FactionTech_Duck = null;

	private static TaggedString _CombatAI_Settings_FactionTech_Retreat = null;

	private static TaggedString _CombatAI_Settings_FactionTech_Cover = null;

	private static TaggedString _CombatAI_Settings_FactionTech_Pathing = null;

	private static TaggedString _CombatAI_Settings_FactionTech_Sapping = null;

	private static TaggedString _CombatAI_Settings_FactionTech_Group = null;

	public static TaggedString CombatAI
	{
		get
		{
			if ((string)_CombatAI == null)
			{
				return _CombatAI = "CombatAI".Translate();
			}
			return _CombatAI;
		}
	}

	public static TaggedString CombatAI_Sym_Empty
	{
		get
		{
			if ((string)_CombatAI_Sym_Empty == null)
			{
				return _CombatAI_Sym_Empty = "CombatAI.Sym.Empty".Translate();
			}
			return _CombatAI_Sym_Empty;
		}
	}

	public static TaggedString CombatAI_Close
	{
		get
		{
			if ((string)_CombatAI_Close == null)
			{
				return _CombatAI_Close = "CombatAI.Close".Translate();
			}
			return _CombatAI_Close;
		}
	}

	public static TaggedString CombatAI_Apply
	{
		get
		{
			if ((string)_CombatAI_Apply == null)
			{
				return _CombatAI_Apply = "CombatAI.Apply".Translate();
			}
			return _CombatAI_Apply;
		}
	}

	public static TaggedString CombatAI_Open
	{
		get
		{
			if ((string)_CombatAI_Open == null)
			{
				return _CombatAI_Open = "CombatAI.Open".Translate();
			}
			return _CombatAI_Open;
		}
	}

	public static TaggedString CombatAI_Hide
	{
		get
		{
			if ((string)_CombatAI_Hide == null)
			{
				return _CombatAI_Hide = "CombatAI.Hide".Translate();
			}
			return _CombatAI_Hide;
		}
	}

	public static TaggedString CombatAI_Expand
	{
		get
		{
			if ((string)_CombatAI_Expand == null)
			{
				return _CombatAI_Expand = "CombatAI.Expand".Translate();
			}
			return _CombatAI_Expand;
		}
	}

	public static TaggedString CombatAI_Quick_Welcome
	{
		get
		{
			if ((string)_CombatAI_Quick_Welcome == null)
			{
				return _CombatAI_Quick_Welcome = "CombatAI.Quick.Welcome".Translate();
			}
			return _CombatAI_Quick_Welcome;
		}
	}

	public static TaggedString CombatAI_DefKindSettings_Title
	{
		get
		{
			if ((string)_CombatAI_DefKindSettings_Title == null)
			{
				return _CombatAI_DefKindSettings_Title = "CombatAI.DefKindSettings.Title".Translate();
			}
			return _CombatAI_DefKindSettings_Title;
		}
	}

	public static TaggedString CombatAI_DefKindSettings_Description
	{
		get
		{
			if ((string)_CombatAI_DefKindSettings_Description == null)
			{
				return _CombatAI_DefKindSettings_Description = "CombatAI.DefKindSettings.Description".Translate();
			}
			return _CombatAI_DefKindSettings_Description;
		}
	}

	public static TaggedString CombatAI_DefKindSettings_Selected
	{
		get
		{
			if ((string)_CombatAI_DefKindSettings_Selected == null)
			{
				return _CombatAI_DefKindSettings_Selected = "CombatAI.DefKindSettings.Selected".Translate();
			}
			return _CombatAI_DefKindSettings_Selected;
		}
	}

	public static TaggedString CombatAI_Gizmos_AttackMove
	{
		get
		{
			if ((string)_CombatAI_Gizmos_AttackMove == null)
			{
				return _CombatAI_Gizmos_AttackMove = "CombatAI.Gizmos.AttackMove".Translate();
			}
			return _CombatAI_Gizmos_AttackMove;
		}
	}

	public static TaggedString CombatAI_Gizmos_AttackMove_Warning
	{
		get
		{
			if ((string)_CombatAI_Gizmos_AttackMove_Warning == null)
			{
				return _CombatAI_Gizmos_AttackMove_Warning = "CombatAI.Gizmos.AttackMove.Warning".Translate();
			}
			return _CombatAI_Gizmos_AttackMove_Warning;
		}
	}

	public static TaggedString CombatAI_Gizmos_AttackMove_Cancel
	{
		get
		{
			if ((string)_CombatAI_Gizmos_AttackMove_Cancel == null)
			{
				return _CombatAI_Gizmos_AttackMove_Cancel = "CombatAI.Gizmos.AttackMove.Cancel".Translate();
			}
			return _CombatAI_Gizmos_AttackMove_Cancel;
		}
	}

	public static TaggedString CombatAI_Quick_Welcome_Description
	{
		get
		{
			if ((string)_CombatAI_Quick_Welcome_Description == null)
			{
				return _CombatAI_Quick_Welcome_Description = "CombatAI.Quick.Welcome.Description".Translate();
			}
			return _CombatAI_Quick_Welcome_Description;
		}
	}

	public static TaggedString CombatAI_Quick_QuickSetup
	{
		get
		{
			if ((string)_CombatAI_Quick_QuickSetup == null)
			{
				return _CombatAI_Quick_QuickSetup = "CombatAI.Quick.QuickSetup".Translate();
			}
			return _CombatAI_Quick_QuickSetup;
		}
	}

	public static TaggedString CombatAI_Quick_Difficulty
	{
		get
		{
			if ((string)_CombatAI_Quick_Difficulty == null)
			{
				return _CombatAI_Quick_Difficulty = "CombatAI.Quick.Difficulty".Translate();
			}
			return _CombatAI_Quick_Difficulty;
		}
	}

	public static TaggedString CombatAI_Quick_Difficulty_Selected
	{
		get
		{
			if ((string)_CombatAI_Quick_Difficulty_Selected == null)
			{
				return _CombatAI_Quick_Difficulty_Selected = "CombatAI.Quick.Difficulty.Selected".Translate();
			}
			return _CombatAI_Quick_Difficulty_Selected;
		}
	}

	public static TaggedString CombatAI_Quick_Difficulty_Selected_Warning
	{
		get
		{
			if ((string)_CombatAI_Quick_Difficulty_Selected_Warning == null)
			{
				return _CombatAI_Quick_Difficulty_Selected_Warning = "CombatAI.Quick.Difficulty.Selected.Warning".Translate();
			}
			return _CombatAI_Quick_Difficulty_Selected_Warning;
		}
	}

	public static TaggedString CombatAI_Quick_NewSight_Title
	{
		get
		{
			if ((string)_CombatAI_Quick_NewSight_Title == null)
			{
				return _CombatAI_Quick_NewSight_Title = "CombatAI.Quick.NewSight.Title".Translate();
			}
			return _CombatAI_Quick_NewSight_Title;
		}
	}

	public static TaggedString CombatAI_Quick_NewSight_Description
	{
		get
		{
			if ((string)_CombatAI_Quick_NewSight_Description == null)
			{
				return _CombatAI_Quick_NewSight_Description = "CombatAI.Quick.NewSight.Description".Translate();
			}
			return _CombatAI_Quick_NewSight_Description;
		}
	}

	public static TaggedString CombatAI_PlaceWorker_WallMounted
	{
		get
		{
			if ((string)_CombatAI_PlaceWorker_WallMounted == null)
			{
				return _CombatAI_PlaceWorker_WallMounted = "CombatAI.PlaceWorker.WallMounted".Translate();
			}
			return _CombatAI_PlaceWorker_WallMounted;
		}
	}

	public static TaggedString CombatAI_Preparing
	{
		get
		{
			if ((string)_CombatAI_Preparing == null)
			{
				return _CombatAI_Preparing = "CombatAI.Preparing".Translate();
			}
			return _CombatAI_Preparing;
		}
	}

	public static TaggedString CombatAI_Animator_Controller
	{
		get
		{
			if ((string)_CombatAI_Animator_Controller == null)
			{
				return _CombatAI_Animator_Controller = "CombatAI.Animator.Controller".Translate();
			}
			return _CombatAI_Animator_Controller;
		}
	}

	public static TaggedString CombatAI_Animator_Controller_Description
	{
		get
		{
			if ((string)_CombatAI_Animator_Controller_Description == null)
			{
				return _CombatAI_Animator_Controller_Description = "CombatAI.Animator.Controller.Description".Translate();
			}
			return _CombatAI_Animator_Controller_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Basic
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic == null)
			{
				return _CombatAI_Settings_Basic = "CombatAI.Settings.Basic".Translate();
			}
			return _CombatAI_Settings_Basic;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_RandomizedPersonality
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_RandomizedPersonality == null)
			{
				return _CombatAI_Settings_Basic_RandomizedPersonality = "CombatAI.Settings.Basic.RandomizedPersonality".Translate();
			}
			return _CombatAI_Settings_Basic_RandomizedPersonality;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Presets
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Presets == null)
			{
				return _CombatAI_Settings_Basic_Presets = "CombatAI.Settings.Basic.Presets".Translate();
			}
			return _CombatAI_Settings_Basic_Presets;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Presets_Easy
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Presets_Easy == null)
			{
				return _CombatAI_Settings_Basic_Presets_Easy = "CombatAI.Settings.Basic.Presets.Easy".Translate();
			}
			return _CombatAI_Settings_Basic_Presets_Easy;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Presets_Normal
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Presets_Normal == null)
			{
				return _CombatAI_Settings_Basic_Presets_Normal = "CombatAI.Settings.Basic.Presets.Normal".Translate();
			}
			return _CombatAI_Settings_Basic_Presets_Normal;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Presets_Hard
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Presets_Hard == null)
			{
				return _CombatAI_Settings_Basic_Presets_Hard = "CombatAI.Settings.Basic.Presets.Hard".Translate();
			}
			return _CombatAI_Settings_Basic_Presets_Hard;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Temperature
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Temperature == null)
			{
				return _CombatAI_Settings_Basic_Temperature = "CombatAI.Settings.Basic.Temperature".Translate();
			}
			return _CombatAI_Settings_Basic_Temperature;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Presets_Deathwish
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Presets_Deathwish == null)
			{
				return _CombatAI_Settings_Basic_Presets_Deathwish = "CombatAI.Settings.Basic.Presets.Deathwish".Translate();
			}
			return _CombatAI_Settings_Basic_Presets_Deathwish;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Presets_Applied
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Presets_Applied == null)
			{
				return _CombatAI_Settings_Basic_Presets_Applied = "CombatAI.Settings.Basic.Presets.Applied".Translate();
			}
			return _CombatAI_Settings_Basic_Presets_Applied;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Presets_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Presets_Description == null)
			{
				return _CombatAI_Settings_Basic_Presets_Description = "CombatAI.Settings.Basic.Presets.Description".Translate();
			}
			return _CombatAI_Settings_Basic_Presets_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Sprinting
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Sprinting == null)
			{
				return _CombatAI_Settings_Basic_Sprinting = "CombatAI.Settings.Basic.Sprinting".Translate();
			}
			return _CombatAI_Settings_Basic_Sprinting;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Sprinting_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Sprinting_Description == null)
			{
				return _CombatAI_Settings_Basic_Sprinting_Description = "CombatAI.Settings.Basic.Sprinting.Description".Translate();
			}
			return _CombatAI_Settings_Basic_Sprinting_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Groups
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Groups == null)
			{
				return _CombatAI_Settings_Basic_Groups = "CombatAI.Settings.Basic.Groups".Translate();
			}
			return _CombatAI_Settings_Basic_Groups;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Groups_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Groups_Description == null)
			{
				return _CombatAI_Settings_Basic_Groups_Description = "CombatAI.Settings.Basic.Groups.Description".Translate();
			}
			return _CombatAI_Settings_Basic_Groups_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_SappingMul
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_SappingMul == null)
			{
				return _CombatAI_Settings_Basic_SappingMul = "CombatAI.Settings.Basic.SappingMul".Translate();
			}
			return _CombatAI_Settings_Basic_SappingMul;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_SappingMul_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_SappingMul_Description == null)
			{
				return _CombatAI_Settings_Basic_SappingMul_Description = "CombatAI.Settings.Basic.SappingMul.Description".Translate();
			}
			return _CombatAI_Settings_Basic_SappingMul_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar = "CombatAI.Settings.Basic.FogOfWar".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_Enable
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_Enable == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_Enable = "CombatAI.Settings.Basic.FogOfWar.Enable".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_Enable;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_NewSight_Enable
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_NewSight_Enable == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_NewSight_Enable = "CombatAI.Settings.Basic.FogOfWar.NewSight.Enable".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_NewSight_Enable;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_NewSight_Enable_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_NewSight_Enable_Description == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_NewSight_Enable_Description = "CombatAI.Settings.Basic.FogOfWar.NewSight.Enable.Description".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_NewSight_Enable_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_NewSight_RequireFog
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_NewSight_RequireFog == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_NewSight_RequireFog = "CombatAI.Settings.Basic.FogOfWar.NewSight.RequireFog".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_NewSight_RequireFog;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_NewSight_BaseRadius
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_NewSight_BaseRadius == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_NewSight_BaseRadius = "CombatAI.Settings.Basic.FogOfWar.NewSight.BaseRadius".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_NewSight_BaseRadius;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_NewSight_BaseRadius_Readout
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_NewSight_BaseRadius_Readout == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_NewSight_BaseRadius_Readout = "CombatAI.Settings.Basic.FogOfWar.NewSight.BaseRadius.Readout".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_NewSight_BaseRadius_Readout;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_NewSight_ShowRing
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_NewSight_ShowRing == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_NewSight_ShowRing = "CombatAI.Settings.Basic.FogOfWar.NewSight.ShowRing".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_NewSight_ShowRing;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_NewSight_ShowRing_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_NewSight_ShowRing_Description == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_NewSight_ShowRing_Description = "CombatAI.Settings.Basic.FogOfWar.NewSight.ShowRing.Description".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_NewSight_ShowRing_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_OldShader
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_OldShader == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_OldShader = "CombatAI.Settings.Basic.FogOfWar.OldShader".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_OldShader;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_OldShader_Restart
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_OldShader_Restart == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_OldShader_Restart = "CombatAI.Settings.Basic.FogOfWar.OldShader.Restart".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_OldShader_Restart;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_Allies
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_Allies == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_Allies = "CombatAI.Settings.Basic.FogOfWar.Allies".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_Allies;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_Animals
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_Animals == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_Animals = "CombatAI.Settings.Basic.FogOfWar.Animals".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_Animals;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_Animals_SmartOnly
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_Animals_SmartOnly == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_Animals_SmartOnly = "CombatAI.Settings.Basic.FogOfWar.Animals.SmartOnly".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_Animals_SmartOnly;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_Turrets
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_Turrets == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_Turrets = "CombatAI.Settings.Basic.FogOfWar.Turrets".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_Turrets;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_CloseInColony
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_CloseInColony == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_CloseInColony = "CombatAI.Settings.Basic.FogOfWar.CloseInColony".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_CloseInColony;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_CloseInColony_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_CloseInColony_Description == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_CloseInColony_Description = "CombatAI.Settings.Basic.FogOfWar.CloseInColony.Description".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_CloseInColony_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_UseVanillaUnexplored
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_UseVanillaUnexplored == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_UseVanillaUnexplored = "CombatAI.Settings.Basic.FogOfWar.UseVanillaUnexplored".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_UseVanillaUnexplored;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_UseVanillaUnexplored_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_UseVanillaUnexplored_Description == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_UseVanillaUnexplored_Description = "CombatAI.Settings.Basic.FogOfWar.UseVanillaUnexplored.Description".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_UseVanillaUnexplored_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_IndoorVisible
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_IndoorVisible == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_IndoorVisible = "CombatAI.Settings.Basic.FogOfWar.IndoorVisible".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_IndoorVisible;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_IndoorVisible_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_IndoorVisible_Description == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_IndoorVisible_Description = "CombatAI.Settings.Basic.FogOfWar.IndoorVisible.Description".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_IndoorVisible_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_Density
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_Density == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_Density = "CombatAI.Settings.Basic.FogOfWar.Density".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_Density;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_Density_Readouts
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_Density_Readouts == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_Density_Readouts = "CombatAI.Settings.Basic.FogOfWar.Density.Readouts".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_Density_Readouts;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_RangeMul
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_RangeMul == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_RangeMul = "CombatAI.Settings.Basic.FogOfWar.RangeMul".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_RangeMul;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_RangeMul_Readouts
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_RangeMul_Readouts == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_RangeMul_Readouts = "CombatAI.Settings.Basic.FogOfWar.RangeMul.Readouts".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_RangeMul_Readouts;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_FadeMul
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_FadeMul == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_FadeMul = "CombatAI.Settings.Basic.FogOfWar.FadeMul".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_FadeMul;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_FadeMul_Readouts
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_FadeMul_Readouts == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_FadeMul_Readouts = "CombatAI.Settings.Basic.FogOfWar.FadeMul.Readouts".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_FadeMul_Readouts;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_Reinit_Button
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_Reinit_Button == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_Reinit_Button = "CombatAI.Settings.Basic.FogOfWar.Reinit.Button".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_Reinit_Button;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_FogOfWar_Reinit_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_FogOfWar_Reinit_Description == null)
			{
				return _CombatAI_Settings_Basic_FogOfWar_Reinit_Description = "CombatAI.Settings.Basic.FogOfWar.Reinit.Description".Translate();
			}
			return _CombatAI_Settings_Basic_FogOfWar_Reinit_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_KillBoxKiller
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_KillBoxKiller == null)
			{
				return _CombatAI_Settings_Basic_KillBoxKiller = "CombatAI.Settings.Basic.KillBoxKiller".Translate();
			}
			return _CombatAI_Settings_Basic_KillBoxKiller;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_CELean
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_CELean == null)
			{
				return _CombatAI_Settings_Basic_CELean = "CombatAI.Settings.Basic.CELean".Translate();
			}
			return _CombatAI_Settings_Basic_CELean;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_PerformanceOpt
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_PerformanceOpt == null)
			{
				return _CombatAI_Settings_Basic_PerformanceOpt = "CombatAI.Settings.Basic.PerformanceOpt".Translate();
			}
			return _CombatAI_Settings_Basic_PerformanceOpt;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_PerformanceOpt_Warning
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_PerformanceOpt_Warning == null)
			{
				return _CombatAI_Settings_Basic_PerformanceOpt_Warning = "CombatAI.Settings.Basic.PerformanceOpt.Warning".Translate();
			}
			return _CombatAI_Settings_Basic_PerformanceOpt_Warning;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_PerformanceOpt_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_PerformanceOpt_Description == null)
			{
				return _CombatAI_Settings_Basic_PerformanceOpt_Description = "CombatAI.Settings.Basic.PerformanceOpt.Description".Translate();
			}
			return _CombatAI_Settings_Basic_PerformanceOpt_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Caster
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Caster == null)
			{
				return _CombatAI_Settings_Basic_Caster = "CombatAI.Settings.Basic.Caster".Translate();
			}
			return _CombatAI_Settings_Basic_Caster;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Targeter
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Targeter == null)
			{
				return _CombatAI_Settings_Basic_Targeter = "CombatAI.Settings.Basic.Targeter".Translate();
			}
			return _CombatAI_Settings_Basic_Targeter;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Flanking
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Flanking == null)
			{
				return _CombatAI_Settings_Basic_Flanking = "CombatAI.Settings.Basic.Flanking".Translate();
			}
			return _CombatAI_Settings_Basic_Flanking;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_LateralSpread
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_LateralSpread == null)
			{
				return _CombatAI_Settings_Basic_LateralSpread = "CombatAI.Settings.Basic.LateralSpread".Translate();
			}
			return _CombatAI_Settings_Basic_LateralSpread;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Reaction
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Reaction == null)
			{
				return _CombatAI_Settings_Basic_Reaction = "CombatAI.Settings.Basic.Reaction".Translate();
			}
			return _CombatAI_Settings_Basic_Reaction;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Retreat
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Retreat == null)
			{
				return _CombatAI_Settings_Basic_Retreat = "CombatAI.Settings.Basic.Retreat".Translate();
			}
			return _CombatAI_Settings_Basic_Retreat;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_Pather
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_Pather == null)
			{
				return _CombatAI_Settings_Basic_Pather = "CombatAI.Settings.Basic.Pather".Translate();
			}
			return _CombatAI_Settings_Basic_Pather;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_DestWeight
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_DestWeight == null)
			{
				return _CombatAI_Settings_Basic_DestWeight = "CombatAI.Settings.Basic.DestWeight".Translate();
			}
			return _CombatAI_Settings_Basic_DestWeight;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_DestWeight_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_DestWeight_Description == null)
			{
				return _CombatAI_Settings_Basic_DestWeight_Description = "CombatAI.Settings.Basic.DestWeight.Description".Translate();
			}
			return _CombatAI_Settings_Basic_DestWeight_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Basic_DestWeight_Warning
	{
		get
		{
			if ((string)_CombatAI_Settings_Basic_DestWeight_Warning == null)
			{
				return _CombatAI_Settings_Basic_DestWeight_Warning = "CombatAI.Settings.Basic.DestWeight.Warning".Translate();
			}
			return _CombatAI_Settings_Basic_DestWeight_Warning;
		}
	}

	public static TaggedString CombatAI_Settings_Debugging
	{
		get
		{
			if ((string)_CombatAI_Settings_Debugging == null)
			{
				return _CombatAI_Settings_Debugging = "CombatAI.Settings.Debugging".Translate();
			}
			return _CombatAI_Settings_Debugging;
		}
	}

	public static TaggedString CombatAI_Settings_Debugging_Enable
	{
		get
		{
			if ((string)_CombatAI_Settings_Debugging_Enable == null)
			{
				return _CombatAI_Settings_Debugging_Enable = "CombatAI.Settings.Debugging.Enable".Translate();
			}
			return _CombatAI_Settings_Debugging_Enable;
		}
	}

	public static TaggedString CombatAI_Settings_Advance
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance == null)
			{
				return _CombatAI_Settings_Advance = "CombatAI.Settings.Advance".Translate();
			}
			return _CombatAI_Settings_Advance;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_SquadPathWidth
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_SquadPathWidth == null)
			{
				return _CombatAI_Settings_Advance_SquadPathWidth = "CombatAI.Settings.Advance.SquadPathWidth".Translate();
			}
			return _CombatAI_Settings_Advance_SquadPathWidth;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_SquadPathWidth_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_SquadPathWidth_Description == null)
			{
				return _CombatAI_Settings_Advance_SquadPathWidth_Description = "CombatAI.Settings.Advance.SquadPathWidth.Description".Translate();
			}
			return _CombatAI_Settings_Advance_SquadPathWidth_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_Warning
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_Warning == null)
			{
				return _CombatAI_Settings_Advance_Warning = "CombatAI.Settings.Advance.Warning".Translate();
			}
			return _CombatAI_Settings_Advance_Warning;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_Enable
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_Enable == null)
			{
				return _CombatAI_Settings_Advance_Enable = "CombatAI.Settings.Advance.Enable".Translate();
			}
			return _CombatAI_Settings_Advance_Enable;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_Sight_Performance
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_Sight_Performance == null)
			{
				return _CombatAI_Settings_Advance_Sight_Performance = "CombatAI.Settings.Advance.Sight.Performance".Translate();
			}
			return _CombatAI_Settings_Advance_Sight_Performance;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_Sight_Performance_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_Sight_Performance_Description == null)
			{
				return _CombatAI_Settings_Advance_Sight_Performance_Description = "CombatAI.Settings.Advance.Sight.Performance.Description".Translate();
			}
			return _CombatAI_Settings_Advance_Sight_Performance_Description;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_Sight_Performance_FrienldiesAndEnemies
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_Sight_Performance_FrienldiesAndEnemies == null)
			{
				return _CombatAI_Settings_Advance_Sight_Performance_FrienldiesAndEnemies = "CombatAI.Settings.Advance.Sight.Performance.FrienldiesAndEnemies".Translate();
			}
			return _CombatAI_Settings_Advance_Sight_Performance_FrienldiesAndEnemies;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_Sight_Performance_MechsAndInsect
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_Sight_Performance_MechsAndInsect == null)
			{
				return _CombatAI_Settings_Advance_Sight_Performance_MechsAndInsect = "CombatAI.Settings.Advance.Sight.Performance.MechsAndInsect".Translate();
			}
			return _CombatAI_Settings_Advance_Sight_Performance_MechsAndInsect;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_Sight_Performance_WildLife
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_Sight_Performance_WildLife == null)
			{
				return _CombatAI_Settings_Advance_Sight_Performance_WildLife = "CombatAI.Settings.Advance.Sight.Performance.WildLife".Translate();
			}
			return _CombatAI_Settings_Advance_Sight_Performance_WildLife;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_Sight_Performance_Turrets
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_Sight_Performance_Turrets == null)
			{
				return _CombatAI_Settings_Advance_Sight_Performance_Turrets = "CombatAI.Settings.Advance.Sight.Performance.Turrets".Translate();
			}
			return _CombatAI_Settings_Advance_Sight_Performance_Turrets;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_Sight_Performance_Readouts_Frequency
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_Sight_Performance_Readouts_Frequency == null)
			{
				return _CombatAI_Settings_Advance_Sight_Performance_Readouts_Frequency = "CombatAI.Settings.Advance.Sight.Performance.Readouts.Frequency".Translate();
			}
			return _CombatAI_Settings_Advance_Sight_Performance_Readouts_Frequency;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_Sight_Performance_Readouts_Buckets
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_Sight_Performance_Readouts_Buckets == null)
			{
				return _CombatAI_Settings_Advance_Sight_Performance_Readouts_Buckets = "CombatAI.Settings.Advance.Sight.Performance.Readouts.Buckets".Translate();
			}
			return _CombatAI_Settings_Advance_Sight_Performance_Readouts_Buckets;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_Sight_Performance_Readouts_Interval
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_Sight_Performance_Readouts_Interval == null)
			{
				return _CombatAI_Settings_Advance_Sight_Performance_Readouts_Interval = "CombatAI.Settings.Advance.Sight.Performance.Readouts.Interval".Translate();
			}
			return _CombatAI_Settings_Advance_Sight_Performance_Readouts_Interval;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit == null)
			{
				return _CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit = "CombatAI.Settings.Advance.Sight.Performance.Readouts.CarryLimit".Translate();
			}
			return _CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit;
		}
	}

	public static TaggedString CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit_Description
	{
		get
		{
			if ((string)_CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit_Description == null)
			{
				return _CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit_Description = "CombatAI.Settings.Advance.Sight.Performance.Readouts.CarryLimit.Description".Translate();
			}
			return _CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit_Description;
		}
	}

	public static TaggedString CombatAI_Settings_FactionTech
	{
		get
		{
			if ((string)_CombatAI_Settings_FactionTech == null)
			{
				return _CombatAI_Settings_FactionTech = "CombatAI.Settings.FactionTech".Translate();
			}
			return _CombatAI_Settings_FactionTech;
		}
	}

	public static TaggedString CombatAI_Settings_FactionTech_Desciption
	{
		get
		{
			if ((string)_CombatAI_Settings_FactionTech_Desciption == null)
			{
				return _CombatAI_Settings_FactionTech_Desciption = "CombatAI.Settings.FactionTech.Desciption".Translate();
			}
			return _CombatAI_Settings_FactionTech_Desciption;
		}
	}

	public static TaggedString CombatAI_Settings_FactionTech_Tech
	{
		get
		{
			if ((string)_CombatAI_Settings_FactionTech_Tech == null)
			{
				return _CombatAI_Settings_FactionTech_Tech = "CombatAI.Settings.FactionTech.Tech".Translate();
			}
			return _CombatAI_Settings_FactionTech_Tech;
		}
	}

	public static TaggedString CombatAI_Settings_FactionTech_Duck
	{
		get
		{
			if ((string)_CombatAI_Settings_FactionTech_Duck == null)
			{
				return _CombatAI_Settings_FactionTech_Duck = "CombatAI.Settings.FactionTech.Duck".Translate();
			}
			return _CombatAI_Settings_FactionTech_Duck;
		}
	}

	public static TaggedString CombatAI_Settings_FactionTech_Retreat
	{
		get
		{
			if ((string)_CombatAI_Settings_FactionTech_Retreat == null)
			{
				return _CombatAI_Settings_FactionTech_Retreat = "CombatAI.Settings.FactionTech.Retreat".Translate();
			}
			return _CombatAI_Settings_FactionTech_Retreat;
		}
	}

	public static TaggedString CombatAI_Settings_FactionTech_Cover
	{
		get
		{
			if ((string)_CombatAI_Settings_FactionTech_Cover == null)
			{
				return _CombatAI_Settings_FactionTech_Cover = "CombatAI.Settings.FactionTech.Cover".Translate();
			}
			return _CombatAI_Settings_FactionTech_Cover;
		}
	}

	public static TaggedString CombatAI_Settings_FactionTech_Pathing
	{
		get
		{
			if ((string)_CombatAI_Settings_FactionTech_Pathing == null)
			{
				return _CombatAI_Settings_FactionTech_Pathing = "CombatAI.Settings.FactionTech.Pathing".Translate();
			}
			return _CombatAI_Settings_FactionTech_Pathing;
		}
	}

	public static TaggedString CombatAI_Settings_FactionTech_Sapping
	{
		get
		{
			if ((string)_CombatAI_Settings_FactionTech_Sapping == null)
			{
				return _CombatAI_Settings_FactionTech_Sapping = "CombatAI.Settings.FactionTech.Sapping".Translate();
			}
			return _CombatAI_Settings_FactionTech_Sapping;
		}
	}

	public static TaggedString CombatAI_Settings_FactionTech_Group
	{
		get
		{
			if ((string)_CombatAI_Settings_FactionTech_Group == null)
			{
				return _CombatAI_Settings_FactionTech_Group = "CombatAI.Settings.FactionTech.Group".Translate();
			}
			return _CombatAI_Settings_FactionTech_Group;
		}
	}
}
