using HarmonyLib;
using UnityEngine;
using Verse;

namespace CombatAI.Gui;

public static class Patcher
{
	[HarmonyPatch(typeof(Text))]
	private static class Text_Anchor_Setter_Patch
	{
		[HarmonyPrefix]
		[HarmonyPatch(/*Could not decode attribute arguments.*/)]
		public static bool Getter(ref TextAnchor __result)
		{
			if (GUIFont.UseCustomFonts)
			{
				__result = GUIFont.Anchor;
				return false;
			}
			return true;
		}

		[HarmonyPrefix]
		[HarmonyPatch(/*Could not decode attribute arguments.*/)]
		public static bool Setter(TextAnchor value)
		{
			if (GUIFont.UseCustomFonts)
			{
				GUIFont.Anchor = value;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Text))]
	private static class Text_WordWrap_Patch
	{
		[HarmonyPrefix]
		[HarmonyPatch(/*Could not decode attribute arguments.*/)]
		public static bool Getter(ref bool __result)
		{
			if (GUIFont.UseCustomFonts)
			{
				__result = GUIFont.WordWrap;
				return false;
			}
			return true;
		}

		[HarmonyPrefix]
		[HarmonyPatch(/*Could not decode attribute arguments.*/)]
		public static bool Setter(bool value)
		{
			if (GUIFont.UseCustomFonts)
			{
				GUIFont.WordWrap = value;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Text))]
	private static class Text_Font_Patch
	{
		[HarmonyPrefix]
		[HarmonyPatch(/*Could not decode attribute arguments.*/)]
		public static bool Getter(ref GameFont __result)
		{
			if (GUIFont.UseCustomFonts)
			{
				switch (GUIFont.Font)
				{
				case GUIFontSize.Tiny:
				case GUIFontSize.Smaller:
					__result = GameFont.Tiny;
					break;
				case GUIFontSize.Small:
					__result = GameFont.Small;
					break;
				case GUIFontSize.Medium:
					__result = GameFont.Medium;
					break;
				}
				return false;
			}
			return true;
		}

		[HarmonyPrefix]
		[HarmonyPatch(/*Could not decode attribute arguments.*/)]
		public static bool Setter(ref GameFont value)
		{
			if (GUIFont.UseCustomFonts)
			{
				switch (value)
				{
				case GameFont.Tiny:
					GUIFont.Font = GUIFontSize.Tiny;
					break;
				case GameFont.Small:
					GUIFont.Font = GUIFontSize.Small;
					break;
				case GameFont.Medium:
					GUIFont.Font = GUIFontSize.Medium;
					break;
				}
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch]
	private static class Text_CurFontStyle_Patch
	{
		[HarmonyPatch(/*Could not decode attribute arguments.*/)]
		public static bool Prefix(ref GUIStyle __result)
		{
			if (GUIFont.UseCustomFonts)
			{
				__result = GUIFont.CurFontStyle;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch]
	private static class Text_CurTextAreaReadOnlyStyle_Patch
	{
		[HarmonyPatch(/*Could not decode attribute arguments.*/)]
		public static bool Prefix(ref GUIStyle __result)
		{
			if (GUIFont.UseCustomFonts)
			{
				__result = GUIFont.CurTextAreaReadOnlyStyle;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch]
	private static class Text_CurTextAreaStyle_Patch
	{
		[HarmonyPatch(/*Could not decode attribute arguments.*/)]
		public static bool Prefix(ref GUIStyle __result)
		{
			if (GUIFont.UseCustomFonts)
			{
				__result = GUIFont.CurTextAreaReadOnlyStyle;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch]
	private static class Text_CurTextFieldStyle_Patch
	{
		[HarmonyPatch(/*Could not decode attribute arguments.*/)]
		public static bool Prefix(ref GUIStyle __result)
		{
			if (GUIFont.UseCustomFonts)
			{
				__result = GUIFont.CurTextFieldStyle;
				return false;
			}
			return true;
		}
	}

	public static void PatchAll(Harmony harmony)
	{
	}
}
