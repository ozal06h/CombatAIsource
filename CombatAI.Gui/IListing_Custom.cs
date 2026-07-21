using System;
using System.Collections.Generic;
using System.Linq;
using CombatAI.Compatibility;
using UnityEngine;
using Verse;

namespace CombatAI.Gui;

public abstract class IListing_Custom
{
	protected struct RectSlice(Rect inside, Rect outside)
	{
		public Rect inside = inside;

		public Rect outside = outside;
	}

	public const float ScrollViewWidthDelta = 25f;

	public readonly bool ScrollViewOnOverflow;

	public Color CollapsibleBGBorderColor = WidgetsCompat.MenuSectionBGBorderColor;

	public Color CollapsibleBGColor = Widgets.MenuSectionBGFillColor;

	protected Rect contentRect;

	protected float curYMin;

	private Rect inRect;

	protected float inXMax;

	protected float inXMin;

	protected float inYMax;

	protected float inYMin;

	protected bool isOverflowing;

	protected Vector2 margins = new Vector2(8f, 4f);

	protected float previousHeight;

	public Vector2 ScrollPosition = Vector2.zero;

	private bool started;

	protected virtual bool Overflowing => isOverflowing;

	protected virtual float insideWidth => inXMax - inXMin - margins.x * 2f;

	public virtual Vector4 Margins => margins;

	public Rect Rect
	{
		get
		{
			return new Rect(inXMin, curYMin, inXMax - inXMin, inYMax - curYMin);
		}
		set
		{
			inXMin = value.xMin;
			inXMax = value.xMax;
			curYMin = value.yMin;
			inYMin = value.yMin;
			inYMax = value.yMax;
		}
	}

	public IListing_Custom(bool scrollViewOnOverflow = true)
	{
		ScrollViewOnOverflow = scrollViewOnOverflow;
	}

	protected virtual void Begin(Rect inRect, bool scrollViewOnOverflow = true)
	{
		this.inRect = inRect;
		if (ScrollViewOnOverflow && started && inRect.height < previousHeight)
		{
			isOverflowing = true;
			GUIUtility.StashGUIState();
			GUI.color = Color.white;
			contentRect = new Rect(0f, 0f, inRect.width - 25f, previousHeight);
			inYMin = contentRect.yMin;
			Rect = contentRect;
			Widgets.BeginScrollView(inRect, ref ScrollPosition, contentRect);
			GUIUtility.RestoreGUIState();
		}
		else
		{
			inYMin = inRect.yMin;
			Rect = new Rect(inRect.x, inRect.y, inRect.width, inRect.height);
		}
	}

	protected virtual void Start()
	{
		GUIUtility.StashGUIState();
		GUIFont.Font = GUIFontSize.Tiny;
		GUIFont.CurFontStyle.fontStyle = FontStyle.Normal;
	}

	protected virtual void Label(TaggedString text, string tooltip = null, bool hightlightIfMouseOver = true, GUIFontSize fontSize = GUIFontSize.Tiny, FontStyle fontStyle = FontStyle.Normal)
	{
		RectSlice slice = Slice(text.GetTextHeight(insideWidth));
		if (hightlightIfMouseOver)
		{
			Widgets.DrawHighlightIfMouseover(slice.outside);
		}
		GUIFont.Font = fontSize;
		GUIFont.CurFontStyle.fontStyle = fontStyle;
		Widgets.Label(slice.inside, text);
		if (tooltip != null)
		{
			TooltipHandler.TipRegion(slice.outside, tooltip);
		}
	}

	protected virtual bool CheckboxLabeled(TaggedString text, ref bool checkOn, string tooltip = null, bool disabled = false, bool hightlightIfMouseOver = true, GUIFontSize fontSize = GUIFontSize.Tiny, FontStyle fontStyle = FontStyle.Normal)
	{
		bool changed = false;
		bool checkOnInt = checkOn;
		GUIFont.Font = fontSize;
		GUIFont.CurFontStyle.fontStyle = fontStyle;
		RectSlice slice = Slice(text.GetTextHeight(insideWidth - 23f));
		if (hightlightIfMouseOver)
		{
			Widgets.DrawHighlightIfMouseover(slice.outside);
		}
		GUIUtility.CheckBoxLabeled(slice.inside, text, ref checkOnInt, disabled, monotone: false, 23f, GUIFontSize.Tiny, FontStyle.Normal, placeCheckboxNearText: false, drawHighlightIfMouseover: false);
		if (tooltip != null)
		{
			TooltipHandler.TipRegion(slice.outside, tooltip);
		}
		if (checkOnInt != checkOn)
		{
			checkOn = checkOnInt;
			changed = true;
		}
		return changed;
	}

	protected virtual void Columns(float height, IEnumerable<Action<Rect>> lambdas, float gap = 5f, bool useMargins = false, Action fallback = null)
	{
		if (lambdas.Count() == 1)
		{
			Lambda(height, lambdas.First(), useMargins, fallback);
			return;
		}
		Rect rect = (useMargins ? Slice(height).inside : Slice(height).outside);
		Rect[] columns = rect.Columns(lambdas.Count(), gap);
		int i = 0;
		foreach (Action<Rect> lambda in lambdas)
		{
			GUIUtility.ExecuteSafeGUIAction(delegate
			{
				Action<Rect> action = lambda;
				Rect[] array = columns;
				int num = i;
				i = num + 1;
				action(array[num]);
			}, fallback);
		}
	}

	protected virtual void DropDownMenu<T>(TaggedString text, T selection, Func<T, string> labelLambda, Action<T> selectedLambda, IEnumerable<T> options, bool disabled = false, GUIFontSize fontSize = GUIFontSize.Tiny, FontStyle fontStyle = FontStyle.Normal)
	{
		string selectedText = labelLambda(selection);
		GUIFont.Font = fontSize;
		GUIFont.CurFontStyle.fontStyle = fontStyle;
		Rect rect = Slice(selectedText.GetTextHeight(insideWidth - 23f)).inside;
		Rect[] columns = rect.Columns(2);
		Widgets.Label(columns[0], text);
		if (Widgets.ButtonText(columns[1], selectedText, drawBackground: true, doMouseoverSound: true, !disabled))
		{
			GUIUtility.DropDownMenu(labelLambda, selectedLambda, options);
		}
	}

	protected virtual void Lambda(float height, Action<Rect> contentLambda, bool useMargins = false, Action fallback = null)
	{
		RectSlice slice = Slice(height);
		GUIUtility.ExecuteSafeGUIAction(delegate
		{
			contentLambda(useMargins ? slice.inside : slice.outside);
		}, fallback);
	}

	protected virtual void Gap(float height = 9f)
	{
		Slice(height, includeMargins: false);
	}

	protected virtual void Line(float thickness)
	{
		Gap(3.5f);
		Widgets.DrawBoxSolid(Slice(thickness, includeMargins: false).outside, CollapsibleBGBorderColor);
		Gap(3.5f);
	}

	public virtual void End(ref Rect inRect)
	{
		Gap(5f);
		GUI.color = CollapsibleBGBorderColor;
		Widgets.DrawBox(new Rect(inXMin, inYMin, inXMax - inXMin, curYMin - inYMin));
		started = true;
		previousHeight = Mathf.Abs(inYMin - curYMin);
		if (isOverflowing)
		{
			Widgets.EndScrollView();
			if (started && inRect.height < previousHeight)
			{
				GUI.color = CollapsibleBGBorderColor;
				Widgets.DrawBox(new Rect(inRect.xMin, inRect.yMin, inRect.width - 25f, 1f));
				Widgets.DrawBox(new Rect(inRect.xMin, inRect.yMax - 1f, inRect.width - 25f, 1f));
			}
			inRect.yMin = Maths.Min(curYMin + this.inRect.yMin, this.inRect.yMax);
		}
		else
		{
			inRect.yMin = curYMin;
		}
		isOverflowing = false;
		GUIUtility.RestoreGUIState();
	}

	protected virtual RectSlice Slice(float height, bool includeMargins = true)
	{
		Rect outside = new Rect(inXMin, curYMin, inXMax - inXMin, includeMargins ? (height + margins.y) : height);
		Rect inside = new Rect(outside);
		if (includeMargins)
		{
			inside.xMin += margins.x * 2f;
			inside.xMax -= margins.x;
			inside.yMin += margins.y / 2f;
			inside.yMax -= margins.y / 2f;
		}
		curYMin += (includeMargins ? (height + margins.y) : height);
		Widgets.DrawBoxSolid(outside, CollapsibleBGColor);
		return new RectSlice(inside, outside);
	}
}
