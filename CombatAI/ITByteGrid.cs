using System.Runtime.CompilerServices;
using UnityEngine;
using Verse;

namespace CombatAI;

public class ITByteGrid
{
	private struct ITCell
	{
		public byte value;

		public byte valuePrev;

		public ushort sig;

		public ushort cycleNum;

		public ulong flags;

		public ulong flagsPrev;
	}

	private readonly CellIndices cellIndices;

	private readonly ITCell[] grid;

	public readonly int mapCellNum;

	private ushort cycleNum = 19;

	private ushort sig = 13;

	public int CycleNum => cycleNum;

	public ITByteGrid(Map map)
	{
		cellIndices = map.cellIndices;
		grid = new ITCell[cellIndices.NumGridCells];
		mapCellNum = cellIndices.NumGridCells;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Set(IntVec3 cell, byte value, ulong flags)
	{
		Set(cellIndices.CellToIndex(cell), value, flags);
	}

	public void Set(int index, byte value, ulong flags)
	{
		if (index < 0 || index >= mapCellNum)
		{
			return;
		}
		ITCell cell = grid[index];
		if (cell.sig == sig)
		{
			return;
		}
		int dc = cycleNum - cell.cycleNum;
		if (dc == 0)
		{
			cell.value = (byte)Mathf.Clamp(cell.value + value, 0, 255);
			cell.flags |= flags;
		}
		else
		{
			if (dc == 1)
			{
				cell.valuePrev = cell.value;
				cell.flagsPrev = cell.flags;
			}
			else
			{
				cell.valuePrev = 0;
				cell.flagsPrev = 0uL;
			}
			cell.cycleNum = cycleNum;
			cell.value = value;
			cell.flags = flags;
		}
		cell.sig = sig;
		grid[index] = cell;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public byte Get(IntVec3 cell)
	{
		return Get(cellIndices.CellToIndex(cell));
	}

	public byte Get(int index)
	{
		if (index >= 0 && index < mapCellNum)
		{
			ITCell cell = grid[index];
			return (cycleNum - cell.cycleNum) switch
			{
				0 => Maths.Max(cell.value, cell.valuePrev), 
				1 => cell.value, 
				_ => 0, 
			};
		}
		return 0;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public ulong GetFlags(IntVec3 cell)
	{
		return GetFlags(cellIndices.CellToIndex(cell));
	}

	public ulong GetFlags(int index)
	{
		if (index >= 0 && index < mapCellNum)
		{
			ITCell cell = grid[index];
			return (cycleNum - cell.cycleNum) switch
			{
				0 => cell.flags | cell.flagsPrev, 
				1 => cell.flags, 
				_ => 0uL, 
			};
		}
		return 0uL;
	}

	public void Next()
	{
		if (sig++ == 32767)
		{
			sig = 13;
		}
	}

	public void NextCycle()
	{
		Next();
		if (cycleNum++ == 32767)
		{
			sig = 13;
		}
	}
}
