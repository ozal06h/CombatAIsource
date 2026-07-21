using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CombatAI.Compatibility;
using RimWorld;
using Verse;

namespace CombatAI;

public class WallGrid : MapComponent
{
	private readonly CellIndices cellIndices;

	private readonly float[] grid;

	private readonly float[] gridNoDoors;

	public float this[IntVec3 cell] => this[cellIndices.CellToIndex(cell)];

	public float this[int index] => grid[index];

	public WallGrid(Map map)
		: base(map)
	{
		cellIndices = map.cellIndices;
		grid = new float[cellIndices.NumGridCells];
		gridNoDoors = new float[cellIndices.NumGridCells];
	}

	public override void FinalizeInit()
	{
		base.FinalizeInit();
		try
		{
			List<Thing> all = map.listerThings.AllThings;
			for (int i = 0; i < all.Count; i++)
			{
				Thing t = all[i];
				if (t != null && t.Spawned)
				{
					RecalculateCell(t.Position, t);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Error($"WallGrid: FinalizeInit failed to populate grid: {arg}");
		}
	}

	public override void MapComponentUpdate()
	{
		base.MapComponentUpdate();
		if (Find.TickManager == null || Find.TickManager.TicksGame % 30 != 0)
		{
			return;
		}
		try
		{
			List<Thing> all = map.listerThings.AllThings;
			for (int i = 0; i < all.Count; i++)
			{
				if (all[i] is Building_Door { Spawned: not false, Destroyed: false } door)
				{
					RecalculateCell(door.Position, door);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public FillCategory GetFillCategory(IntVec3 cell)
	{
		return GetFillCategory(cellIndices.CellToIndex(cell));
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public FillCategory GetFillCategory(int index)
	{
		float f = grid[index];
		if (f == 0f)
		{
			return FillCategory.None;
		}
		if (f < 1f)
		{
			return FillCategory.Partial;
		}
		return FillCategory.Full;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public FillCategory GetFillCategoryNoDoors(IntVec3 cell)
	{
		return GetFillCategoryNoDoors(cellIndices.CellToIndex(cell));
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public FillCategory GetFillCategoryNoDoors(int index)
	{
		float f = gridNoDoors[index];
		if (f == 0f)
		{
			return FillCategory.None;
		}
		if (f < 1f)
		{
			return FillCategory.Partial;
		}
		return FillCategory.Full;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool CanBeSeenOver(IntVec3 cell)
	{
		return CanBeSeenOver(cellIndices.CellToIndex(cell));
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool CanBeSeenOver(int index)
	{
		return grid[index] < 0.998f;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool CanBeSeenOverNoDoors(IntVec3 cell)
	{
		return CanBeSeenOverNoDoors(cellIndices.CellToIndex(cell));
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool CanBeSeenOverNoDoors(int index)
	{
		return gridNoDoors[index] < 0.998f;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void RecalculateCell(IntVec3 cell, Thing t)
	{
		RecalculateCell(cellIndices.CellToIndex(cell), t);
	}

	public void RecalculateCell(int index, Thing t)
	{
		IntVec3 cell = cellIndices.IndexToCell(index);
		if (t == null || (t.def.fillPercent <= 0f && t.def.Fillage != FillCategory.Full && t.def.passability != Traversability.Impassable))
		{
			try
			{
				List<Thing> things = map.thingGrid.ThingsListAt(cell);
				Thing candidate = null;
				float bestFill = -1f;
				for (int i = 0; i < things.Count; i++)
				{
					Thing tt = things[i];
					if (tt != null && tt != t)
					{
						float fill = ((tt.def.Fillage == FillCategory.Full) ? 1f : tt.def.fillPercent);
						if (fill > bestFill)
						{
							bestFill = fill;
							candidate = tt;
						}
					}
				}
				t = candidate;
			}
			catch (Exception)
			{
				t = null;
			}
		}
		if (t != null)
		{
			if (t.def.plant != null)
			{
				if (t.def.plant.IsTree)
				{
					if (t is Plant plant)
					{
						gridNoDoors[index] = (grid[index] = plant.Growth * t.def.fillPercent / 4f);
					}
					else
					{
						gridNoDoors[index] = (grid[index] = t.def.fillPercent / 4f);
					}
				}
			}
			else if (t is Building_Door door)
			{
				grid[index] = 1f - DoorCompat.GetOpenPct(door);
				gridNoDoors[index] = 0f;
			}
			else if (t is Building ed && ed.def.Fillage == FillCategory.Full)
			{
				gridNoDoors[index] = (grid[index] = (ed.def.blockLight ? 1f : 0f));
			}
			else
			{
				gridNoDoors[index] = (grid[index] = t.def.fillPercent);
			}
			return;
		}
		float terrainFill = 0f;
		try
		{
			TerrainDef terrain = map.terrainGrid?.TerrainAt(cellIndices.IndexToCell(index));
			if (terrain != null)
			{
				terrainFill = ((terrain.passability != Traversability.Impassable) ? 0f : 1f);
			}
		}
		catch (Exception)
		{
		}
		gridNoDoors[index] = (grid[index] = terrainFill);
	}

	public void Notify_ThingSpawned(Thing t)
	{
		try
		{
			if (t != null && t.Spawned)
			{
				RecalculateCell(t.Position, t);
			}
		}
		catch (Exception)
		{
		}
	}

	public void Notify_ThingDespawned(Thing t)
	{
		try
		{
			if (t != null)
			{
				RecalculateCell(t.Position, null);
			}
		}
		catch (Exception)
		{
		}
	}

	public void Notify_TerrainChanged()
	{
		try
		{
			int count = cellIndices.NumGridCells;
			for (int i = 0; i < count; i++)
			{
				grid[i] = (gridNoDoors[i] = 0f);
			}
			for (int j = 0; j < count; j++)
			{
				IntVec3 cell = cellIndices.IndexToCell(j);
				TerrainDef terrain = map.terrainGrid?.TerrainAt(cell);
				if (terrain != null && terrain.passability == Traversability.Impassable)
				{
					grid[j] = (gridNoDoors[j] = 1f);
				}
			}
			List<Thing> all = map.listerThings.AllThings;
			for (int k = 0; k < all.Count; k++)
			{
				Thing tt = all[k];
				if (tt != null && tt.Spawned)
				{
					RecalculateCell(tt.Position, tt);
				}
			}
		}
		catch (Exception)
		{
		}
	}
}
