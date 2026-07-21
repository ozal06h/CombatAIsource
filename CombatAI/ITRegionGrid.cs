using System.Runtime.CompilerServices;
using Verse;

namespace CombatAI;

public abstract class ITRegionGrid
{
	protected readonly int NumGridCells;

	protected readonly CellIndices cellIndices;

	protected readonly Map map;

	protected short r_sig = 19;

	public short CycleNum { get; private set; } = 19;

	public ITRegionGrid(Map map)
	{
		this.map = map;
		cellIndices = map.cellIndices;
		NumGridCells = map.cellIndices.NumGridCells;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Set(IntVec3 cell)
	{
		Set(cellIndices.CellToIndex(cell));
	}

	public abstract void Set(int index);

	public void SetRegionAt(IntVec3 cell, Region region)
	{
		SetRegionAt(cellIndices.CellToIndex(cell), region);
	}

	public abstract void SetRegionAt(int index, Region region);

	public abstract int GetSignalNumByRegion(Region region);

	public int GetRegionId(IntVec3 cell)
	{
		return GetRegionId(cellIndices.CellToIndex(cell));
	}

	public abstract int GetRegionId(int index);

	public void Next()
	{
		if (r_sig++ == short.MaxValue)
		{
			r_sig = 19;
		}
	}

	public void NextCycle()
	{
		if (r_sig++ == short.MaxValue)
		{
			r_sig = 19;
		}
		if (CycleNum++ == short.MaxValue)
		{
			CycleNum = 13;
		}
	}
}
