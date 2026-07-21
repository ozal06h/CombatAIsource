using Verse;

namespace CombatAI;

public class ITRegionGridPrepatched : ITRegionGrid
{
	private struct ISRegion
	{
		public Region region;
	}

	public struct IFieldInfo
	{
		public short cycle;

		public short sig;

		public short num;

		public short numPrev;
	}

	public sealed class IRegionFields
	{
		public IFieldInfo[] fields;
	}

	private readonly int gridId;

	private readonly ISRegion[] cells;

	public ITRegionGridPrepatched(Map map, int id)
		: base(map)
	{
		cells = new ISRegion[NumGridCells];
		gridId = id;
		Log.Message($"gridId:{id}");
	}

	public override void Set(int index)
	{
		if (index < 0 || index >= NumGridCells)
		{
			return;
		}
		ISRegion regionHolder = cells[index];
		if (regionHolder.region == null)
		{
			return;
		}
		IFieldInfo info = GetInfo(regionHolder.region);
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
		SetInfo(regionHolder.region, info);
	}

	public override void SetRegionAt(int index, Region region)
	{
		if (index >= 0 && index < NumGridCells)
		{
			cells[index] = new ISRegion
			{
				region = region
			};
		}
	}

	public override int GetSignalNumByRegion(Region region)
	{
		if (region != null)
		{
			IFieldInfo cell = GetInfo(region);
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
			return cells[index].region?.id ?? (-1);
		}
		return -1;
	}

	private IFieldInfo GetInfo(Region region)
	{
		return ITRegionGridPrepatchedHelper.CombatAI_RegionFields(region).fields[gridId];
	}

	private void SetInfo(Region region, IFieldInfo info)
	{
		ITRegionGridPrepatchedHelper.CombatAI_RegionFields(region).fields[gridId] = info;
	}
}
