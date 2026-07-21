using System;
using System.Diagnostics;
using CombatAI.Gui;
using UnityEngine;
using Verse;

namespace CombatAI;

public class Window_Exception : Window
{
	private readonly Listing_Collapsible collapsible;

	private readonly Exception exception;

	private readonly string report;

	private readonly StackTrace trace;

	public override Vector2 InitialSize => new Vector2
	{
		x = Mathf.RoundToInt(Maths.Max((float)UI.screenWidth * 0.45f, 500f)),
		y = Mathf.RoundToInt(Maths.Max((float)UI.screenHeight * 0.45f, 400f))
	};

	public Window_Exception(Exception exception, StackTrace trace, string report)
	{
		drawShadow = true;
		forcePause = true;
		layer = WindowLayer.Super;
		draggable = false;
		collapsible = new Listing_Collapsible();
		this.exception = exception;
		this.trace = trace;
		this.report = (report.NullOrEmpty() ? exception.Message : report);
	}

	public override void DoWindowContents(Rect inRect)
	{
		Rect bot = inRect.BottomPartPixels(60f);
		Rect top = inRect.TopPartPixels(inRect.height - 60f);
		collapsible.Expanded = true;
		collapsible.Begin(top, "IMPORTANT: CAI-5000 Has encountered an <color=red>Error</color>");
		try
		{
			collapsible.Label($"Error type:<color=yellow>\t{typeof(Exception)}</color>");
			collapsible.Label(report ?? "");
			collapsible.Line(1f);
			collapsible.Label("Trace:", null, invert: false, hightlightIfMouseOver: true, GUIFontSize.Tiny, FontStyle.Bold);
			for (int i = 1; i < trace.FrameCount; i++)
			{
				StackFrame frame = trace.GetFrame(i);
				if (typeof(Root).IsAssignableFrom(frame.GetMethod().GetType()))
				{
					break;
				}
				collapsible.Gap(2f);
				collapsible.Label($"<color=red>{$"{i,2}"}.strace</color>: {frame.GetMethod().DeclaringType}/{frame.GetMethod().ReflectedType}:{frame.GetMethod().Name}", null, invert: false, hightlightIfMouseOver: true, GUIFontSize.Smaller);
				Type t = frame.GetMethod().GetType();
				collapsible.Label($"<color=red>{$"{i,2}"}.source.2</color>: assembly ({t.Assembly})");
			}
			collapsible.Line(1f);
			collapsible.Gap();
		}
		catch (Exception ex)
		{
			Log.Error(ex.ToString());
		}
		collapsible.End(ref top);
		Widgets.TextArea(bot.TopPartPixels(40f), "Please report this to CAI-5000 discord https://discord.gg/ftCjYB7jDe or on github https://github.com/kbatbouta/CAI-5000/issues/new", readOnly: true);
		CombatAI.Gui.GUIUtility.ExecuteSafeGUIAction(delegate
		{
			if (Widgets.ButtonText(bot.BottomPartPixels(20f).LeftHalf(), "Close"))
			{
				Close();
			}
			GUI.color = Color.red;
			if (Widgets.ButtonText(bot.BottomPartPixels(20f).RightHalf(), "Disable Pop-ups and Close"))
			{
				ExceptionUtility.enabled = false;
				Close();
			}
		});
	}
}
