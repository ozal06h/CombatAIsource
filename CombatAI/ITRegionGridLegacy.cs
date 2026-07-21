using System.Runtime.CompilerServices;
using Verse;

namespace CombatAI;

public class ITRegionGridLegacy : ITRegionGrid
{
	private struct IField<T> where T : struct
	{
		public T value;

		public T valuePrev;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public void ReSet(T newVal, bool expired)
		{
			valuePrev = (expired ? default(T) : value);
			value = newVal;
		}
	}

	private struct IFieldInfo
	{
		public short cycle;

		public short sig;

		public short num;

		public short numPrev;
	}

	private readonly int[] cells_ids;

	private readonly IFieldInfo[] regions;

	public ITRegionGridLegacy(Map map)
		: base(map)
	{
		cells_ids = new int[NumGridCells];
		regions = new IFieldInfo[32767];
		for (int i = 0; i < NumGridCells; i++)
		{
			cells_ids[i] = -1;
		}
	}

	public override void Set(int index)
	{
		if (index < 0 || index >= NumGridCells)
		{
			return;
		}
		int id = cells_ids[index];
		if (id < 0 || id >= 32767)
		{
			return;
		}
		IFieldInfo info = regions[id];
		if (info.sig == r_sig)
		{
			return;
		}
		int dc = base.CycleNum - info.cycle;
		if (dc == 0)
		{
			info.num++;
		}
		else
		{
			if (dc > 1)
			{
				info.numPrev = 0;
			}
			else
			{
				info.numPrev = info.num;
			}
			info.num = 1;
		}
		info.cycle = base.CycleNum;
		info.sig = r_sig;
		regions[id] = info;
	}

	public override void SetRegionAt(int index, Region region)
	{
		if (index >= 0 && index < NumGridCells)
		{
			cells_ids[index] = region?.id ?? (-1);
		}
	}

	public override int GetSignalNumByRegion(Region region)
	{
		if (region != null)
		{
			return GetSignalNumById(region.id);
		}
		return 0;
	}

	public int GetSignalNumById(int id)
	{
		if (id != -1)
		{
			IFieldInfo cell = regions[id];
			return (base.CycleNum - cell.cycle) switch
			{
				0 => Maths.Max(cell.num, cell.numPrev), 
				1 => cell.num, 
				_ => 0, 
			};
		}
		return 0;
	}

	public override int GetRegionId(int index)
	{
		if (index >= 0 && index < NumGridCells)
		{
			return cells_ids[index];
		}
		return -1;
	}
}
