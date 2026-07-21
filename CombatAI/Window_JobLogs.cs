using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using CombatAI.Compatibility;
using CombatAI.Comps;
using CombatAI.Gui;
using CombatAI.Patches;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace CombatAI;

public class Window_JobLogs : Window
{
	private readonly Listing_Collapsible collapsible;

	private readonly Listing_Collapsible collapsible_dutyTest;

	public ThingComp_CombatAI comp;

	private bool dragging1;

	private bool dragging2;

	private Map map;

	private Vector2 scorllPos;

	private JobLog selectedLog;

	private float viewRatio1;

	private float viewRatio2;

	public override Vector2 InitialSize => new Vector2(1000f, 600f);

	public Pawn Pawn => comp.selPawn;

	public List<JobLog> Logs => comp.jobLogs;

	public Window_JobLogs(ThingComp_CombatAI comp)
	{
		collapsible = new Listing_Collapsible();
		collapsible_dutyTest = new Listing_Collapsible();
		viewRatio1 = 0.5f;
		viewRatio2 = 0.8f;
		this.comp = comp;
		map = comp.parent.Map;
		resizeable = true;
		draggable = true;
		doCloseX = true;
		preventCameraMotion = false;
	}

	public static void ShowTutorial()
	{
		HyperTextDef[] pages = new HyperTextDef[4]
		{
			CombatAI_HyperTextDefOf.CombatAI_DevJobTutorial1,
			CombatAI_HyperTextDefOf.CombatAI_DevJobTutorial2,
			CombatAI_HyperTextDefOf.CombatAI_DevJobTutorial3,
			CombatAI_HyperTextDefOf.CombatAI_DevJobTutorial4
		};
		Window_Slides slides = new Window_Slides(pages, forcePause: true, skippable: false);
		Find.WindowStack.Add(slides);
	}

	public override void DoWindowContents(Rect inRect)
	{
		CombatAI.Gui.GUIUtility.ExecuteSafeGUIAction(delegate
		{
			Rect rect = inRect.RightPart(1f - viewRatio2);
			Rect inRect2 = inRect.LeftPart(viewRatio2);
			Rect rect2 = rect.LeftPartPixels(18f);
			rect.xMin += 18f;
			Event current = Event.current;
			bool flag = Mouse.IsOver(rect2);
			if (current.type == EventType.MouseDown && current.button == 0 && flag)
			{
				dragging2 = true;
				current.Use();
			}
			if (dragging2)
			{
				viewRatio2 = Mathf.Clamp((current.mousePosition.x - inRect.xMin) / (inRect.xMax - inRect.xMin), 0.6f, 0.9f);
			}
			if (current.type == EventType.MouseUp && current.button == 0 && dragging2)
			{
				dragging2 = false;
				current.Use();
			}
			DrawDragBarVertical(rect2);
			ThingWithComps parent = comp.parent;
			if (parent != null && !parent.Destroyed && comp.parent.Spawned)
			{
				DoTestContents(rect);
			}
			DoJobLogContents(inRect2);
		});
	}

	private void DoTestContents(Rect inRect)
	{
		Pawn pawn = comp.selPawn;
		if (pawn == null)
		{
			return;
		}
		collapsible_dutyTest.Expanded = true;
		collapsible_dutyTest.Begin(inRect, "Test tools", drawInfo: false, drawIcon: false);
		collapsible_dutyTest.Label("Test suite");
		collapsible_dutyTest.Gap(2f);
		if (ButtonText(collapsible_dutyTest, "Assault colony duty"))
		{
			foreach (Pawn other in Find.Selector.SelectedPawns)
			{
				other.mindState.duty = new PawnDuty(DutyDefOf.AssaultColony);
			}
			Messages.Message("Success: Assaulting colony", MessageTypeDefOf.CautionInput);
		}
		if (ButtonText(collapsible_dutyTest, "Defend position"))
		{
			Find.Targeter.BeginTargeting(new TargetingParameters
			{
				canTargetAnimals = false,
				canTargetBuildings = false,
				canTargetCorpses = false,
				canTargetHumans = false,
				canTargetSelf = false,
				canTargetMechs = false,
				canTargetLocations = true
			}, delegate(LocalTargetInfo info)
			{
				if (info.Cell.IsValid)
				{
					foreach (Pawn current in Find.Selector.SelectedPawns)
					{
						current.mindState.duty = new PawnDuty(DutyDefOf.Defend, info);
					}
					Messages.Message("Success: Defending current position", MessageTypeDefOf.CautionInput);
				}
			});
		}
		if (ButtonText(collapsible_dutyTest, "Hunt down enemy"))
		{
			foreach (Pawn other2 in Find.Selector.SelectedPawns)
			{
				other2.mindState.duty = new PawnDuty(DutyDefOf.HuntEnemiesIndividual);
			}
			Messages.Message("Success: Hunting enemies individuals", MessageTypeDefOf.CautionInput);
		}
		if (ButtonText(collapsible_dutyTest, "Escort"))
		{
			Find.Targeter.BeginTargeting(new TargetingParameters
			{
				canTargetAnimals = true,
				canTargetBuildings = false,
				canTargetCorpses = false,
				canTargetHumans = true,
				canTargetSelf = false,
				canTargetLocations = false,
				canTargetMechs = false
			}, delegate(LocalTargetInfo info)
			{
				if (info.Thing is Pawn pawn2)
				{
					foreach (Pawn current in Find.Selector.SelectedPawns)
					{
						current.mindState.duty = new PawnDuty(CombatAI_DutyDefOf.CombatAI_Escort, pawn2);
						current.mindState.duty.radius = 15f;
					}
					Messages.Message($"Success: Escorting {pawn2}", MessageTypeDefOf.CautionInput);
				}
			});
		}
		collapsible_dutyTest.Line(1f);
		if (ButtonText(collapsible_dutyTest, "Flash pathfinding to"))
		{
			Find.Targeter.BeginTargeting(new TargetingParameters
			{
				canTargetAnimals = false,
				canTargetBuildings = false,
				canTargetCorpses = false,
				canTargetHumans = false,
				canTargetSelf = false,
				canTargetMechs = false,
				canTargetLocations = true
			}, delegate(LocalTargetInfo info)
			{
				if (info.Cell.IsValid)
				{
					PathFinder_Patch.FlashSearch = true;
					try
					{
						PawnPath pawnPath = PathFinderCompat.FindPath(pawn.Map, pawn.Position, info.Cell, pawn);
						if (pawnPath != null && pawnPath.Found)
						{
							pawnPath.ReleaseToPool();
						}
					}
					catch (Exception ex)
					{
						Log.Error(ex.ToString());
					}
					finally
					{
						PathFinder_Patch.FlashSearch = false;
					}
				}
			});
		}
		if (ButtonText(collapsible_dutyTest, "Flash sapper path to"))
		{
			Find.Targeter.BeginTargeting(new TargetingParameters
			{
				canTargetAnimals = false,
				canTargetBuildings = false,
				canTargetCorpses = false,
				canTargetHumans = false,
				canTargetSelf = false,
				canTargetMechs = false,
				canTargetLocations = true
			}, delegate(LocalTargetInfo info)
			{
				if (info.Cell.IsValid)
				{
					PathFinder_Patch.FlashSapperPath = true;
					try
					{
						PawnPath pawnPath = PathFinderCompat.FindPath(pawn.Map, pawn.Position, info.Cell, pawn);
						if (pawnPath != null && pawnPath.Found)
						{
							pawnPath.ReleaseToPool();
						}
					}
					catch (Exception ex)
					{
						Log.Error(ex.ToString());
					}
					finally
					{
						PathFinder_Patch.FlashSapperPath = false;
					}
				}
			});
		}
		if (ButtonText(collapsible_dutyTest, "Region-wise distance"))
		{
			Find.Targeter.BeginTargeting(new TargetingParameters
			{
				canTargetAnimals = false,
				canTargetBuildings = false,
				canTargetCorpses = false,
				canTargetHumans = false,
				canTargetSelf = false,
				canTargetMechs = false,
				canTargetLocations = true
			}, delegate(LocalTargetInfo info)
			{
				if (info.Cell.IsValid)
				{
					Stopwatch stopwatch = new Stopwatch();
					int num = 0;
					stopwatch.Start();
					for (int i = 0; i < 128; i++)
					{
						num = comp.parent.Position.HeuristicDistanceTo_RegionWise(info.Cell, map);
					}
					stopwatch.Stop();
					float num2 = (float)stopwatch.ElapsedTicks / (float)Stopwatch.Frequency * 1000f / 128f;
					Messages.Message($"Distance is {num} regions, took {num2} ms", MessageTypeDefOf.CautionInput);
				}
			});
		}
		if (ButtonText(collapsible_dutyTest, "Cell-wise distance"))
		{
			Find.Targeter.BeginTargeting(new TargetingParameters
			{
				canTargetAnimals = false,
				canTargetBuildings = false,
				canTargetCorpses = false,
				canTargetHumans = false,
				canTargetSelf = false,
				canTargetMechs = false,
				canTargetLocations = true
			}, delegate(LocalTargetInfo info)
			{
				if (info.Cell.IsValid)
				{
					Stopwatch stopwatch = new Stopwatch();
					float num = 0f;
					stopwatch.Start();
					for (int i = 0; i < 128; i++)
					{
						num = comp.parent.Position.HeuristicDistanceTo(info.Cell, map);
					}
					stopwatch.Stop();
					float num2 = (float)stopwatch.ElapsedTicks / (float)Stopwatch.Frequency * 1000f / 128f;
					Messages.Message($"Distance is {num} cells, took {num2} ms", MessageTypeDefOf.CautionInput);
				}
			});
		}
		if (ButtonText(collapsible_dutyTest, "Reachability check"))
		{
			Pawn parentPawn = comp.selPawn;
			Find.Targeter.BeginTargeting(new TargetingParameters
			{
				canTargetAnimals = false,
				canTargetBuildings = false,
				canTargetCorpses = false,
				canTargetHumans = false,
				canTargetSelf = false,
				canTargetMechs = false,
				canTargetLocations = true,
				validator = delegate(TargetInfo info)
				{
					if (info.Cell.IsValid && info.Cell.InBounds(map))
					{
						string text = $"ByPawn={parentPawn.CanReach(info.Cell, PathEndMode.InteractionCell, Danger.Deadly, canBashDoors: true, canBashFences: true)}\n" + $"NoPassClosedDoors={parentPawn.CanReach(info.Cell, PathEndMode.InteractionCell, Danger.Deadly, canBashDoors: true, canBashFences: true, TraverseMode.NoPassClosedDoors)}\n" + $"NoPassClosedDoorsOrWater={parentPawn.CanReach(info.Cell, PathEndMode.InteractionCell, Danger.Deadly, canBashDoors: true, canBashFences: true, TraverseMode.NoPassClosedDoorsOrWater)}\n" + $"PassDoors={parentPawn.CanReach(info.Cell, PathEndMode.InteractionCell, Danger.Deadly, canBashDoors: true, canBashFences: true, TraverseMode.PassDoors)}\n" + $"PassAllDestroyableThings={parentPawn.CanReach(info.Cell, PathEndMode.InteractionCell, Danger.Deadly, canBashDoors: true, canBashFences: true, TraverseMode.PassAllDestroyableThings)}\n" + $"PassAllDestroyableThingsNotWater={parentPawn.CanReach(info.Cell, PathEndMode.InteractionCell, Danger.Deadly, canBashDoors: true, canBashFences: true, TraverseMode.PassAllDestroyableThingsNotWater)}\n";
						Log.Message(text);
					}
					return true;
				}
			}, delegate
			{
			});
		}
		if (ButtonText(collapsible_dutyTest, "End all jobs"))
		{
			foreach (Pawn other3 in Find.Selector.SelectedPawns)
			{
				other3.jobs.ClearQueuedJobs();
				other3.jobs.StopAll();
			}
			Messages.Message("Success: All jobs stopped", MessageTypeDefOf.CautionInput);
		}
		collapsible_dutyTest.End(ref inRect);
	}

	private void DoJobLogContents(Rect inRect)
	{
		CombatAI.Gui.GUIUtility.ExecuteSafeGUIAction(delegate
		{
			GUIFont.Font = GUIFontSize.Tiny;
			GUIFont.CurFontStyle.fontStyle = FontStyle.Bold;
			if (Find.Selector.SelectedPawns.Count == 0)
			{
				string text = "WARNING: No pawn selected or the previously selected pawn died!";
				Widgets.DrawBoxSolid(inRect.TopPartPixels(20f).LeftPartPixels(text.GetWidthCached() + 20f), Color.red);
				Widgets.Label(inRect.TopPartPixels(20f), text);
			}
			else
			{
				Widgets.Label(inRect.TopPartPixels(20f), $"Viewing job logs for <color=green>{comp.parent}</color>");
			}
			GUIFont.Font = GUIFontSize.Tiny;
			GUIFont.CurFontStyle.fontStyle = FontStyle.Normal;
			if (Widgets.ButtonText(inRect.TopPartPixels(18f).RightPartPixels(175f).LeftPartPixels(175f), "Open Job Log Tutorial"))
			{
				ShowTutorial();
			}
			GUI.color = Color.green;
			if (Widgets.ButtonText(inRect.TopPartPixels(18f).RightPartPixels(350f).LeftPartPixels(175f), "Copy short report to clipboard") && comp.jobLogs.Count > 0)
			{
				StringBuilder stringBuilder = new StringBuilder();
				int num = Maths.Min(comp.jobLogs.Count, 10);
				stringBuilder.AppendFormat("{0} jobs copied", num);
				stringBuilder.AppendLine("------------------------------------------------------");
				for (int i = 0; i < num; i++)
				{
					stringBuilder.Append(comp.jobLogs[i]);
					if (i < num - 1)
					{
						stringBuilder.AppendLine();
						stringBuilder.AppendLine("------------------------------------------------------");
						stringBuilder.AppendLine();
					}
				}
				UnityEngine.GUIUtility.systemCopyBuffer = stringBuilder.ToString();
				Messages.Message("Short report copied to clipboard", MessageTypeDefOf.CautionInput);
			}
		});
		if (Find.Selector.SelectedPawns.Count == 1)
		{
			ThingComp_CombatAI temp = Find.Selector.SelectedPawns[0].AI();
			if (temp != comp)
			{
				comp = temp;
				map = comp.parent.Map;
				selectedLog = null;
			}
		}
		inRect.yMin += 20f;
		Rect header = inRect.TopPartPixels(22f);
		Widgets.DrawMenuSection(header);
		header.xMin += 10f;
		CombatAI.Gui.GUIUtility.Row(header, new List<Action<Rect>>
		{
			delegate(Rect rect)
			{
				GUIFont.Anchor = TextAnchor.MiddleLeft;
				Widgets.Label(rect, "Job".Fit(rect));
			},
			delegate(Rect rect)
			{
				GUIFont.Anchor = TextAnchor.MiddleLeft;
				Widgets.Label(rect, "ID".Fit(rect));
			},
			delegate(Rect rect)
			{
				GUIFont.Anchor = TextAnchor.MiddleLeft;
				Widgets.Label(rect, "Duty".Fit(rect));
			},
			delegate(Rect rect)
			{
				GUIFont.Anchor = TextAnchor.MiddleLeft;
				Widgets.Label(rect, "ThinkTrace.First".Fit(rect));
			},
			delegate(Rect rect)
			{
				GUIFont.Anchor = TextAnchor.MiddleLeft;
				Widgets.Label(rect, "ThinkTrace.Lasts".Fit(rect));
			},
			delegate(Rect rect)
			{
				Widgets.Label(rect, "Timestamp".Fit(rect));
			}
		}, drawDivider: false);
		inRect.yMin += 25f;
		if (!Logs.NullOrEmpty())
		{
			CombatAI.Gui.GUIUtility.ScrollView((selectedLog != null) ? inRect.TopPart(viewRatio1) : inRect, ref scorllPos, Logs, GetHeight, DrawJobLog);
		}
		if (selectedLog != null)
		{
			Rect botRect = inRect.BottomPart(1f - viewRatio1);
			Rect barRect = botRect.TopPartPixels(18f);
			botRect.yMin += 18f;
			Event current = Event.current;
			bool mouseOverDragBar = Mouse.IsOver(barRect);
			if (current.type == EventType.MouseDown && current.button == 0 && mouseOverDragBar)
			{
				dragging1 = true;
				current.Use();
			}
			if (dragging1)
			{
				viewRatio1 = Mathf.Clamp((current.mousePosition.y - inRect.yMin) / (inRect.yMax - inRect.yMin), 0.2f, 0.8f);
			}
			if (current.type == EventType.MouseUp && current.button == 0 && dragging1)
			{
				dragging1 = false;
				current.Use();
			}
			DrawDragBarHorizontal(barRect);
			DrawSelection(botRect);
		}
	}

	private void DrawSelection(Rect inRect)
	{
		Widgets.DrawBoxSolidWithOutline(inRect, collapsible.CollapsibleBGColor, WidgetsCompat.MenuSectionBGBorderColor);
		inRect = inRect.ContractedBy(1f);
		collapsible.CollapsibleBGBorderColor = collapsible.CollapsibleBGColor;
		collapsible.Expanded = true;
		collapsible.Begin(inRect, "Details: " + selectedLog.job, drawInfo: false, drawIcon: false);
		collapsible.Lambda(20f, delegate(Rect rect)
		{
			if (Widgets.ButtonText(rect.LeftPartPixels(150f), "Copy job data to clipboard"))
			{
				UnityEngine.GUIUtility.systemCopyBuffer = selectedLog.ToString();
				Messages.Message("Job info copied to clipboard", MessageTypeDefOf.CautionInput);
			}
			if (selectedLog.path != null && Widgets.ButtonText(rect.LeftPartPixels(300f).RightPartPixels(150f), "Flash path"))
			{
				Messages.Message("Flashed path", MessageTypeDefOf.CautionInput);
				DebugCellDrawerCompat.ClearDebugCells(map.debugDrawer);
				for (int i = 0; i < selectedLog.path.Count; i++)
				{
					map.debugDrawer.FlashCell(selectedLog.path[i], (float)i / (float)selectedLog.path.Count, $"{selectedLog.path.Count - i}");
				}
			}
			if (selectedLog.pathSapper != null && Widgets.ButtonText(rect.LeftPartPixels(450f).RightPartPixels(150f), "Flash sapper path"))
			{
				Messages.Message("Flashed sapper path", MessageTypeDefOf.CautionInput);
				DebugCellDrawerCompat.ClearDebugCells(map.debugDrawer);
				for (int j = 0; j < selectedLog.pathSapper.Count; j++)
				{
					map.debugDrawer.FlashCell(selectedLog.pathSapper[j], (float)j / (float)selectedLog.pathSapper.Count, $"{selectedLog.pathSapper.Count - j}");
				}
			}
		});
		collapsible.Label("JobDef.defName:\t" + selectedLog.job);
		collapsible.Line(1f);
		collapsible.Label("DutyDef.defName:\t" + selectedLog.duty);
		collapsible.Label("Notes:\t" + selectedLog.note);
		collapsible.Line(1f);
		collapsible.Lambda(40f, delegate(Rect rect)
		{
			rect.xMin += 20f;
			Rect rect2 = rect.TopHalf();
			Rect rect3 = rect.BottomHalf();
			if (Mouse.IsOver(rect2))
			{
				GlobalTargetInfo target = new GlobalTargetInfo(selectedLog.origin, map);
				TargetHighlighter.Highlight(target, arrow: true, colonistBar: false, circleOverlay: true);
				Widgets.DrawHighlight(rect2);
				if (Widgets.ButtonInvisible(rect2))
				{
					CameraJumper.TryJump(target);
					map.debugDrawer.FlashCell(selectedLog.origin, 0.01f, "s", 120);
				}
			}
			Widgets.Label(rect2, $"origin:\t\t{selectedLog.origin}");
			if (selectedLog.destination.IsValid && Mouse.IsOver(rect3))
			{
				GlobalTargetInfo target2 = new GlobalTargetInfo(selectedLog.destination, map);
				TargetHighlighter.Highlight(target2, arrow: true, colonistBar: false, circleOverlay: true);
				Widgets.DrawHighlight(rect3);
				if (Widgets.ButtonInvisible(rect3))
				{
					CameraJumper.TryJump(target2);
					map.debugDrawer.FlashCell(selectedLog.destination, 0.99f, "d", 120);
				}
			}
			Widgets.Label(rect3, $"destination:\t{selectedLog.destination}");
		});
		collapsible.Line(1f);
		foreach (string s in selectedLog.thinknode)
		{
			collapsible.Label(s);
		}
		collapsible.Line(1f);
		foreach (string s2 in selectedLog.stacktrace)
		{
			collapsible.Label(s2);
		}
		collapsible.End(ref inRect);
	}

	private void DrawDragBarHorizontal(Rect inRect)
	{
		if (Mouse.IsOver(inRect))
		{
			Widgets.DrawHighlight(inRect);
		}
		inRect = inRect.ContractedBy(1f);
		CombatAI.Gui.GUIUtility.ExecuteSafeGUIAction(delegate
		{
			inRect.yMin += inRect.height / 2f;
			Widgets.DrawLine(new Vector2(inRect.xMin, inRect.yMin), new Vector2(inRect.xMax, inRect.yMin), WidgetsCompat.MenuSectionBGBorderColor, 1f);
		});
	}

	private void DrawDragBarVertical(Rect inRect)
	{
		if (Mouse.IsOver(inRect))
		{
			Widgets.DrawHighlight(inRect);
		}
		inRect = inRect.ContractedBy(1f);
		CombatAI.Gui.GUIUtility.ExecuteSafeGUIAction(delegate
		{
			inRect.xMin += inRect.width / 2f;
			Widgets.DrawLine(new Vector2(inRect.xMin, inRect.yMin), new Vector2(inRect.xMin, inRect.yMax), WidgetsCompat.MenuSectionBGBorderColor, 1f);
		});
	}

	private void DrawJobLog(Rect inRect, JobLog jobLog)
	{
		if (Widgets.ButtonInvisible(inRect))
		{
			selectedLog = jobLog;
		}
		if (selectedLog == jobLog)
		{
			Widgets.DrawHighlight(inRect);
		}
		CombatAI.Gui.GUIUtility.Row(inRect, new List<Action<Rect>>
		{
			delegate(Rect rect)
			{
				rect.xMin += 5f;
				Widgets.Label(rect, jobLog.job.Fit(rect));
			},
			delegate(Rect rect)
			{
				Widgets.Label(rect, $"{jobLog.id}".Fit(rect));
			},
			delegate(Rect rect)
			{
				Widgets.Label(rect, jobLog.duty.Fit(rect));
			},
			delegate(Rect rect)
			{
				string text = (jobLog.thinknode.NullOrEmpty() ? "unknown" : jobLog.thinknode.First());
				Widgets.Label(rect, text.Fit(rect));
			},
			delegate(Rect rect)
			{
				string text = (jobLog.thinknode.NullOrEmpty() ? "unknown" : jobLog.thinknode.Last());
				Widgets.Label(rect, text.Fit(rect));
			},
			delegate(Rect rect)
			{
				Widgets.Label(rect, $"{Math.Round((float)(GenTicks.TicksGame - jobLog.timestamp) / 60f, 0)} seconds ago".Fit(rect));
			}
		}, drawDivider: false);
	}

	private float GetHeight(JobLog jobLog)
	{
		return 20f;
	}

	private static bool ButtonText(Listing_Collapsible collapsible, string text)
	{
		bool result = false;
		collapsible.Lambda(20f, delegate(Rect rect)
		{
			GUI.color = Color.yellow;
			rect.xMin += 5f;
			if (Mouse.IsOver(rect))
			{
				Widgets.DrawHighlight(rect);
			}
			result = Widgets.ButtonText(rect, text, drawBackground: false, doMouseoverSound: true, active: true, TextAnchor.MiddleLeft);
		});
		return result;
	}
}
