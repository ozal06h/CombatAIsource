using System;
using System.Collections.Generic;
using CombatAI.R;
using RimWorld;
using UnityEngine;
using Verse;

namespace CombatAI.Gui;

public class Window_QuickSetup : Window
{
	private readonly Listing_Collapsible collapsible;

	private readonly Listing_Collapsible collapsible_fogOfWar;

	private Difficulty difficulty;

	private bool presetSelected;

	public override Vector2 InitialSize => new Vector2
	{
		x = Mathf.RoundToInt(Maths.Max((float)UI.screenWidth * 0.35f, 450f)),
		y = Mathf.RoundToInt(Maths.Max((float)UI.screenHeight * 0.45f, 400f))
	};

	public Window_QuickSetup()
	{
		drawShadow = true;
		forcePause = true;
		layer = WindowLayer.Super;
		draggable = false;
		collapsible = new Listing_Collapsible();
		collapsible_fogOfWar = new Listing_Collapsible();
	}

	public override void DoWindowContents(Rect inRect)
	{
		Rect titleRect = inRect.TopPartPixels(60f);
		Rect optionsRect = inRect.BottomPartPixels(inRect.height - 60f);
		optionsRect.height -= 60f;
		inRect = inRect.BottomPartPixels(60f);
		GUIUtility.ExecuteSafeGUIAction(delegate
		{
			GUIFont.Anchor = TextAnchor.MiddleCenter;
			GUIFont.Font = GUIFontSize.Medium;
			Widgets.Label(titleRect.TopHalf(), Keyed.CombatAI_Quick_Welcome);
			GUIFont.Font = GUIFontSize.Small;
			GUIFont.Anchor = TextAnchor.MiddleLeft;
			Widgets.Label(titleRect.BottomHalf(), Keyed.CombatAI_Quick_Welcome_Description);
		});
		collapsible.Expanded = true;
		collapsible.Begin(optionsRect, Keyed.CombatAI_Quick_QuickSetup, drawInfo: true, drawIcon: false);
		collapsible.Label(Keyed.CombatAI_Quick_Difficulty);
		collapsible.Lambda(25f, delegate(Rect rect)
		{
			DoDifficultySettings(rect);
		});
		collapsible.Line(1f);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_PerformanceOpt, ref Finder.Settings.PerformanceOpt_Enabled);
		collapsible.Line(1f);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_RandomizedPersonality, ref Finder.Settings.Personalities_Enabled);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_Sprinting, ref Finder.Settings.Enable_Sprinting, Keyed.CombatAI_Settings_Basic_Sprinting_Description);
		collapsible.End(ref optionsRect);
		optionsRect.yMin += 5f;
		collapsible_fogOfWar.Expanded = true;
		collapsible_fogOfWar.Begin(optionsRect, Keyed.CombatAI_Settings_Basic_FogOfWar, drawInfo: true, drawIcon: false);
		FillCollapsible_FogOfWar(collapsible_fogOfWar);
		collapsible_fogOfWar.End(ref optionsRect);
		GUIUtility.ExecuteSafeGUIAction(delegate
		{
			if (presetSelected)
			{
				DoSelected(inRect.TopHalf());
			}
			Text.Font = GameFont.Small;
			GUI.color = (presetSelected ? Color.green : Color.red);
			if (Widgets.ButtonText(inRect.BottomHalf(), Keyed.CombatAI_Apply))
			{
				if (!presetSelected)
				{
					Messages.Message(Keyed.CombatAI_Quick_Difficulty, MessageTypeDefOf.RejectInput);
				}
				else
				{
					Finder.Settings.ResetAdvancedAndDebugOptionsToDefaults();
					Finder.Settings.FinishedQuickSetup = true;
					Finder.Settings.QuickSetupRevisionCompleted = 1;
					Finder.Settings.Write();
					Close();
				}
			}
		});
	}

	private void DoSelected(Rect rect)
	{
		GUIUtility.ExecuteSafeGUIAction(delegate
		{
			rect.yMin += 2f;
			rect.yMax -= 2f;
			Widgets.DrawBox(rect.ContractedBy(1f));
			rect.xMin += 10f;
			GUIFont.Anchor = TextAnchor.MiddleLeft;
			GUIFont.Font = GUIFontSize.Small;
			Widgets.Label(rect, (difficulty < Difficulty.DeathWish) ? Keyed.CombatAI_Quick_Difficulty_Selected.Formatted(difficulty.ToString()) : Keyed.CombatAI_Quick_Difficulty_Selected_Warning.Formatted(difficulty.ToString()));
		});
	}

	private void DoDifficultySettings(Rect inRect)
	{
		inRect.xMin += 20f;
		GUIFont.Font = GUIFontSize.Small;
		GUIUtility.Row(inRect, new List<Action<Rect>>
		{
			delegate(Rect rect)
			{
				GUI.color = Color.green;
				if (Widgets.ButtonText(rect, Keyed.CombatAI_Settings_Basic_Presets_Easy))
				{
					presetSelected = true;
					DifficultyUtility.SetDifficulty(difficulty = Difficulty.Easy);
					Messages.Message(Keyed.CombatAI_Settings_Basic_Presets_Applied + " " + Keyed.CombatAI_Settings_Basic_Presets_Easy, MessageTypeDefOf.TaskCompletion);
				}
			},
			delegate(Rect rect)
			{
				if (Widgets.ButtonText(rect, Keyed.CombatAI_Settings_Basic_Presets_Normal))
				{
					presetSelected = true;
					DifficultyUtility.SetDifficulty(difficulty = Difficulty.Normal);
					Messages.Message(Keyed.CombatAI_Settings_Basic_Presets_Applied + " " + Keyed.CombatAI_Settings_Basic_Presets_Normal, MessageTypeDefOf.TaskCompletion);
				}
			},
			delegate(Rect rect)
			{
				if (Widgets.ButtonText(rect, Keyed.CombatAI_Settings_Basic_Presets_Hard))
				{
					presetSelected = true;
					DifficultyUtility.SetDifficulty(difficulty = Difficulty.Hard);
					Messages.Message(Keyed.CombatAI_Settings_Basic_Presets_Applied + " " + Keyed.CombatAI_Settings_Basic_Presets_Hard, MessageTypeDefOf.TaskCompletion);
				}
			},
			delegate(Rect rect)
			{
				GUI.color = Color.red;
				if (Widgets.ButtonText(rect, Keyed.CombatAI_Settings_Basic_Presets_Deathwish))
				{
					presetSelected = true;
					DifficultyUtility.SetDifficulty(difficulty = Difficulty.DeathWish);
					Messages.Message(Keyed.CombatAI_Settings_Basic_PerformanceOpt_Warning, MessageTypeDefOf.CautionInput);
					Messages.Message(Keyed.CombatAI_Settings_Basic_Presets_Applied + " " + Keyed.CombatAI_Settings_Basic_Presets_Deathwish, MessageTypeDefOf.TaskCompletion);
				}
			}
		}, drawDivider: false);
	}

	private void FillCollapsible_FogOfWar(Listing_Collapsible collapsible)
	{
		bool fogWasEnabled = Finder.Settings.FogOfWar_Enabled;
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_Enable, ref Finder.Settings.FogOfWar_Enabled);
		if (!fogWasEnabled && Finder.Settings.FogOfWar_Enabled)
		{
			Finder.Settings.NewSightSystem_Enabled = true;
		}
		bool canUseNewSightSystem = Finder.Settings.FogOfWar_Enabled;
		if (!canUseNewSightSystem && Finder.Settings.NewSightSystem_Enabled)
		{
			Finder.Settings.NewSightSystem_Enabled = false;
		}
		if (Finder.Settings.FogOfWar_Enabled)
		{
			collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_CloseInColony, ref Finder.Settings.FogOfWar_DisableOnPlayerMap, Keyed.CombatAI_Settings_Basic_FogOfWar_CloseInColony_Description);
			collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_UseVanillaUnexplored, ref Finder.Settings.FogOfWar_UseVanillaUnexplored, Keyed.CombatAI_Settings_Basic_FogOfWar_UseVanillaUnexplored_Description);
			collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_IndoorVisible, ref Finder.Settings.FogOfWar_IndoorVisible, Keyed.CombatAI_Settings_Basic_FogOfWar_IndoorVisible_Description);
			collapsible.Line(1f);
			collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_Animals, ref Finder.Settings.FogOfWar_Animals);
			collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_Animals_SmartOnly, ref Finder.Settings.FogOfWar_AnimalsSmartOnly, null, invert: false, !Finder.Settings.FogOfWar_Animals);
			collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_Allies, ref Finder.Settings.FogOfWar_Allies);
			collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_Turrets, ref Finder.Settings.FogOfWar_Turrets);
		}
		collapsible.Line(1f);
		collapsible.Label(Keyed.CombatAI_Quick_NewSight_Title);
		collapsible.Label($"<color=#aaaaaa>{Keyed.CombatAI_Quick_NewSight_Description}</color>");
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_NewSight_Enable, ref Finder.Settings.NewSightSystem_Enabled, Keyed.CombatAI_Settings_Basic_FogOfWar_NewSight_Enable_Description, invert: false, !canUseNewSightSystem);
		if (!canUseNewSightSystem)
		{
			collapsible.Label($"<color=#aaaaaa>{Keyed.CombatAI_Settings_Basic_FogOfWar_NewSight_RequireFog}</color>");
		}
		collapsible.Label(Keyed.CombatAI_Settings_Basic_FogOfWar_NewSight_BaseRadius);
		if (canUseNewSightSystem && Finder.Settings.NewSightSystem_Enabled)
		{
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Finder.Settings.NewSightSystem_BaseRadius = HorizontalSlider_NewTemp(rect, Finder.Settings.NewSightSystem_BaseRadius, 10f, 60f, middleAlinment: false, Keyed.CombatAI_Settings_Basic_FogOfWar_NewSight_BaseRadius_Readout.Formatted(Mathf.RoundToInt(Finder.Settings.NewSightSystem_BaseRadius)), 0.05f);
			});
		}
		else
		{
			collapsible.Label($"<color=#aaaaaa>{Keyed.CombatAI_Settings_Basic_FogOfWar_NewSight_BaseRadius_Readout.Formatted(Mathf.RoundToInt(Finder.Settings.NewSightSystem_BaseRadius))}</color>");
		}
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_NewSight_ShowRing, ref Finder.Settings.NewSightSystem_ShowSightRing, Keyed.CombatAI_Settings_Basic_FogOfWar_NewSight_ShowRing_Description, invert: false, !canUseNewSightSystem);
	}

	private float HorizontalSlider_NewTemp(Rect rect, float val, float min, float max, bool middleAlinment, string label, float roundTo = -1f)
	{
		Widgets.HorizontalSlider(rect, ref val, new FloatRange(min, max), label, roundTo);
		return val;
	}
}
