using System.Collections.Generic;
using System.Linq;
using CombatAI.R;
using UnityEngine;
using Verse;

namespace CombatAI.Gui;

public class Window_DefKindSettings : Window
{
	private string searchTerm;

	private Vector2 pos;

	private (ThingDef, PawnKindDef, Settings.DefKindAISettings)? cur;

	private readonly Listing_Collapsible collapsible;

	private readonly List<(ThingDef, PawnKindDef, Settings.DefKindAISettings)> defs;

	public override Vector2 InitialSize => new Vector2
	{
		x = Mathf.RoundToInt(Maths.Max((float)UI.screenWidth * 0.6f, 450f)),
		y = Mathf.RoundToInt(Maths.Max((float)UI.screenHeight * 0.9f, 400f))
	};

	public Window_DefKindSettings()
	{
		drawShadow = true;
		forcePause = true;
		layer = WindowLayer.Super;
		draggable = false;
		collapsible = new Listing_Collapsible();
		defs = new List<(ThingDef, PawnKindDef, Settings.DefKindAISettings)>();
		searchTerm = string.Empty;
		foreach (ThingDef def in DefDatabase<ThingDef>.AllDefs.Where((ThingDef d) => d.race != null))
		{
			foreach (PawnKindDef kind in DefDatabase<PawnKindDef>.AllDefs.Where((PawnKindDef d) => d.race == def))
			{
				defs.Add((def, kind, Finder.Settings.GetDefKindSettings(def, kind)));
			}
			defs.Add((def, null, Finder.Settings.GetDefKindSettings(def, null)));
		}
	}

	public override void DoWindowContents(Rect inRect)
	{
		collapsible.Expanded = true;
		collapsible.Begin(inRect, Keyed.CombatAI_DefKindSettings_Title, drawInfo: true, drawIcon: false);
		collapsible.Label(Keyed.CombatAI_DefKindSettings_Description);
		collapsible.Line(1f);
		if (cur.HasValue)
		{
			ThingDef def = cur?.Item1;
			PawnKindDef obj = cur?.Item2;
			collapsible.Label(Keyed.CombatAI_DefKindSettings_Selected + ":" + def.label + " " + (obj?.label ?? string.Empty), null, invert: false, hightlightIfMouseOver: true, GUIFontSize.Smaller);
			collapsible.Line(1f);
			Settings.DefKindAISettings settings = cur?.Item3;
			collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_Pather, ref settings.Pather_Enabled);
			collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_KillBoxKiller, ref settings.Pather_KillboxKiller, null, invert: false, !settings.Pather_Enabled);
			collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_Temperature, ref settings.Temperature_Enabled, null, invert: false, !settings.Pather_Enabled);
			collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_Reaction, ref settings.React_Enabled);
			collapsible.CheckboxLabeled(Keyed.CombatAI_Settings_Basic_Retreat, ref settings.Retreat_Enabled);
		}
		collapsible.Line(1f);
		collapsible.Lambda(18f, delegate(Rect rect)
		{
			Widgets.Label(rect.LeftPart(0.5f), "Def");
			Widgets.Label(rect.RightPart(0.5f), "Kind");
		}, invert: false, useMargins: true);
		collapsible.End(ref inRect);
		searchTerm = Widgets.TextField(inRect.TopPartPixels(30f).BottomPartPixels(25f), searchTerm).ToLower().Trim();
		inRect.yMin += 35f;
		GUIUtility.ScrollView(inRect.TopPartPixels(inRect.height - 45f), ref pos, defs.Where(((ThingDef, PawnKindDef, Settings.DefKindAISettings) d) => searchTerm.NullOrEmpty() || d.Item1?.label?.StartsWith(searchTerm) == true || d.Item2?.label?.ToLower().StartsWith(searchTerm) == true), ((ThingDef, PawnKindDef, Settings.DefKindAISettings) item) => 20f, delegate(Rect rect, (ThingDef, PawnKindDef, Settings.DefKindAISettings) tuple)
		{
			ThingDef ıtem = tuple.Item1;
			PawnKindDef ıtem2 = tuple.Item2;
			(ThingDef, PawnKindDef, Settings.DefKindAISettings) tuple2 = tuple;
			(ThingDef, PawnKindDef, Settings.DefKindAISettings)? tuple3 = cur;
			if (tuple3.HasValue)
			{
				(ThingDef, PawnKindDef, Settings.DefKindAISettings) tuple4 = tuple2;
				(ThingDef, PawnKindDef, Settings.DefKindAISettings) valueOrDefault = tuple3.GetValueOrDefault();
				if (tuple4.Item1 == valueOrDefault.Item1 && tuple4.Item2 == valueOrDefault.Item2 && tuple4.Item3 == valueOrDefault.Item3)
				{
					Widgets.DrawHighlight(rect);
				}
			}
			Widgets.DefLabelWithIcon(rect.LeftPart(0.5f), ıtem);
			if (ıtem2 != null)
			{
				Widgets.DefLabelWithIcon(rect.RightPart(0.5f), ıtem2);
			}
			if (Widgets.ButtonInvisible(rect, doMouseoverSound: false))
			{
				cur = tuple;
			}
		});
		inRect.yMin += inRect.height - 40f;
		Vector2 center = inRect.center;
		inRect.width = 200f;
		inRect.center = center;
		if (Widgets.ButtonText(inRect, Keyed.CombatAI_Close))
		{
			Close();
		}
	}
}
