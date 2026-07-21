using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace CombatAI.Gui;

public abstract class ISelector_GenericSelection<T> : ISelector
{
	public IEnumerable<T> items;

	public string searchString = "";

	public Action<T> selectionAction;

	public bool useSearchBar = true;

	public virtual float RowHeight => 28f;

	public ISelector_GenericSelection(IEnumerable<T> defs, Action<T> selectionAction, bool integrated = false, Action closeAction = null)
		: base(integrated, closeAction)
	{
		items = defs;
		this.selectionAction = selectionAction;
	}

	protected abstract void DoSingleItem(Rect rect, T item);

	protected abstract bool ItemMatchSearchString(T item);

	public override void DoContent(Rect inRect)
	{
		if (useSearchBar)
		{
			Rect searchRect = inRect.TopPartPixels(25f);
			GUIFont.Font = GUIFontSize.Tiny;
			Widgets.ButtonImage(searchRect.LeftPartPixels(25f), TexButton.OpenInspector);
			searchRect.xMin += 25f;
			searchString = Widgets.TextField(searchRect, searchString).ToLower();
			inRect.yMin += 30f;
		}
		try
		{
			GUIUtility.ScrollView(inRect, ref scrollPosition, items, delegate(T item)
			{
				if (searchString.NullOrEmpty())
				{
					return RowHeight;
				}
				return (!ItemMatchSearchString(item)) ? (-1f) : RowHeight;
			}, delegate(Rect rect, T item)
			{
				DoSingleItem(rect, item);
				if (Widgets.ButtonInvisible(rect))
				{
					selectionAction(item);
					if (!integrated)
					{
						Close();
					}
				}
			});
		}
		catch (Exception ex)
		{
			Log.Error(ex.ToString());
		}
	}
}
