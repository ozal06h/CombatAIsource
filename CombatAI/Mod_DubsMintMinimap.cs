using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace CombatAI;

[LoadIf("dubwise.dubsmintminimap")]
public class Mod_DubsMintMinimap
{
	public static bool active;

	[Unsaved(false)]
	private static MapComponent_FogGrid fogGrid;

	[LoadNamed("DubsMintMinimap.MainTabWindow_MiniMap:Fogged", LoadableType.Method, new Type[] { typeof(Thing) })]
	public static MethodInfo Fogged;

	[LoadNamed("DubsMintMinimap.MainTabWindow_MiniMap:DrawAllPawns", LoadableType.Method, null)]
	public static MethodInfo DrawAllPawns;

	[RunIf(true)]
	private static void OnActive()
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Expected O, but got Unknown
		//IL_0047: Expected O, but got Unknown
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Expected O, but got Unknown
		Finder.Harmony.Patch((MethodBase)DrawAllPawns, new HarmonyMethod(AccessTools.Method(typeof(Mod_DubsMintMinimap), "PreDrawAllPawns", (Type[])null, (Type[])null)), new HarmonyMethod(AccessTools.Method(typeof(Mod_DubsMintMinimap), "PostDrawAllPawns", (Type[])null, (Type[])null)), (HarmonyMethod)null, (HarmonyMethod)null);
		Finder.Harmony.Patch((MethodBase)Fogged, new HarmonyMethod(AccessTools.Method(typeof(Mod_DubsMintMinimap), "IsFogged", (Type[])null, (Type[])null)), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
	}

	private static void PreDrawAllPawns()
	{
		if (Finder.Settings.FogOfWar_Enabled)
		{
			fogGrid = Find.CurrentMap?.GetComp_Fast<MapComponent_FogGrid>() ?? null;
		}
	}

	private static void PostDrawAllPawns()
	{
		fogGrid = null;
	}

	private static bool IsFogged(Thing thing, ref bool __result)
	{
		if (fogGrid != null && fogGrid.IsFogged(thing.Position))
		{
			__result = true;
			return false;
		}
		return true;
	}
}
