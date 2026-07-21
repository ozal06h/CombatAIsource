using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace CombatAI.Gui;

public class Grapher
{
	public struct GraphPoint(float t, float y, Color color)
	{
		public float t = t;

		public float y = y;

		public Color color = color;
	}

	public const int GraphMaxPointsNum = 1500;

	public const int Scales = 4;

	private readonly Listing_Collapsible collapsible = new Listing_Collapsible(expanded: false, scrollViewOnOverflow: false);

	private readonly List<Action<Rect>> header;

	private readonly GraphPointCollection points = new GraphPointCollection();

	private readonly List<GraphPoint> pointsQueue = new List<GraphPoint>();

	public string description = string.Empty;

	private bool mouseIsOver;

	private GraphPoint mouseIsOverPoint = new GraphPoint(0f, 0f, Color.white);

	public string title = string.Empty;

	private IEnumerable<GraphPoint> Range => points.Points;

	private float RangeT => points.RangeT;

	private float RangeY => points.RangeY;

	public float MinY => points.MinY;

	public float MaxY => points.MaxY;

	public float MinT => points.MinT;

	public float MaxT => points.MaxT;

	public float TimeWindowSize
	{
		get
		{
			return points.TargetTimeWindowSize;
		}
		set
		{
			points.TargetTimeWindowSize = value;
		}
	}

	public Listing_Collapsible.Group_Collapsible Group
	{
		get
		{
			return collapsible.Group;
		}
		set
		{
			collapsible.Group = value;
		}
	}

	public float this[float t]
	{
		set
		{
			Add(t, value);
		}
	}

	public Grapher(string title, string description = null)
	{
		this.title = title;
		this.description = description ?? string.Empty;
		header = new List<Action<Rect>>
		{
			delegate(Rect rect)
			{
				GUIFont.Font = GUIFontSize.Tiny;
				GUIFont.Anchor = TextAnchor.MiddleLeft;
				rect.xMin += 25f;
				Widgets.Label(rect, $"Min T:<color=cyan>{Math.Round(MinT, 4)}</color>");
			},
			delegate(Rect rect)
			{
				if (mouseIsOver)
				{
					GUIFont.Font = GUIFontSize.Tiny;
					GUIFont.Anchor = TextAnchor.MiddleCenter;
					Widgets.Label(rect, $"Current:(<color=cyan>{Math.Round(mouseIsOverPoint.t, 4)}</color>,<color=cyan>{Math.Round(mouseIsOverPoint.y, 4)}</color>)");
				}
			},
			delegate(Rect rect)
			{
				GUIFont.Font = GUIFontSize.Tiny;
				GUIFont.Anchor = TextAnchor.MiddleRight;
				Widgets.Label(rect, $"Max T:<color=cyan>{Math.Round(MinT + RangeT, 4)}</color>");
			}
		};
	}

	public void Add(float t, float y)
	{
		Add(t, y, Color.cyan);
	}

	public void Add(float t, float y, Color color)
	{
		GraphPoint point = new GraphPoint
		{
			t = t,
			y = y,
			color = color
		};
		pointsQueue.Add(point);
	}

	public void Dirty()
	{
		points.Rebuild();
	}

	public void Plot(ref Rect inRect)
	{
		if (pointsQueue.Count > 0 && collapsible.Expanded)
		{
			foreach (GraphPoint point in pointsQueue)
			{
				points.Add(point);
			}
			points.Rebuild();
			pointsQueue.Clear();
		}
		collapsible.Begin(inRect, title);
		if (points.Ready && points.Count > 24)
		{
			GUI.color = Color.white;
			collapsible.Columns(15f, header);
			collapsible.Line(1f);
			collapsible.Lambda(100f, Draw);
			if (!description.NullOrEmpty())
			{
				collapsible.Line(1f);
				collapsible.Label(description);
			}
		}
		collapsible.End(ref inRect);
	}

	private void Draw(Rect rect)
	{
		Widgets.DrawBoxSolid(rect, Color.black);
		if (!points.Ready)
		{
			GUIFont.Font = GUIFontSize.Small;
			GUIFont.Anchor = TextAnchor.MiddleCenter;
			Widgets.Label(rect, "Preparing");
			return;
		}
		GUI.color = Color.white;
		GUIFont.Font = GUIFontSize.Tiny;
		GUIFont.Anchor = TextAnchor.MiddleLeft;
		rect = rect.ContractedBy(5f);
		float width = rect.width;
		float height = rect.height;
		Rect textRect = new Rect(Vector2.zero, GUIFont.CalcSize("0.00000"));
		float textOffset = textRect.width + 5f;
		float x0 = rect.xMin;
		float x1 = rect.xMax;
		for (int i = 0; i <= 5; i++)
		{
			float y = height * (float)i / 5f;
			textRect.x = x0;
			textRect.y = rect.yMax - y - textRect.height / 2f;
			Widgets.DrawLine(new Vector2(x0 + 2f + textOffset, rect.yMax - y), new Vector2(x1 - 2f, rect.yMax - y), Color.gray, 1f);
			Widgets.Label(textRect, $"{Math.Round(MinY + RangeY * ((float)i / 5f), 3)}");
		}
		width -= textOffset;
		rect.xMin += textOffset;
		mouseIsOver = false;
		Vector2 v0 = default(Vector2);
		Vector2 v1 = default(Vector2);
		v0.x = rect.xMin;
		v0.y = rect.yMax - (points.First.y - MinY) / RangeY * height;
		Rect hoverRect = new Rect(v0.x, rect.y + 2f, 0f, rect.height - 2f);
		foreach (GraphPoint p in Range)
		{
			v1.x = rect.xMin + (p.t - MinT) / RangeT * width;
			v1.y = rect.yMax - (p.y - MinY) / RangeY * height;
			hoverRect.xMin = v0.x;
			hoverRect.xMax = v1.x;
			Widgets.DrawLine(v0, v1, p.color, 1f);
			if (Mouse.IsOver(hoverRect))
			{
				Widgets.DrawBoxSolid(hoverRect.RightPartPixels(1f), Color.gray);
				mouseIsOverPoint = p;
				mouseIsOver = true;
			}
			v0 = v1;
		}
	}
}
