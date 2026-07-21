using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace CombatAI.Patches;

public static class TargetHighlighter_Patch
{
	[HarmonyPatch(typeof(TargetHighlighter), "Highlight")]
	private static class TargetHighlighter_Highlight
	{
		public static bool Prefix(GlobalTargetInfo target)
		{
			if (Finder.Settings.FogOfWar_Enabled && target.IsValid && target.IsMapTarget && target.Map != null)
			{
				Map map = target.Map;
				bool? obj;
				if (map == null)
				{
					obj = null;
				}
				else
				{
					MapComponent_FogGrid comp_Fast = map.GetComp_Fast<MapComponent_FogGrid>();
					obj = ((comp_Fast != null) ? new bool?(!comp_Fast.IsFogged(target.Cell)) : ((bool?)null));
				}
				return obj ?? true;
			}
			return true;
		}
	}
}
