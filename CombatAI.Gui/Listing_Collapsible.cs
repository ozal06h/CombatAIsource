using System;
using System.Collections.Generic;
using CombatAI.R;
using UnityEngine;
using Verse;

namespace CombatAI.Gui;

public class Listing_Collapsible : IListing_Custom
{
	public class Group_Collapsible
	{
		private List<Listing_Collapsible> collapsibles;

		public List<Listing_Collapsible> AllCollapsibles
		{
			get
			{
				if (collapsibles == null)
				{
					return collapsibles = new List<Listing_Collapsible>();
				}
				return collapsibles;
			}
		}

		public bool AnyExpanded => collapsibles.Any((Listing_Collapsible c) => c.expanded);

		public void CollapseAll()
		{
			foreach (Listing_Collapsible collapsible in AllCollapsibles)
			{
				collapsible.expanded = false;
			}
		}

		public void Register(Listing_Collapsible collapsible)
		{
			AllCollapsibles.Add(collapsible);
			collapsible.expanded = false;
		}
	}

	private bool expanded;

	private Group_Collapsible group;

	public Group_Collapsible Group
	{
		get
		{
			return group;
		}
		set
		{
			group.AllCollapsibles.RemoveAll((Listing_Collapsible c) => c == this);
			group = value;
			group.Register(this);
		}
	}

	public bool Expanded
	{
		get
		{
			return expanded;
		}
		set
		{
			group.CollapseAll();
			expanded = value;
		}
	}

	public Listing_Collapsible(bool expanded = false, bool scrollViewOnOverflow = true)
		: base(scrollViewOnOverflow)
	{
		this.expanded = expanded;
		group = new Group_Collapsible();
	}

	public Listing_Collapsible(Group_Collapsible group, bool expanded = false, bool scrollViewOnOverflow = true)
		: base(scrollViewOnOverflow)
	{
		this.expanded = expanded;
		this.group = group;
		this.group.Register(this);
	}

	public virtual void Begin(Rect inRect, TaggedString title, bool drawInfo = true, bool drawIcon = true, bool hightlightIfMouseOver = true)
	{
		base.Begin(inRect);
		GUIUtility.ExecuteSafeGUIAction(delegate
		{
			GUIFont.Font = GUIFontSize.Tiny;
			GUIFont.Anchor = TextAnchor.MiddleLeft;
			RectSlice rectSlice = Slice(title.GetTextHeight(insideWidth - 30f));
			if (hightlightIfMouseOver)
			{
				Widgets.DrawHighlightIfMouseover(rectSlice.outside);
			}
			GUI.color = CollapsibleBGBorderColor;
			GUI.color = Color.gray;
			Rect inside = rectSlice.inside;
			if (drawInfo)
			{
				GUIFont.Font = GUIFontSize.Tiny;
				GUIFont.Anchor = TextAnchor.MiddleRight;
				Widgets.Label(inside, expanded ? Keyed.CombatAI_Hide : Keyed.CombatAI_Expand);
			}
			GUIFont.Font = GUIFontSize.Smaller;
			GUIFont.CurFontStyle.fontStyle = FontStyle.Normal;
			GUIFont.Anchor = TextAnchor.MiddleLeft;
			if (drawIcon)
			{
				Widgets.DrawTextureFitted(inside.LeftPartPixels(25f), expanded ? TexButton.Collapse : TexButton.Reveal, 0.65f);
				inside.xMin += 35f;
			}
			GUI.color = Color.white;
			Widgets.Label(inside, title);
			if (Widgets.ButtonInvisible(rectSlice.outside))
			{
				Expanded = !Expanded;
			}
			GUI.color = CollapsibleBGBorderColor;
			Widgets.DrawBox(rectSlice.outside);
		});
		if (Expanded)
		{
			Gap(2f);
		}
		base.Start();
	}

	public void Label(TaggedString text, string tooltip = null, bool invert = false, bool hightlightIfMouseOver = true, GUIFontSize fontSize = GUIFontSize.Tiny, FontStyle fontStyle = FontStyle.Normal)
	{
		if (invert != expanded)
		{
			base.Label(text, tooltip, hightlightIfMouseOver, fontSize, fontStyle);
		}
	}

	public bool CheckboxLabeled(TaggedString text, ref bool checkOn, string tooltip = null, bool invert = false, bool disabled = false, bool hightlightIfMouseOver = true, GUIFontSize fontSize = GUIFontSize.Tiny, FontStyle fontStyle = FontStyle.Normal)
	{
		if (invert == expanded)
		{
			return false;
		}
		return base.CheckboxLabeled(text, ref checkOn, tooltip, disabled, hightlightIfMouseOver, fontSize, fontStyle);
	}

	public void DropDownMenu<T>(string text, T selection, Func<T, string> labelLambda, Action<T> selectedLambda, IEnumerable<T> options, bool invert = false, bool disabled = false, GUIFontSize fontSize = GUIFontSize.Tiny, FontStyle fontStyle = FontStyle.Normal)
	{
		if (invert != expanded)
		{
			base.DropDownMenu(text, selection, labelLambda, selectedLambda, options, disabled, fontSize, fontStyle);
		}
	}

	public void Columns(float height, IEnumerable<Action<Rect>> lambdas, float gap = 5f, bool invert = false, bool useMargins = false, Action fallback = null)
	{
		if (invert != expanded)
		{
			base.Columns(height, lambdas, gap, useMargins, fallback);
		}
	}

	public void Lambda(float height, Action<Rect> contentLambda, bool invert = false, bool useMargins = false, Action fallback = null)
	{
		if (invert != expanded)
		{
			base.Lambda(height, contentLambda, useMargins, fallback);
		}
	}

	public void Gap(float height = 9f, bool invert = false)
	{
		if (expanded != invert)
		{
			base.Gap(height);
		}
	}

	public void Line(float thickness, bool invert = false)
	{
		if (expanded != invert)
		{
			base.Line(thickness);
		}
	}

	public override void End(ref Rect inRect)
	{
		base.End(ref inRect);
	}

	protected override RectSlice Slice(float height, bool includeMargins = true)
	{
		return base.Slice(height, includeMargins);
	}
}
