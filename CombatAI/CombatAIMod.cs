using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using CombatAI.Compatibility;
using CombatAI.Gui;
using CombatAI.Patches;
using CombatAI.R;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace CombatAI;

public class CombatAIMod : Mod
{
	private bool prevFogEnabled;

	private bool prevFogDisableOnPlayerMap;

	private bool prevFogUseVanillaUnexplored;

	private static readonly object _settingsFileLock = new object();

	private readonly Listing_Collapsible collapsible_advance = new Listing_Collapsible(expanded: true);

	private readonly Listing_Collapsible collapsible_basic = new Listing_Collapsible(expanded: true);

	private readonly Listing_Collapsible collapsible_debug = new Listing_Collapsible(expanded: true);

	private readonly Listing_Collapsible collapsible_fog = new Listing_Collapsible();

	private readonly Listing_Collapsible collapsible_tech = new Listing_Collapsible();

	private readonly Listing_Collapsible.Group_Collapsible collapsible_groupLeft = new Listing_Collapsible.Group_Collapsible();

	private readonly Listing_Collapsible.Group_Collapsible collapsible_groupRight = new Listing_Collapsible.Group_Collapsible();

	private readonly Listing_Collapsible collapsible_performance = new Listing_Collapsible(expanded: true);

	private bool collapsibleGroupInited;

	public CombatAIMod(ModContentPack contentPack)
		: base(contentPack)
	{
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Expected O, but got Unknown
		Finder.Mod = this;
		Finder.Settings = GetSettings<Settings>();
		Finder.Harmony = new Harmony("Krkr.Rule56");
		HarmonyPatches.Initialize();
		if (Finder.Settings == null)
		{
			Finder.Settings = new Settings();
		}
		prevFogEnabled = Finder.Settings.FogOfWar_Enabled;
		prevFogDisableOnPlayerMap = Finder.Settings.FogOfWar_DisableOnPlayerMap;
		prevFogUseVanillaUnexplored = Finder.Settings.FogOfWar_UseVanillaUnexplored;
		LongEventHandler.QueueLongEvent(ArmorUtility.Initialize, "CombatAI.Preparing", doAsynchronously: false, null);
		LongEventHandler.QueueLongEvent(CompatibilityManager.Initialize, "CombatAI.Preparing", doAsynchronously: false, null);
		LongEventHandler.QueueLongEvent(ThinkNodeDatabase.Initialize, "CombatAI.Preparing", doAsynchronously: false, null);
		LongEventHandler.QueueLongEvent(RaidTargetDatabase.Initialize, "CombatAI.Preparing", doAsynchronously: false, null);
	}

	public override string SettingsCategory()
	{
		return Keyed.CombatAI;
	}

	public override void WriteSettings()
	{
		if (!Finder.Settings.FogOfWar_Enabled)
		{
			Finder.Settings.NewSightSystem_Enabled = false;
		}
		lock (_settingsFileLock)
		{
			int attempts = 0;
			while (true)
			{
				try
				{
					base.WriteSettings();
					Finder.Settings.Write();
				}
				catch (IOException arg)
				{
					attempts++;
					if (attempts >= 4)
					{
						Log.Error($"CombatAIMod: failed to write settings after {attempts} attempts: {arg}");
						break;
					}
					Thread.Sleep(100);
					continue;
				}
				break;
			}
		}
		bool useVanillaNow = Finder.Settings.FogOfWar_UseVanillaUnexplored;
		try
		{
			bool fogNow = Finder.Settings.FogOfWar_Enabled;
			bool disableNow = Finder.Settings.FogOfWar_DisableOnPlayerMap;
			if (fogNow != prevFogEnabled || disableNow != prevFogDisableOnPlayerMap)
			{
				foreach (Map map in Find.Maps)
				{
					try
					{
						MapComponent_FogGrid comp = map.GetComp_Fast<MapComponent_FogGrid>();
						if (comp == null)
						{
							continue;
						}
						if (fogNow)
						{
							if (disableNow && map.IsPlayerHome)
							{
								comp.RestoreAllAppliedWarFog();
							}
							else
							{
								comp.RecomputeOnceMainThread();
							}
						}
						else
						{
							comp.RestoreAllAppliedWarFog();
						}
					}
					catch (Exception arg2)
					{
						Log.Error($"CombatAIMod: error while recomputing fog for map {map}: {arg2}");
					}
				}
			}
			prevFogEnabled = fogNow;
			prevFogDisableOnPlayerMap = disableNow;
			if (useVanillaNow != prevFogUseVanillaUnexplored)
			{
				foreach (Map map2 in Find.Maps)
				{
					try
					{
						MapComponent_FogGrid comp2 = map2.GetComp_Fast<MapComponent_FogGrid>();
						if (comp2 != null)
						{
							if (useVanillaNow)
							{
								comp2.RecomputeOnceMainThread();
								comp2.ApplyVanillaUnexploredOverlay();
							}
							else
							{
								comp2.RestoreAllAppliedWarFog();
							}
						}
					}
					catch (Exception arg3)
					{
						Log.Error($"CombatAIMod: error while applying FogOfWar_UseVanillaUnexplored for map {map2}: {arg3}");
					}
				}
			}
			prevFogUseVanillaUnexplored = useVanillaNow;
		}
		catch (Exception arg4)
		{
			Log.Error($"CombatAIMod: error after WriteSettings: {arg4}");
		}
		try
		{
			if (Finder.Settings.FogOfWar_DisableOnPlayerMap && Find.CurrentMap != null && Find.CurrentMap.IsPlayerHome)
			{
				MapComponent_FogGrid curComp = Find.CurrentMap.GetComp_Fast<MapComponent_FogGrid>();
				if (curComp != null)
				{
					curComp.RestoreAllAppliedWarFog();
					foreach (IntVec3 cell in Find.CurrentMap.AllCells)
					{
						Find.CurrentMap.mapDrawer.MapMeshDirty(cell, (ulong)MapMeshFlagDefOf.FogOfWar | (ulong)MapMeshFlagDefOf.Things);
					}
				}
			}
			try
			{
				if (useVanillaNow == prevFogUseVanillaUnexplored || Find.CurrentMap == null || !Find.CurrentMap.IsPlayerHome)
				{
					return;
				}
				MapComponent_FogGrid curComp2 = Find.CurrentMap.GetComp_Fast<MapComponent_FogGrid>();
				if (curComp2 == null)
				{
					return;
				}
				if (useVanillaNow)
				{
					curComp2.RecomputeOnceMainThread();
					curComp2.ApplyVanillaUnexploredOverlay();
				}
				else
				{
					curComp2.RestoreAllAppliedWarFog();
				}
				foreach (IntVec3 cell2 in Find.CurrentMap.AllCells)
				{
					Find.CurrentMap.mapDrawer.MapMeshDirty(cell2, (ulong)MapMeshFlagDefOf.FogOfWar | (ulong)MapMeshFlagDefOf.Things);
				}
			}
			catch (Exception arg5)
			{
				Log.Error($"CombatAIMod: error while applying UseVanillaUnexplored to current map: {arg5}");
			}
		}
		catch (Exception arg6)
		{
			Log.Error($"CombatAIMod: error while applying Close fow in colony map to current map: {arg6}");
		}
	}

	private void FillCollapsible_Basic(Listing_Collapsible collapsible)
	{
		if (Mod_CE.active)
		{
			collapsible.Lambda(20f, delegate(Rect rect)
			{
				Widgets.DrawBoxSolid(rect, Color.white);
				rect = rect.ContractedBy(1f);
				Widgets.DrawBoxSolid(rect, (!Finder.Settings.LeanCE_Enabled) ? Color.yellow : Color.green);
				rect.xMin += 5f;
				GUI.color = Color.black;
				Text.CurFontStyle.fontStyle = FontStyle.Bold;
				Widgets.Label(rect, (!Finder.Settings.LeanCE_Enabled) ? "Combat Extended Detected! PLEASE ENABLE CE PROFILE!" : "Combat Extended Detected!");
			});
			collapsible.Line(1f);
		}
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_CELean, ref Finder.Settings.LeanCE_Enabled);
		collapsible.Line(1f);
		collapsible.Label(Keyed.CombatAI_Settings_Basic_Presets);
		collapsible.Gap(1f);
		collapsible.Lambda(22f, delegate(Rect rect)
		{
			if (Widgets.ButtonText(rect, Keyed.CombatAI_DefKindSettings_Title) && !WindowStackCompat.Windows(Find.WindowStack).Any((Window w) => w is Window_DefKindSettings))
			{
				Find.WindowStack.Add(new Window_DefKindSettings());
			}
		});
		collapsible.Label(Keyed.CombatAI_Settings_Basic_Presets_Description);
		collapsible.Lambda(25f, delegate(Rect inRect)
		{
			CombatAI.Gui.GUIUtility.Row(inRect, new List<Action<Rect>>
			{
				delegate(Rect rect)
				{
					GUI.color = Color.green;
					if (Widgets.ButtonText(rect, Keyed.CombatAI_Settings_Basic_Presets_Easy))
					{
						DifficultyUtility.SetDifficulty(Difficulty.Easy);
						Messages.Message(Keyed.CombatAI_Settings_Basic_Presets_Applied + " " + Keyed.CombatAI_Settings_Basic_Presets_Easy, MessageTypeDefOf.TaskCompletion);
					}
				},
				delegate(Rect rect)
				{
					if (Widgets.ButtonText(rect, Keyed.CombatAI_Settings_Basic_Presets_Normal))
					{
						DifficultyUtility.SetDifficulty(Difficulty.Normal);
						Messages.Message(Keyed.CombatAI_Settings_Basic_Presets_Applied + " " + Keyed.CombatAI_Settings_Basic_Presets_Normal, MessageTypeDefOf.TaskCompletion);
					}
				},
				delegate(Rect rect)
				{
					if (Widgets.ButtonText(rect, Keyed.CombatAI_Settings_Basic_Presets_Hard))
					{
						DifficultyUtility.SetDifficulty(Difficulty.Hard);
						Messages.Message(Keyed.CombatAI_Settings_Basic_Presets_Applied + " " + Keyed.CombatAI_Settings_Basic_Presets_Hard, MessageTypeDefOf.TaskCompletion);
					}
				},
				delegate(Rect rect)
				{
					GUI.color = Color.red;
					if (Widgets.ButtonText(rect, Keyed.CombatAI_Settings_Basic_Presets_Deathwish))
					{
						DifficultyUtility.SetDifficulty(Difficulty.DeathWish);
						Messages.Message(Keyed.CombatAI_Settings_Basic_PerformanceOpt_Warning, MessageTypeDefOf.CautionInput);
						Messages.Message(Keyed.CombatAI_Settings_Basic_Presets_Applied + " " + Keyed.CombatAI_Settings_Basic_Presets_Deathwish, MessageTypeDefOf.TaskCompletion);
					}
				}
			}, drawDivider: false);
		}, invert: false, useMargins: true);
		collapsible.Line(1f);
		if (collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_PerformanceOpt, ref Finder.Settings.PerformanceOpt_Enabled, Keyed.CombatAI_Settings_Basic_PerformanceOpt_Description) && !Finder.Settings.PerformanceOpt_Enabled)
		{
			Messages.Message(Keyed.CombatAI_Settings_Basic_PerformanceOpt_Warning, MessageTypeDefOf.CautionInput);
		}
		collapsible.Line(1f);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_RandomizedPersonality, ref Finder.Settings.Personalities_Enabled);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_Caster, ref Finder.Settings.Caster_Enabled);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_Targeter, ref Finder.Settings.Targeter_Enabled);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_Flanking, ref Finder.Settings.Flank_Enabled);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_LateralSpread, ref Finder.Settings.LateralSpread_Enabled);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_Groups, ref Finder.Settings.Enable_Groups, Keyed.CombatAI_Settings_Basic_Groups_Description);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_Sprinting, ref Finder.Settings.Enable_Sprinting, Keyed.CombatAI_Settings_Basic_Sprinting_Description);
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
		collapsible.Line(1f);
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
			}, invert: false, useMargins: true);
		}
		else
		{
			collapsible.Label($"<color=#aaaaaa>{Keyed.CombatAI_Settings_Basic_FogOfWar_NewSight_BaseRadius_Readout.Formatted(Mathf.RoundToInt(Finder.Settings.NewSightSystem_BaseRadius))}</color>");
		}
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_NewSight_ShowRing, ref Finder.Settings.NewSightSystem_ShowSightRing, Keyed.CombatAI_Settings_Basic_FogOfWar_NewSight_ShowRing_Description, invert: false, !canUseNewSightSystem);
		if (!Finder.Settings.FogOfWar_Enabled)
		{
			return;
		}
		collapsible.Line(1f);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_CloseInColony, ref Finder.Settings.FogOfWar_DisableOnPlayerMap, Keyed.CombatAI_Settings_Basic_FogOfWar_CloseInColony_Description);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_UseVanillaUnexplored, ref Finder.Settings.FogOfWar_UseVanillaUnexplored, Keyed.CombatAI_Settings_Basic_FogOfWar_UseVanillaUnexplored_Description);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_IndoorVisible, ref Finder.Settings.FogOfWar_IndoorVisible, Keyed.CombatAI_Settings_Basic_FogOfWar_IndoorVisible_Description);
		collapsible.Line(1f);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_Animals, ref Finder.Settings.FogOfWar_Animals);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_Animals_SmartOnly, ref Finder.Settings.FogOfWar_AnimalsSmartOnly, null, invert: false, !Finder.Settings.FogOfWar_Animals);
		collapsible.Line(1f);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_Allies, ref Finder.Settings.FogOfWar_Allies);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_FogOfWar_Turrets, ref Finder.Settings.FogOfWar_Turrets);
		if (!Finder.Settings.NewSightSystem_Enabled)
		{
			collapsible.Line(1f);
			collapsible.Label(Keyed.CombatAI_Settings_Basic_FogOfWar_Density);
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Finder.Settings.FogOfWar_FogColor = HorizontalSlider_NewTemp(rect, Finder.Settings.FogOfWar_FogColor, 0f, 1f, middleAlinment: false, Keyed.CombatAI_Settings_Basic_FogOfWar_Density_Readouts.Formatted(Finder.Settings.FogOfWar_FogColor.ToString()), 0.05f);
			}, invert: false, useMargins: true);
			collapsible.Label(Keyed.CombatAI_Settings_Basic_FogOfWar_RangeMul);
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Finder.Settings.FogOfWar_RangeMultiplier = HorizontalSlider_NewTemp(rect, Finder.Settings.FogOfWar_RangeMultiplier, 0.75f, 8f, middleAlinment: false, Keyed.CombatAI_Settings_Basic_FogOfWar_RangeMul_Readouts.Formatted(Finder.Settings.FogOfWar_RangeMultiplier.ToString()), 0.05f);
			}, invert: false, useMargins: true);
			collapsible.Label(Keyed.CombatAI_Settings_Basic_FogOfWar_FadeMul);
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Finder.Settings.FogOfWar_RangeFadeMultiplier = HorizontalSlider_NewTemp(rect, Finder.Settings.FogOfWar_RangeFadeMultiplier, 0f, 1f, middleAlinment: false, Keyed.CombatAI_Settings_Basic_FogOfWar_FadeMul_Readouts.Formatted(Finder.Settings.FogOfWar_RangeFadeMultiplier.ToString()), 0.05f);
			}, invert: false, useMargins: true);
		}
		if (Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null)
		{
			return;
		}
		collapsible.Line(1f);
		collapsible.Lambda(28f, delegate(Rect rect)
		{
			GUI.color = Color.yellow;
			if (Widgets.ButtonText(rect, Keyed.CombatAI_Settings_Basic_FogOfWar_Reinit_Button))
			{
				MapComponent_FogGrid comp_Fast = Find.CurrentMap.GetComp_Fast<MapComponent_FogGrid>();
				if (comp_Fast != null)
				{
					comp_Fast.ReinitializeFogFromScratch();
					Messages.Message("CAI: Fog reinitialized from scratch for current map.", MessageTypeDefOf.TaskCompletion);
				}
			}
			GUI.color = Color.white;
		}, invert: false, useMargins: true);
		collapsible.Label($"<color=#aaaaaa>{Keyed.CombatAI_Settings_Basic_FogOfWar_Reinit_Description}</color>");
	}

	private void FillCollapsible_Performance(Listing_Collapsible collapsible)
	{
		collapsible.Label(Keyed.CombatAI_Settings_Basic_DestWeight);
		collapsible.Gap(1f);
		collapsible.Label(Keyed.CombatAI_Settings_Basic_DestWeight_Description);
		collapsible.Label(Keyed.CombatAI_Settings_Basic_DestWeight_Warning, null, invert: false, hightlightIfMouseOver: true, GUIFontSize.Tiny, FontStyle.Bold);
		collapsible.Gap(1f);
		collapsible.Lambda(25f, delegate(Rect rect)
		{
			string arg = ((Finder.Settings.Pathfinding_DestWeight < 0.75f) ? "red" : "while");
			string arg2 = ((Finder.Settings.Pathfinding_DestWeight < 0.75f) ? " <color=yellow>WILL IMPACT PERFORMANCE</color>" : "");
			Text.CurFontStyle.fontStyle = FontStyle.Bold;
			Finder.Settings.Pathfinding_DestWeight = HorizontalSlider_NewTemp(rect, Finder.Settings.Pathfinding_DestWeight, 0.3f, 0.95f, middleAlinment: true, $"<color={arg}>{Math.Round(Finder.Settings.Pathfinding_DestWeight * 100f, 1)}%</color>{arg2}", 0.05f);
		}, invert: false, useMargins: true);
		collapsible.Line(2f);
		collapsible.Label(Keyed.CombatAI_Settings_Advance_Sight_Performance_Description);
		collapsible.Line(1f);
		collapsible.Label(Keyed.CombatAI_Settings_Advance_Sight_Performance_FrienldiesAndEnemies);
		collapsible.Gap(1f);
		collapsible.Label(Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_Frequency.Formatted(60f / (float)(Finder.Settings.SightSettings_FriendliesAndRaiders.buckets * Finder.Settings.SightSettings_FriendliesAndRaiders.interval)));
		collapsible.Lambda(25f, delegate(Rect rect)
		{
			Finder.Settings.SightSettings_FriendliesAndRaiders.interval = (int)HorizontalSlider_NewTemp(rect, Finder.Settings.SightSettings_FriendliesAndRaiders.interval, 1f, 20f, middleAlinment: false, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_Interval.Formatted(Finder.Settings.SightSettings_FriendliesAndRaiders.interval), 0.05f);
		}, invert: false, useMargins: true);
		if (Current.ProgramState != ProgramState.Playing)
		{
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Finder.Settings.SightSettings_FriendliesAndRaiders.buckets = (int)HorizontalSlider_NewTemp(rect, Finder.Settings.SightSettings_FriendliesAndRaiders.buckets, 1f, 20f, middleAlinment: false, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_Buckets.Formatted(Finder.Settings.SightSettings_FriendliesAndRaiders.buckets), 0.05f);
			}, invert: false, useMargins: true);
		}
		collapsible.Lambda(25f, delegate(Rect rect)
		{
			Finder.Settings.SightSettings_FriendliesAndRaiders.carryLimit = (int)HorizontalSlider_NewTemp(rect, Finder.Settings.SightSettings_FriendliesAndRaiders.carryLimit, 4f, 16f, middleAlinment: false, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit.Formatted(Finder.Settings.SightSettings_FriendliesAndRaiders.carryLimit), 0.05f);
			if (Mouse.IsOver(rect))
			{
				TooltipHandler.TipRegion(rect, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit_Description);
			}
		}, invert: false, useMargins: true);
		collapsible.Line(1f);
		collapsible.Label(Keyed.CombatAI_Settings_Advance_Sight_Performance_MechsAndInsect);
		collapsible.Gap(1f);
		collapsible.Label(Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_Frequency.Formatted(60f / (float)(Finder.Settings.SightSettings_MechsAndInsects.buckets * Finder.Settings.SightSettings_MechsAndInsects.interval)));
		collapsible.Lambda(25f, delegate(Rect rect)
		{
			Finder.Settings.SightSettings_MechsAndInsects.interval = (int)HorizontalSlider_NewTemp(rect, Finder.Settings.SightSettings_MechsAndInsects.interval, 1f, 20f, middleAlinment: false, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_Interval.Formatted(Finder.Settings.SightSettings_MechsAndInsects.interval), 0.05f);
		}, invert: false, useMargins: true);
		if (Current.ProgramState != ProgramState.Playing)
		{
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Finder.Settings.SightSettings_MechsAndInsects.buckets = (int)HorizontalSlider_NewTemp(rect, Finder.Settings.SightSettings_MechsAndInsects.buckets, 1f, 20f, middleAlinment: false, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_Buckets.Formatted(Finder.Settings.SightSettings_MechsAndInsects.buckets), 0.05f);
			}, invert: false, useMargins: true);
		}
		collapsible.Lambda(25f, delegate(Rect rect)
		{
			Finder.Settings.SightSettings_MechsAndInsects.carryLimit = (int)HorizontalSlider_NewTemp(rect, Finder.Settings.SightSettings_MechsAndInsects.carryLimit, 4f, 16f, middleAlinment: false, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit.Formatted(Finder.Settings.SightSettings_MechsAndInsects.carryLimit), 0.05f);
			if (Mouse.IsOver(rect))
			{
				TooltipHandler.TipRegion(rect, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit_Description);
			}
		}, invert: false, useMargins: true);
		collapsible.Line(1f);
		collapsible.Label(Keyed.CombatAI_Settings_Advance_Sight_Performance_WildLife);
		collapsible.Gap(1f);
		collapsible.Label(Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_Frequency.Formatted(60f / (float)(Finder.Settings.SightSettings_Wildlife.buckets * Finder.Settings.SightSettings_Wildlife.interval)));
		collapsible.Lambda(25f, delegate(Rect rect)
		{
			Finder.Settings.SightSettings_Wildlife.interval = (int)HorizontalSlider_NewTemp(rect, Finder.Settings.SightSettings_Wildlife.interval, 1f, 20f, middleAlinment: false, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_Interval.Formatted(Finder.Settings.SightSettings_Wildlife.interval), 0.05f);
		}, invert: false, useMargins: true);
		if (Current.ProgramState != ProgramState.Playing)
		{
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Finder.Settings.SightSettings_Wildlife.buckets = (int)HorizontalSlider_NewTemp(rect, Finder.Settings.SightSettings_Wildlife.buckets, 1f, 20f, middleAlinment: false, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_Buckets.Formatted(Finder.Settings.SightSettings_Wildlife.buckets), 0.05f);
			}, invert: false, useMargins: true);
		}
		collapsible.Lambda(25f, delegate(Rect rect)
		{
			Finder.Settings.SightSettings_Wildlife.carryLimit = (int)HorizontalSlider_NewTemp(rect, Finder.Settings.SightSettings_Wildlife.carryLimit, 4f, 16f, middleAlinment: false, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit.Formatted(Finder.Settings.SightSettings_Wildlife.carryLimit), 0.05f);
			if (Mouse.IsOver(rect))
			{
				TooltipHandler.TipRegion(rect, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit_Description);
			}
		}, invert: false, useMargins: true);
		collapsible.Line(1f);
		collapsible.Label(Keyed.CombatAI_Settings_Advance_Sight_Performance_Turrets);
		collapsible.Gap(1f);
		collapsible.Label(Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_Frequency.Formatted((60f / ((float)Finder.Settings.SightSettings_SettlementTurrets.buckets * (float)Finder.Settings.SightSettings_SettlementTurrets.interval)).ToString()));
		collapsible.Lambda(25f, delegate(Rect rect)
		{
			Finder.Settings.SightSettings_SettlementTurrets.interval = (int)HorizontalSlider_NewTemp(rect, Finder.Settings.SightSettings_SettlementTurrets.interval, 1f, 20f, middleAlinment: false, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_Interval.Formatted(Finder.Settings.SightSettings_SettlementTurrets.interval), 0.05f);
		}, invert: false, useMargins: true);
		if (Current.ProgramState != ProgramState.Playing)
		{
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Finder.Settings.SightSettings_SettlementTurrets.buckets = (int)HorizontalSlider_NewTemp(rect, Finder.Settings.SightSettings_SettlementTurrets.buckets, 1f, 20f, middleAlinment: false, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_Buckets.Formatted(Finder.Settings.SightSettings_SettlementTurrets.buckets), 0.05f);
			}, invert: false, useMargins: true);
		}
		collapsible.Lambda(25f, delegate(Rect rect)
		{
			Finder.Settings.SightSettings_SettlementTurrets.carryLimit = (int)HorizontalSlider_NewTemp(rect, Finder.Settings.SightSettings_SettlementTurrets.carryLimit, 4f, 16f, middleAlinment: false, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit.Formatted(Finder.Settings.SightSettings_SettlementTurrets.carryLimit), 0.05f);
			if (Mouse.IsOver(rect))
			{
				TooltipHandler.TipRegion(rect, Keyed.CombatAI_Settings_Advance_Sight_Performance_Readouts_CarryLimit_Description);
			}
		}, invert: false, useMargins: true);
	}

	private void FillCollapsible_Advance(Listing_Collapsible collapsible)
	{
		collapsible.Label(Keyed.CombatAI_Settings_Advance_Warning);
		collapsible.Line(1f);
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Advance_Enable, ref Finder.Settings.AdvancedUser);
		if (Finder.Settings.AdvancedUser)
		{
			collapsible.Line(1f);
			collapsible.Label(Keyed.CombatAI_Settings_Basic_SappingMul_Description);
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Widgets.HorizontalSlider(rect, ref Finder.Settings.Pathfinding_SappingMul, new FloatRange(0.5f, 1.5f), Keyed.CombatAI_Settings_Basic_SappingMul);
			}, invert: false, useMargins: true);
			collapsible.Line(1f);
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				float value = Finder.Settings.Pathfinding_SquadPathWidth;
				Widgets.HorizontalSlider(rect, ref value, new FloatRange(1f, 10f), Keyed.CombatAI_Settings_Advance_SquadPathWidth_Description.Formatted(Finder.Settings.Pathfinding_SquadPathWidth));
				Finder.Settings.Pathfinding_SquadPathWidth = Mathf.RoundToInt(Mathf.Clamp(value, 1f, 10f));
			}, invert: false, useMargins: true);
		}
	}

	public void FillCollapsible_FactionTechSettings(Listing_Collapsible collapsible)
	{
		collapsible.Label(Keyed.CombatAI_Settings_FactionTech_Desciption);
		collapsible.Line(1f);
		foreach (TechLevel tech in Enum.GetValues(typeof(TechLevel)))
		{
			Settings.FactionTechSettings techSettings = Finder.Settings.GetTechSettings(tech);
			collapsible.Label(Keyed.CombatAI_Settings_FactionTech_Tech.Formatted(tech.ToStringHuman()));
			collapsible.Gap(1f);
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Widgets.HorizontalSlider(rect, ref techSettings.cover, new FloatRange(0f, 3f), Keyed.CombatAI_Settings_FactionTech_Cover.Formatted(Math.Round(techSettings.cover, 2)));
			}, invert: false, useMargins: true);
			collapsible.Gap(1f);
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Widgets.HorizontalSlider(rect, ref techSettings.retreat, new FloatRange(0f, 3f), Keyed.CombatAI_Settings_FactionTech_Retreat.Formatted(Math.Round(techSettings.retreat, 2)));
			}, invert: false, useMargins: true);
			collapsible.Gap(1f);
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Widgets.HorizontalSlider(rect, ref techSettings.pathing, new FloatRange(0f, 1.25f), Keyed.CombatAI_Settings_FactionTech_Pathing.Formatted(Math.Round(techSettings.pathing, 2)));
			}, invert: false, useMargins: true);
			collapsible.Gap(1f);
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Widgets.HorizontalSlider(rect, ref techSettings.duck, new FloatRange(0f, 3f), Keyed.CombatAI_Settings_FactionTech_Duck.Formatted(Math.Round(techSettings.duck, 2)));
			}, invert: false, useMargins: true);
			collapsible.Gap(1f);
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Widgets.HorizontalSlider(rect, ref techSettings.group, new FloatRange(0f, 3f), Keyed.CombatAI_Settings_FactionTech_Group.Formatted(Math.Round(techSettings.group, 2)));
			}, invert: false, useMargins: true);
			collapsible.Gap(1f);
			collapsible.Lambda(25f, delegate(Rect rect)
			{
				Widgets.HorizontalSlider(rect, ref techSettings.sapping, new FloatRange(0f, 3f), Keyed.CombatAI_Settings_FactionTech_Sapping.Formatted(Math.Round(techSettings.sapping, 2)));
			}, invert: false, useMargins: true);
			collapsible.Line(1f);
		}
	}

	private void FillCollapsible_Debugging(Listing_Collapsible collapsible)
	{
		collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Debugging_Enable, ref Finder.Settings.Debug);
		collapsible.CheckboxLabeled("Disable quick setup menu", ref Finder.Settings.FinishedQuickSetup);
		collapsible.CheckboxLabeled("Enable job logging", ref Finder.Settings.Debug_LogJobs);
		collapsible.CheckboxLabeled("Enable cinematic mode", ref Finder.Settings.Debug_DisablePawnGuiOverlay);
		collapsible.CheckboxLabeled("Draw sight grid", ref Finder.Settings.Debug_DrawShadowCasts);
		collapsible.CheckboxLabeled("Draw sight vector field", ref Finder.Settings.Debug_DrawShadowCastsVectors);
		collapsible.CheckboxLabeled("Draw threat (pawn armor vs enemy)", ref Finder.Settings.Debug_DrawThreatCasts);
		collapsible.CheckboxLabeled("Draw proximity grid", ref Finder.Settings.Debug_DrawAvoidanceGrid_Proximity);
		collapsible.CheckboxLabeled("Draw danger grid", ref Finder.Settings.Debug_DrawAvoidanceGrid_Danger);
		collapsible.CheckboxLabeled("Draw path cost", ref Finder.Settings.Debug_DebugPathfinding);
		collapsible.CheckboxLabeled("Draw availability", ref Finder.Settings.Debug_DebugAvailability);
		collapsible.CheckboxLabeled("Debug things tracker", ref Finder.Settings.Debug_DebugThingsTracker);
		collapsible.CheckboxLabeled("Debug validate sight <color=red>EXTREMELY BAD FOR PERFORMANCE</color>", ref Finder.Settings.Debug_ValidateSight);
		collapsible.Line(1f);
		collapsible.Label("DO NOT USE THESE AT ALL - FOR DEVS ONLY - WILL FILL YOUR DISK IN 10 MINUTES");
		collapsible.CheckboxLabeled("Dump data <color=red>EXTREMELY BAD FOR PERFORMANCE THIS IS DEAD DON'T TOUCH IT</color>", ref Finder.Settings.Debug_DebugDumpData);
	}

	public override void DoSettingsWindowContents(Rect inRect)
	{
		base.DoSettingsWindowContents(inRect);
		if (!collapsibleGroupInited)
		{
			collapsibleGroupInited = true;
			collapsible_debug.Group = collapsible_groupRight;
			collapsible_groupRight.Register(collapsible_debug);
			collapsible_performance.Group = collapsible_groupRight;
			collapsible_groupRight.Register(collapsible_performance);
			collapsible_advance.Group = collapsible_groupRight;
			collapsible_groupRight.Register(collapsible_advance);
			collapsible_fog.Group = collapsible_groupLeft;
			collapsible_groupLeft.Register(collapsible_fog);
			collapsible_tech.Group = collapsible_groupLeft;
			collapsible_groupLeft.Register(collapsible_tech);
			collapsible_basic.Group = collapsible_groupLeft;
			collapsible_groupLeft.Register(collapsible_basic);
			collapsible_basic.Expanded = true;
		}
		Rect rectLeft = inRect.LeftHalf();
		if (!collapsible_groupLeft.AnyExpanded)
		{
			collapsible_basic.Expanded = true;
		}
		collapsible_basic.Begin(rectLeft, Keyed.CombatAI_Settings_Basic);
		FillCollapsible_Basic(collapsible_basic);
		collapsible_basic.End(ref rectLeft);
		rectLeft.yMin += 5f;
		collapsible_tech.Begin(rectLeft, Keyed.CombatAI_Settings_FactionTech);
		FillCollapsible_FactionTechSettings(collapsible_tech);
		collapsible_tech.End(ref rectLeft);
		rectLeft.yMin += 5f;
		collapsible_fog.Begin(rectLeft, Keyed.CombatAI_Settings_Basic_FogOfWar);
		FillCollapsible_FogOfWar(collapsible_fog);
		collapsible_fog.End(ref rectLeft);
		rectLeft.yMin += 5f;
		Rect rectRight = inRect.RightHalf();
		rectRight.xMin += 5f;
		collapsible_advance.Begin(rectRight, Keyed.CombatAI_Settings_Advance);
		FillCollapsible_Advance(collapsible_advance);
		collapsible_advance.End(ref rectRight);
		rectRight.yMin += 5f;
		if (Finder.Settings.AdvancedUser)
		{
			collapsible_debug.Begin(rectRight, Keyed.CombatAI_Settings_Debugging);
			FillCollapsible_Debugging(collapsible_debug);
			collapsible_debug.End(ref rectRight);
			rectRight.yMin += 5f;
			collapsible_performance.Begin(rectRight, Keyed.CombatAI_Settings_Advance_Sight_Performance);
			FillCollapsible_Performance(collapsible_performance);
			collapsible_performance.End(ref rectRight);
			rectRight.yMin += 5f;
		}
		WriteSettings();
	}

	private float HorizontalSlider_NewTemp(Rect rect, float val, float min, float max, bool middleAlinment, string label, float roundTo = -1f)
	{
		Widgets.HorizontalSlider(rect, ref val, new FloatRange(min, max), label, roundTo);
		return val;
	}
}
