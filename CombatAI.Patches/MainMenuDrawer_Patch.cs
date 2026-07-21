using System;
using System.Reflection;
using CombatAI.Gui;
using HarmonyLib;
using RimWorld;
using Verse;

namespace CombatAI.Patches;

public static class MainMenuDrawer_Patch
{
	private static class MainMenuDrawer_Init_Patch
	{
		public static void Postfix()
		{
			if (!quickSetupInited && !Finder.Settings.FinishedQuickSetup && !Find.WindowStack.IsOpen<Window_QuickSetup>())
			{
				quickSetupInited = true;
				Find.WindowStack.Add(new Window_QuickSetup());
			}
		}
	}

	private static class MainMenuDrawer_DoMainMenuControls_Patch
	{
		public static bool Prefix()
		{
			if (quickSetupInited && Find.WindowStack.IsOpen<Window_QuickSetup>())
			{
				return false;
			}
			return true;
		}
	}

	private static bool quickSetupInited;

	public static void Patch()
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Expected O, but got Unknown
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Expected O, but got Unknown
		Finder.Harmony.Patch((MethodBase)AccessTools.Method(typeof(MainMenuDrawer), "Init", (Type[])null, (Type[])null), (HarmonyMethod)null, new HarmonyMethod(AccessTools.Method(typeof(MainMenuDrawer_Init_Patch), "Postfix", (Type[])null, (Type[])null)), (HarmonyMethod)null, (HarmonyMethod)null);
		Finder.Harmony.Patch((MethodBase)AccessTools.Method(typeof(MainMenuDrawer), "DoMainMenuControls", (Type[])null, (Type[])null), new HarmonyMethod(AccessTools.Method(typeof(MainMenuDrawer_DoMainMenuControls_Patch), "Prefix", (Type[])null, (Type[])null)), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
	}
}
