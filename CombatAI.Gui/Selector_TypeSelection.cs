using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace CombatAI.Gui;

public class Selector_TypeSelection : ISelector_GenericSelection<Type>
{
	private static readonly Dictionary<Type, string> cache = new Dictionary<Type, string>();

	private readonly int count;

	private readonly Type[] types;

	private Rect viewRect = Rect.zero;

	public override float RowHeight => 24f;

	public Selector_TypeSelection(Type t, Action<Type> selectionAction, bool integrated = false, Action closeAction = null)
		: base((IEnumerable<Type>)t.AllSubclassesNonAbstract(), selectionAction, integrated, closeAction)
	{
		types = t.AllSubclassesNonAbstract().ToArray();
		count = types.Length;
	}

	public override void DoContent(Rect inRect)
	{
		FillTypeContent(inRect);
	}

	protected void FillTypeContent(Rect inRect)
	{
		try
		{
			GUIUtility.ScrollView(inRect, ref scrollPosition, types, delegate(Type type)
			{
				if (searchString.NullOrEmpty())
				{
					return RowHeight;
				}
				return (!ItemMatchSearchString(type)) ? RowHeight : (-1f);
			}, delegate(Rect rect, Type type)
			{
				DoSingleItem(rect, type);
				if (Widgets.ButtonInvisible(rect))
				{
					selectionAction(type);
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

	protected override void DoSingleItem(Rect rect, Type item)
	{
		if (!cache.TryGetValue(item, out var name))
		{
			string text = (cache[item] = item.Name.Translate());
			name = text;
		}
		Widgets.DrawHighlightIfMouseover(rect);
		Widgets.Label(rect, name);
	}

	protected override bool ItemMatchSearchString(Type item)
	{
		return true;
	}
}
