using System;
using System.Collections.Generic;
using System.Xml;
using UnityEngine;
using Verse;

namespace CombatAI.Gui;

[StaticConstructorOnStartup]
public class HyperTextDef : Def
{
	[Unsaved(false)]
	private readonly List<Action<Listing_Collapsible>> actions = new List<Action<Listing_Collapsible>>();

	public string contentString;

	public void DrawParts(Listing_Collapsible collapsible)
	{
		foreach (Action<Listing_Collapsible> part in actions)
		{
			part(collapsible);
		}
	}

	public void LoadDataFromXmlCustom(XmlNode xmlRoot)
	{
		try
		{
			if (!string.IsNullOrEmpty(contentString))
			{
				try
				{
					XmlDocument docField = new XmlDocument();
					docField.LoadXml("<root>" + contentString + "</root>");
					ParseXmlContent(docField.DocumentElement);
				}
				catch (Exception arg)
				{
					Log.Error($"HyperTextDef: failed to parse contentString for {defName}: {arg}");
				}
			}
			foreach (XmlNode node in xmlRoot.ChildNodes)
			{
				if (node.Name == "content")
				{
					ParseXmlContent(node);
				}
				else if (node.Name == "defName")
				{
					defName = node.InnerText;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Error(ex.ToString());
		}
	}

	private void ParseXmlContent(XmlNode xmlRoot)
	{
		foreach (XmlNode node in xmlRoot.ChildNodes)
		{
			if (node is XmlElement element)
			{
				if (element.Name == "p")
				{
					ParseTextXmlNode(element);
				}
				else if (element.Name == "img")
				{
					ParseMediaNode(element);
				}
				else if (element.Name == "gap")
				{
					ParseGapNode(element);
				}
			}
		}
	}

	private void ParseTextXmlNode(XmlElement element)
	{
		XmlAttribute fontSize = element.Attributes["fontSize"];
		if (fontSize == null || !Enum.TryParse<GUIFontSize>(fontSize.Value, ignoreCase: true, out var size))
		{
			size = GUIFontSize.Small;
		}
		XmlAttribute textAnchor = element.Attributes["textAnchor"];
		if (textAnchor == null || !Enum.TryParse<TextAnchor>(textAnchor.Value, ignoreCase: true, out var anchor))
		{
			anchor = TextAnchor.UpperLeft;
		}
		string text = element.InnerText.Replace('[', '<').Replace(']', '>');
		actions.Add(Action);
		void Action(Listing_Collapsible collapsible)
		{
			GUIUtility.ExecuteSafeGUIAction(delegate
			{
				GUIFont.Anchor = anchor;
				GUIFont.Font = size;
				collapsible.Lambda(text.GetTextHeight(collapsible.Rect.width + 20f) + 5f, delegate(Rect rect)
				{
					GUIFont.Anchor = anchor;
					GUIFont.Font = size;
					Widgets.Label(rect, text);
				});
			});
		}
	}

	private void ParseGapNode(XmlElement element)
	{
		XmlAttribute gapHeight = element.Attributes["height"];
		if (gapHeight == null || !int.TryParse(gapHeight.Value, out var height))
		{
			height = 1;
		}
		actions.Add(Action);
		void Action(Listing_Collapsible collapsible)
		{
			collapsible.Gap(height);
		}
	}

	private void ParseMediaNode(XmlElement element)
	{
		string path = element.Attributes["path"].Value;
		string heightStr = null;
		XmlAttribute imgHeight = element.Attributes["height"];
		if (imgHeight != null)
		{
			heightStr = imgHeight.Value;
		}
		int index = actions.Count;
		LongEventHandler.ExecuteWhenFinished(delegate
		{
			Texture2D texture = ContentFinder<Texture2D>.Get(path);
			int width = texture.width;
			if (heightStr == null || !int.TryParse(heightStr, out var height))
			{
				height = texture.height;
			}
			actions[index] = Action;
			void Action(Listing_Collapsible collapsible)
			{
				collapsible.Lambda(height, delegate(Rect rect)
				{
					Widgets.DrawTextureFitted(rect, texture, 1f);
				});
			}
		});
		actions.Add(null);
	}
}
