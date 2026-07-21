using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace CombatAI.Gui.Tabs;

public class TabHolder
{
	private readonly List<TabRecord> tabsRecord;

	private readonly bool useSidebar = true;

	public ITabContent curTab;

	private int curTabIndex;

	private Vector2 scrollPosition = Vector2.zero;

	private Rect tabBarRect;

	public List<ITabContent> tabs;

	public TabHolder(List<ITabContent> tabs, bool useSidebar = false)
	{
		this.useSidebar = useSidebar;
		this.tabs = tabs;
		if (tabs.Any((ITabContent i) => i.Selected))
		{
			curTab = tabs.First((ITabContent i) => i.Selected);
			curTab.Selected = true;
		}
		else
		{
			curTab = tabs[0];
			curTab.Selected = true;
		}
		tabsRecord = new List<TabRecord>();
		MakeRecords();
	}

	public void DoContent(Rect inRect)
	{
		bool selectedFound = false;
		int counter = 0;
		foreach (ITabContent tab in tabs)
		{
			if (tab.Selected && tab.ShouldShow)
			{
				selectedFound = true;
				curTabIndex = counter;
				continue;
			}
			if ((tab.Selected && selectedFound) || !tab.ShouldShow)
			{
				tab.Selected = false;
			}
			counter++;
		}
		if (!selectedFound)
		{
			curTabIndex = 0;
			tabs[0].Selected = true;
		}
		GUIUtility.ExecuteSafeGUIAction(delegate
		{
			curTab = tabs[curTabIndex];
			if (useSidebar)
			{
				GUIFont.Anchor = TextAnchor.UpperLeft;
				Rect tabsRect = inRect.LeftPartPixels(50f);
				Rect contentRect = new Rect(inRect);
				contentRect.xMin += 60f;
				GUIUtility.ExecuteSafeGUIAction(delegate
				{
					DoSidebar_newtemp(tabsRect);
				});
				GUIUtility.ExecuteSafeGUIAction(delegate
				{
					GUIFont.Font = GUIFontSize.Small;
					GUIFont.CurFontStyle.fontStyle = FontStyle.Bold;
					GUIFont.Anchor = TextAnchor.MiddleLeft;
					float num = "RocketEngine.Gui".GetTextHeight(inRect.width) + 3f;
					Rect rect = contentRect.TopPartPixels(num);
					Widgets.Label(rect, "RocketEngine.Gui");
					rect.xMin += 90f;
					rect.xMax -= 45f;
					GUIFont.CurFontStyle.fontStyle = FontStyle.Normal;
					GUIFont.Font = GUIFontSize.Tiny;
					contentRect.yMin += num + 5f;
					Widgets.DrawBoxSolid(contentRect.TopPartPixels(1f), Color.grey);
					contentRect.yMin += 5f;
				});
				GUIUtility.ExecuteSafeGUIAction(delegate
				{
					GUIFont.Font = GUIFontSize.Smaller;
					GUIFont.CurFontStyle.fontStyle = FontStyle.Normal;
					GUIFont.Anchor = TextAnchor.MiddleLeft;
					Widgets.Label(contentRect.TopPartPixels(25f), curTab.Label);
				});
				contentRect.yMin += 30f;
				GUIUtility.ExecuteSafeGUIAction(delegate
				{
					GUIFont.Anchor = TextAnchor.UpperLeft;
					curTab.DoContent(contentRect);
				});
				return;
			}
			throw new InvalidOperationException("RocketEngine.Gui: this is an outdated API!");
		});
	}

	public void AddTab(ITabContent newTab)
	{
		tabs.Add(newTab);
		tabsRecord.Add(new TabRecord(newTab.Label, delegate
		{
			curTabIndex = tabs.Count;
		}, selected: false));
	}

	public void RemoveTab(ITabContent tab)
	{
		if (tab.Selected)
		{
			tab.Selected = false;
			tabs.RemoveAll((ITabContent t) => t == tab);
			curTabIndex = 0;
			tabs.First().Selected = true;
			return;
		}
		tabs.RemoveAll((ITabContent t) => t == tab);
		for (int i = 0; i < tabs.Count; i++)
		{
			if (tabs[i].Selected)
			{
				curTabIndex = i;
			}
		}
	}

	private void MakeRecords()
	{
		tabsRecord.Clear();
		int counter = 0;
		foreach (ITabContent tab in tabs)
		{
			ITabContent localTab = tab;
			int localCounter = counter;
			tabsRecord.Add(new TabRecord(tab.Label, delegate
			{
				tab.Selected = true;
				curTabIndex = localCounter;
				curTab.Selected = false;
				curTab = localTab;
			}, tab.Selected));
			counter++;
		}
	}

	private void DoSidebar_newtemp(Rect inRect)
	{
		int active = tabs.Count((ITabContent t) => t.ShouldShow);
		tabBarRect = new Rect(inRect);
		tabBarRect.width -= 2f;
		tabBarRect.height = 40 * active + 10 + (active - 1) * 5;
		Widgets.DrawMenuSection(inRect);
		Widgets.BeginScrollView(inRect, ref scrollPosition, tabBarRect.AtZero());
		Rect rect = new Rect(5f, 5f, 40f, 40f);
		int counter = 0;
		foreach (ITabContent tab in tabs)
		{
			if (!tab.ShouldShow)
			{
				counter++;
				continue;
			}
			if (tab.Selected)
			{
				Widgets.DrawWindowBackgroundTutor(rect);
			}
			Widgets.DrawHighlightIfMouseover(rect);
			Widgets.DrawTextureFitted(rect, tab.Icon, 0.85f);
			TooltipHandler.TipRegion(rect, tab.Label);
			ITabContent localTab = tab;
			int localCounter = counter;
			if (!tab.Selected && Widgets.ButtonInvisible(rect))
			{
				localTab.Selected = true;
				curTab.Selected = false;
				curTab = localTab;
				curTabIndex = localCounter;
			}
			rect.y += rect.height + 5f;
			counter++;
		}
		Widgets.EndScrollView();
	}

	private void DoSidebar(Rect rect)
	{
		tabBarRect = rect;
		tabBarRect.width -= 2f;
		tabBarRect.height = 30 * tabs.Count((ITabContent t) => t.ShouldShow);
		Widgets.DrawMenuSection(rect);
		Widgets.BeginScrollView(rect, ref scrollPosition, tabBarRect);
		GUIFont.Anchor = TextAnchor.MiddleLeft;
		GUIFont.Font = GUIFontSize.Tiny;
		Rect curRect = new Rect(rect.xMin + 5f, rect.yMin + 5f, 160f, 30f);
		int counter = 0;
		foreach (ITabContent tab in tabs)
		{
			if (!tab.ShouldShow)
			{
				counter++;
				continue;
			}
			if (tab.Selected)
			{
				Widgets.DrawWindowBackgroundTutor(curRect);
			}
			Widgets.DrawHighlightIfMouseover(curRect);
			Rect textRect = new Rect(curRect);
			textRect.xMin += 10f;
			Widgets.Label(textRect, tab.Label);
			ITabContent localTab = tab;
			int localCounter = counter;
			if (!tab.Selected && Widgets.ButtonInvisible(curRect))
			{
				localTab.Selected = true;
				curTab.Selected = false;
				curTab = localTab;
				curTabIndex = localCounter;
			}
			curRect.y += 30f;
			counter++;
		}
		Widgets.EndScrollView();
	}
}
