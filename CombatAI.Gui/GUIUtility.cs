using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace CombatAI.Gui;

public static class GUIUtility
{
	[StructLayout(LayoutKind.Auto)]
	private struct GUIState
	{
		public GameFont font;

		public FontStyle curStyle;

		public FontStyle curTextAreaReadOnlyStyle;

		public FontStyle curTextAreaStyle;

		public FontStyle curTextFieldStyle;

		public TextAnchor anchor;

		public Color color;

		public Color contentColor;

		public Color backgroundColor;

		public bool wordWrap;

		public bool useCustomFonts;
	}

	private static bool _scrolling;

	private static readonly Color _altGray = new Color(0.2f, 0.2f, 0.2f);

	private static float[] _heights = new float[5000];

	private static readonly Dictionary<string, Vector2> _scrollPositions = new Dictionary<string, Vector2>();

	private const int MAX_CACHE_SIZE = 2000;

	private static readonly Dictionary<System.Tuple<string, GUIFontSize, System.Tuple<float, float>, System.Tuple<int, int, int, int>, System.Tuple<FontStyle, FontStyle, FontStyle, FontStyle>>, float> textHeightCache = new Dictionary<System.Tuple<string, GUIFontSize, System.Tuple<float, float>, System.Tuple<int, int, int, int>, System.Tuple<FontStyle, FontStyle, FontStyle, FontStyle>>, float>(512);

	private static readonly Dictionary<System.Tuple<string, GUIFontSize, System.Tuple<float, float>, System.Tuple<int, int, int, int>, System.Tuple<FontStyle, FontStyle, FontStyle, FontStyle>>, float> textWidthCache = new Dictionary<System.Tuple<string, GUIFontSize, System.Tuple<float, float>, System.Tuple<int, int, int, int>, System.Tuple<FontStyle, FontStyle, FontStyle, FontStyle>>, float>(512);

	private static readonly List<GUIState> stack = new List<GUIState>();

	public static Exception ExecuteSafeGUIAction(Action function, Action fallbackAction = null, bool catchExceptions = false)
	{
		StashGUIState();
		Exception exception = null;
		try
		{
			function();
		}
		catch (Exception ex)
		{
			Log.Error($"RocketEngine.Gui:UI error in ExecuteSafeGUIAction {ex}");
			exception = ex;
		}
		finally
		{
			RestoreGUIState();
		}
		if (exception != null && !catchExceptions)
		{
			if (fallbackAction != null)
			{
				exception = ExecuteSafeGUIAction(fallbackAction);
			}
			if (exception != null)
			{
				throw exception;
			}
		}
		return exception;
	}

	public static void ScrollView<T>(Rect rect, ref Vector2 scrollPosition, IEnumerable<T> elements, Func<T, float> heightLambda, Action<Rect, T> elementLambda, Func<T, IComparable> orderByLambda = null, bool drawBackground = true, bool showScrollbars = true, bool catchExceptions = false, bool drawMouseOverHighlights = true)
	{
		bool prevScrolling = _scrolling;
		_scrolling = true;
		StashGUIState();
		Exception exception = null;
		try
		{
			if (prevScrolling)
			{
				throw new InvalidOperationException("Nested scroll views aren't allowed.");
			}
			if (drawBackground)
			{
				Widgets.DrawMenuSection(rect);
				rect = rect.ContractedBy(2f);
			}
			Rect contentRect = new Rect(0f, 0f, showScrollbars ? (rect.width - 23f) : rect.width, 0f);
			IEnumerable<T> enumerable2;
			if (orderByLambda != null)
			{
				IEnumerable<T> enumerable = elements.OrderBy(orderByLambda);
				enumerable2 = enumerable;
			}
			else
			{
				enumerable2 = elements;
			}
			IEnumerable<T> elementsInt = enumerable2;
			if (_heights.Length < elementsInt.Count())
			{
				_heights = new float[elementsInt.Count() * 2];
			}
			float w = (showScrollbars ? (rect.width - 16f) : rect.width);
			int j = 0;
			int k = 0;
			bool inView = true;
			foreach (T element in elementsInt)
			{
				float h = heightLambda(element);
				_heights[j++] = h;
				contentRect.height += Maths.Max(h, 0f);
			}
			j = 0;
			Widgets.BeginScrollView(rect, ref scrollPosition, contentRect, showScrollbars);
			Rect currentRect = new Rect(1f, 0f, w, 0f);
			foreach (T element2 in elementsInt)
			{
				if (_heights[j] <= 0f)
				{
					j++;
					continue;
				}
				currentRect.height = _heights[j];
				if (scrollPosition.y - 50f > currentRect.yMax || scrollPosition.y + 50f + rect.height < currentRect.yMin)
				{
					inView = false;
				}
				if (inView)
				{
					if (drawBackground && k % 2 == 0)
					{
						Widgets.DrawBoxSolid(currentRect, _altGray);
					}
					if (drawMouseOverHighlights)
					{
						Widgets.DrawHighlightIfMouseover(currentRect);
					}
					GUIFont.Anchor = TextAnchor.MiddleLeft;
					GUIFont.Font = GUIFontSize.Tiny;
					elementLambda(currentRect, element2);
				}
				currentRect.y += _heights[j];
				k++;
				j++;
				inView = true;
			}
		}
		catch (Exception ex)
		{
			Log.Error($"RocketEngine.Gui:UI error in ScrollView {ex}");
			exception = ex;
		}
		finally
		{
			_scrolling = prevScrolling;
			RestoreGUIState();
			Widgets.EndScrollView();
		}
		if (exception != null && !catchExceptions)
		{
			throw exception;
		}
	}

	public static void ScrollView<T>(Rect rect, string id, IEnumerable<T> elements, Func<T, float> heightLambda, Action<Rect, T> elementLambda, Func<T, IComparable> orderByLambda = null, bool drawBackground = true, bool showScrollbars = true, bool catchExceptions = false, bool drawMouseOverHighlights = true)
	{
		if (!_scrollPositions.TryGetValue(id, out var scrollPosition))
		{
			scrollPosition = Vector2.zero;
		}
		Exception exception = null;
		try
		{
			ScrollView(rect, ref scrollPosition, elements, heightLambda, elementLambda, orderByLambda, drawBackground, showScrollbars, catchExceptions, drawMouseOverHighlights);
		}
		catch (Exception ex)
		{
			exception = ex;
		}
		finally
		{
			_scrollPositions[id] = scrollPosition;
		}
		if (exception != null && !catchExceptions)
		{
			throw exception;
		}
	}

	public static void GridView<T>(Rect rect, int columns, List<T> elements, Action<Rect, T> cellLambda, bool drawBackground = true, bool drawVerticalDivider = false)
	{
		if (drawBackground)
		{
			Widgets.DrawMenuSection(rect);
		}
		rect = rect.ContractedBy(1f);
		int rows = (int)Math.Ceiling((decimal)elements.Count / (decimal)columns);
		float columnStep = rect.width / (float)columns;
		float rowStep = rect.height / (float)rows;
		Rect curRect = new Rect(0f, 0f, columnStep, rowStep);
		int k = 0;
		for (int i = 0; i < columns; i++)
		{
			if (k >= elements.Count)
			{
				break;
			}
			curRect.x = (float)i * columnStep + rect.x;
			for (int j = 0; j < rows; j++)
			{
				if (k >= elements.Count)
				{
					break;
				}
				curRect.y = (float)j * rowStep + rect.y;
				cellLambda(curRect, elements[k++]);
			}
		}
	}

	public static void DropDownMenu<T>(Func<T, string> labelLambda, Action<T> selectedLambda, T[] options)
	{
		DropDownMenu(labelLambda, selectedLambda, options.AsEnumerable());
	}

	public static void DropDownMenu<T>(Func<T, string> labelLambda, Action<T> selectedLambda, IEnumerable<T> options)
	{
		bool useCustomFonts = GUIFont.UseCustomFonts;
		GUIFont.UseCustomFonts = false;
		GameFont font = Text.Font;
		try
		{
			Text.Font = GameFont.Small;
			FloatMenuUtility.MakeMenu(options, (T option) => labelLambda(option), (T option) => delegate
			{
				selectedLambda(option);
			});
		}
		finally
		{
			Text.Font = font;
			GUIFont.UseCustomFonts = useCustomFonts;
		}
	}

	public static void Row(Rect rect, List<Action<Rect>> contentLambdas, bool drawDivider = true, bool drawBackground = false)
	{
		if (drawBackground)
		{
			Widgets.DrawMenuSection(rect);
		}
		float step = rect.width / (float)contentLambdas.Count;
		Rect curRect = new Rect(rect.x - 5f, rect.y, step - 10f, rect.height);
		for (int i = 0; i < contentLambdas.Count; i++)
		{
			Action<Rect> lambda = contentLambdas[i];
			if (drawDivider && i + 1 < contentLambdas.Count)
			{
				Vector2 start = new Vector2(curRect.xMax + 5f, curRect.yMin + 1f);
				Vector2 end = new Vector2(curRect.xMax + 5f, curRect.yMax - 1f);
				Widgets.DrawLine(start, end, Color.white, 1f);
			}
			ExecuteSafeGUIAction(delegate
			{
				lambda(curRect);
				curRect.x += step;
			});
		}
	}

	public static void CheckBoxLabeled(Rect rect, string label, ref bool checkOn, bool disabled = false, bool monotone = false, float iconWidth = 20f, GUIFontSize font = GUIFontSize.Tiny, FontStyle fontStyle = FontStyle.Normal, bool placeCheckboxNearText = false, bool drawHighlightIfMouseover = true, Texture2D texChecked = null, Texture2D texUnchecked = null)
	{
		bool checkOnInt = checkOn;
		GUIFont.Font = font;
		GUIFont.Anchor = TextAnchor.MiddleLeft;
		GUIFont.CurFontStyle.fontStyle = fontStyle;
		if (placeCheckboxNearText)
		{
			rect.width = Maths.Min(rect.width, GUIFont.CalcSize(label).x + 24f + 10f);
		}
		Widgets.Label(rect, label);
		if (!disabled && Widgets.ButtonInvisible(rect))
		{
			checkOnInt = !checkOnInt;
			if (checkOnInt)
			{
				SoundDefOf.Checkbox_TurnedOn.PlayOneShotOnCamera();
			}
			else
			{
				SoundDefOf.Checkbox_TurnedOff.PlayOneShotOnCamera();
			}
		}
		Rect iconRect = new Rect(0f, 0f, iconWidth, iconWidth);
		iconRect.center = rect.RightPartPixels(iconWidth).center;
		Color color = GUI.color;
		if (disabled || monotone)
		{
			GUI.color = Widgets.InactiveColor;
		}
		Texture image = ((!checkOnInt) ? ((texUnchecked != null) ? texUnchecked : Widgets.CheckboxOffTex) : ((texChecked != null) ? texChecked : Widgets.CheckboxOnTex));
		GUI.DrawTexture(iconRect, image);
		if (disabled || monotone)
		{
			GUI.color = color;
		}
		if (drawHighlightIfMouseover)
		{
			Widgets.DrawHighlightIfMouseover(rect);
		}
		checkOn = checkOnInt;
	}

	public static void ColorBoxDescription(Rect rect, Color color, string description)
	{
		Rect textRect = new Rect(rect.x + 30f, rect.y, rect.width - 30f, rect.height);
		Rect boxRect = new Rect(0f, 0f, 10f, 10f);
		boxRect.center = new Vector2(rect.xMin + 15f, rect.yMin + rect.height / 2f);
		ExecuteSafeGUIAction(delegate
		{
			GUIFont.Anchor = TextAnchor.MiddleLeft;
			GUIFont.Font = GUIFontSize.Tiny;
			GUIFont.CurFontStyle.fontStyle = FontStyle.Normal;
			Widgets.DrawBoxSolid(boxRect, color);
			Widgets.Label(textRect, description);
		});
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void Cleanup()
	{
		if (textHeightCache.Count > 2000)
		{
			textHeightCache.Clear();
		}
	}

	public static string Fit(this string text, Rect rect)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		Cleanup();
		float width = CalcTextWidth(text);
		if (rect.width >= width)
		{
			return text;
		}
		return text.Substring(0, Mathf.FloorToInt(Mathf.Clamp((float)text.Length * rect.width / width - 3f, 1f, text.Length))) + "...";
	}

	public static float GetTextHeight(this string text, Rect rect)
	{
		if (text == null)
		{
			return 0f;
		}
		return CalcTextHeight(text, rect.width);
	}

	public static float GetTextHeight(this string text, float width)
	{
		if (text == null)
		{
			return 0f;
		}
		return CalcTextHeight(text, width);
	}

	public static float GetTextHeight(this TaggedString text, float width)
	{
		if ((string)text == null)
		{
			return 0f;
		}
		return CalcTextHeight(text, width);
	}

	public static float CalcTextHeight(string text, float width)
	{
		Cleanup();
		System.Tuple<string, GUIFontSize, System.Tuple<float, float>, System.Tuple<int, int, int, int>, System.Tuple<FontStyle, FontStyle, FontStyle, FontStyle>> key = GetGUIState(text, width);
		if (textHeightCache.TryGetValue(key, out var height))
		{
			return height;
		}
		return textHeightCache[key] = Text.CalcHeight(text, width);
	}

	public static float CalcTextWidth(string text)
	{
		Cleanup();
		System.Tuple<string, GUIFontSize, System.Tuple<float, float>, System.Tuple<int, int, int, int>, System.Tuple<FontStyle, FontStyle, FontStyle, FontStyle>> key = GetGUIState(text, -1f);
		if (textWidthCache.TryGetValue(key, out var width))
		{
			return width;
		}
		return textWidthCache[key] = Text.CalcSize(text).x;
	}

	private static System.Tuple<string, GUIFontSize, System.Tuple<float, float>, System.Tuple<int, int, int, int>, System.Tuple<FontStyle, FontStyle, FontStyle, FontStyle>> GetGUIState(string text, float width)
	{
		return new System.Tuple<string, GUIFontSize, System.Tuple<float, float>, System.Tuple<int, int, int, int>, System.Tuple<FontStyle, FontStyle, FontStyle, FontStyle>>(text, GUIFont.Font, new System.Tuple<float, float>(width, Prefs.UIScale), new System.Tuple<int, int, int, int>(GUIFont.CurFontStyle.fontSize, Text.CurTextAreaReadOnlyStyle.fontSize, Text.CurTextAreaStyle.fontSize, Text.CurTextFieldStyle.fontSize), new System.Tuple<FontStyle, FontStyle, FontStyle, FontStyle>(GUIFont.CurFontStyle.fontStyle, Text.CurTextAreaReadOnlyStyle.fontStyle, Text.CurTextAreaStyle.fontStyle, Text.CurTextFieldStyle.fontStyle));
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void StashGUIState()
	{
		stack.Add(new GUIState
		{
			font = Text.Font,
			curStyle = Text.CurFontStyle.fontStyle,
			curTextAreaReadOnlyStyle = Text.CurTextAreaReadOnlyStyle.fontStyle,
			curTextAreaStyle = Text.CurTextAreaStyle.fontStyle,
			curTextFieldStyle = Text.CurTextFieldStyle.fontStyle,
			anchor = Text.Anchor,
			color = GUI.color,
			wordWrap = Text.WordWrap,
			contentColor = GUI.contentColor,
			backgroundColor = GUI.backgroundColor,
			useCustomFonts = GUIFont.UseCustomFonts
		});
		if (stack.Count == 1)
		{
			Text.Font = GameFont.Tiny;
			Text.Anchor = TextAnchor.UpperLeft;
			Text.WordWrap = true;
		}
		GUIFont.UseCustomFonts = true;
		if (stack.Count == 1)
		{
			GUIFont.Font = GUIFontSize.Tiny;
			GUIFont.CurFontStyle.fontStyle = FontStyle.Normal;
			GUIFont.Anchor = TextAnchor.UpperLeft;
			GUIFont.WordWrap = true;
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void RestoreGUIState()
	{
		GUIState config = stack.Last();
		stack.RemoveLast();
		Restore(config);
		GUIFont.RestorStyles();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void ClearGUIState()
	{
		if (stack.Count > 0)
		{
			Log.Warning("RocketEngine.Gui: GUI state should be clear at exit");
			Restore(stack[0]);
		}
		stack.Clear();
		GUIFont.RestorStyles();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void Restore(GUIState config)
	{
		GUIFont.UseCustomFonts = config.useCustomFonts;
		Text.Font = config.font;
		GUI.color = config.color;
		GUI.contentColor = config.contentColor;
		GUI.backgroundColor = config.backgroundColor;
		Text.WordWrap = config.wordWrap;
		Text.Anchor = config.anchor;
		Text.CurFontStyle.fontStyle = config.curStyle;
		Text.CurTextAreaReadOnlyStyle.fontStyle = config.curTextAreaReadOnlyStyle;
		Text.CurTextAreaStyle.fontStyle = config.curTextAreaStyle;
		Text.CurTextFieldStyle.fontStyle = config.curTextFieldStyle;
	}
}
