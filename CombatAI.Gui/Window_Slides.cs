using System.Collections.Generic;
using CombatAI.R;
using UnityEngine;
using Verse;

namespace CombatAI.Gui;

public class Window_Slides : Window
{
	private int curIndex;

	private readonly List<HyperText> pages = new List<HyperText>();

	private bool[] read;

	public override Vector2 InitialSize => new Vector2(800f, 600f);

	public Window_Slides(HyperTextDef[] defs, bool forcePause = true, bool skippable = true)
	{
		read = new bool[defs.Length];
		pages = new List<HyperText>(defs.Length);
		foreach (HyperTextDef def in defs)
		{
			pages.Add(HyperTextMaker.Make(def));
		}
		doCloseX = skippable;
		base.forcePause = forcePause;
		draggable = false;
	}

	public override void DoWindowContents(Rect inRect)
	{
		HyperText page = pages[curIndex];
		page.Draw(inRect.TopPartPixels(inRect.height - 50f));
		Rect counterRect = inRect.BottomPartPixels(50f).TopPartPixels(20f);
		GUIUtility.ExecuteSafeGUIAction(delegate
		{
			GUIFont.Font = GUIFontSize.Smaller;
			GUIFont.Anchor = TextAnchor.MiddleCenter;
			Widgets.Label(counterRect, $"{curIndex + 1} / {pages.Count}");
		});
		if (curIndex != 0)
		{
			Rect buttonRect = inRect.BottomPartPixels(30f);
			buttonRect = buttonRect.ContractedBy(3f);
			buttonRect.width = 310f;
			buttonRect = buttonRect.CenteredOnXIn(inRect);
			if (curIndex < pages.Count - 1)
			{
				if (ButtonText(buttonRect.RightPartPixels(150f), "Next page >", null))
				{
					curIndex++;
				}
			}
			else if (ButtonText(buttonRect.RightPartPixels(150f), Keyed.CombatAI_Close, Color.green))
			{
				Close();
			}
			if (curIndex > 0 && ButtonText(buttonRect.LeftPartPixels(150f), "< Previous page", null))
			{
				curIndex--;
			}
			return;
		}
		Rect buttonRect2 = inRect.BottomPartPixels(30f);
		buttonRect2 = buttonRect2.ContractedBy(3f);
		buttonRect2.width = 150f;
		buttonRect2 = buttonRect2.CenteredOnXIn(inRect);
		if (pages.Count != 0)
		{
			if (ButtonText(buttonRect2, "Next page >", null))
			{
				curIndex++;
			}
		}
		else if (ButtonText(buttonRect2, Keyed.CombatAI_Close, Color.green))
		{
			Close();
		}
		static bool ButtonText(Rect rect, string text, Color? color)
		{
			bool result = false;
			GUIUtility.ExecuteSafeGUIAction(delegate
			{
				if (color.HasValue)
				{
					GUI.color = color.Value;
				}
				result = Widgets.ButtonText(rect, text);
			});
			return result;
		}
	}
}
