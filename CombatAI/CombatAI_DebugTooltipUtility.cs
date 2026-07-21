using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace CombatAI;

public class CombatAI_DebugTooltipUtility
{
	[CombatAI_DebugTooltip(CombatAI_DebugTooltipType.Map, KeyCode.None)]
	public static string CellPositionTip(Map map, IntVec3 cell)
	{
		return $"Cell: ({cell.x}, {cell.z})";
	}

	[CombatAI_DebugTooltip(CombatAI_DebugTooltipType.World, KeyCode.None)]
	public static string TileIndexTip(World world, int tile)
	{
		return $"Tile index:\t\t{tile}";
	}

	[CombatAI_DebugTooltip(CombatAI_DebugTooltipType.Map, KeyCode.None)]
	public static string CellTemp(Map map, IntVec3 cell)
	{
		return $"Temp: {GenTemperature.TryGetTemperature(cell, map)}";
	}
}
