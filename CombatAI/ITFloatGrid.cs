using System.Runtime.CompilerServices;
using Verse;

namespace CombatAI;

public class ITFloatGrid
{
	private struct ITCell
	{
		public float value;

		public float valuePrev;

		public ushort sig;

		public ushort cycleNum;
	}

	private readonly CellIndices cellIndices;

	private readonly ITCell[] grid;

	public readonly int mapCellNum;

	private ushort cycleNum = 19;

	private ushort sig = 13;

	public int CycleNum => cycleNum;

	public ITFloatGrid(Map map)
	{
		cellIndices = map.cellIndices;
		grid = new ITCell[cellIndices.NumGridCells];
		mapCellNum = cellIndices.NumGridCells;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Set(IntVec3 cell, float value)
	{
		Set(cellIndices.CellToIndex(cell), value);
	}

	public void Set(int index, float value)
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
			cell.value += value;
		}
		else
		{
			if (dc == 1)
			{
				cell.valuePrev = cell.value;
			}
			else
			{
				cell.valuePrev = 0f;
			}
			cell.cycleNum = cycleNum;
			cell.value = value;
		}
		cell.sig = sig;
		grid[index] = cell;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public float Get(IntVec3 cell)
	{
		return Get(cellIndices.CellToIndex(cell));
	}

	public float Get(int index)
	{
		if (index >= 0 && index < mapCellNum)
		{
			ITCell cell = grid[index];
			return (cycleNum - cell.cycleNum) switch
			{
				0 => Maths.Max(cell.value, cell.valuePrev), 
				1 => cell.value, 
				_ => 0f, 
			};
		}
		return 0f;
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
