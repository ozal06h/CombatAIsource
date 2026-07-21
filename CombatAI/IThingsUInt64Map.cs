using System.Collections.Generic;
using System.Linq;
using Verse;

namespace CombatAI;

public class IThingsUInt64Map
{
	private struct IBucketableThing : IBucketable
	{
		public readonly Thing thing;

		public int BucketIndex => thing.GetThingFlagsIndex();

		public int UniqueIdNumber => thing.thingIDNumber;

		public IBucketableThing(Thing thing)
		{
			this.thing = thing;
		}
	}

	private const ulong BOT = 4294967295uL;

	private const ulong TOP = 18446744069414584320uL;

	private readonly IBuckets<IBucketableThing> buckets;

	public IThingsUInt64Map()
	{
		buckets = new IBuckets<IBucketableThing>(64);
	}

	public void Clear()
	{
		buckets.Clear();
	}

	public void Add(Thing thing)
	{
		buckets.Add(new IBucketableThing(thing));
	}

	public void Remove(Thing thing)
	{
		buckets.RemoveId(thing.thingIDNumber);
	}

	public IEnumerable<Thing> GetThings(ulong flag)
	{
		if (flag == 0L)
		{
			yield break;
		}
		int m = (((0xFFFFFFFF00000000uL & flag) != 0L) ? 8 : 4);
		ulong c;
		int i;
		if ((0xFFFFFFFFu & flag) != 0L)
		{
			c = 255uL;
			i = 0;
		}
		else
		{
			c = 1095216660480uL;
			i = 4;
		}
		for (; i < m; i++)
		{
			if ((c & flag) != 0L)
			{
				ulong k = (ulong)(1L << i * 8);
				for (int j = 0; j < 8; j++)
				{
					if ((flag & k) != 0L)
					{
						List<IBucketableThing> items = buckets.GetBucket(j + i * 8);
						for (int l = 0; l < items.Count; l++)
						{
							yield return items[l].thing;
						}
					}
					k <<= 1;
				}
			}
			c <<= 8;
		}
	}

	public void GetThings(ulong flag, List<Thing> bufferList)
	{
		bufferList.Clear();
		if (flag == 0L)
		{
			return;
		}
		ulong c = 255uL;
		int m = (((0xFFFFFFFF00000000uL & flag) != 0L) ? 8 : 4);
		int i;
		if ((0xFFFFFFFFu & flag) != 0L)
		{
			c = 255uL;
			i = 0;
		}
		else
		{
			c = 1095216660480uL;
			i = 4;
		}
		for (; i < m; i++)
		{
			if ((c & flag) != 0L)
			{
				ulong k = (ulong)(1L << i * 8);
				for (int j = 0; j < 8; j++)
				{
					if ((flag & k) != 0L)
					{
						List<IBucketableThing> items = buckets.GetBucket(j + i * 8);
						for (int l = 0; l < items.Count; l++)
						{
							bufferList.Add(items[l].thing);
						}
					}
					k <<= 1;
				}
			}
			c <<= 8;
		}
	}

	public List<Thing> GetAllThings()
	{
		return (from t in buckets.GetAll()
			select t.thing).ToList();
	}

	private static IEnumerable<int> GetBucketIndices(ulong flag)
	{
		if (flag == 0L)
		{
			yield break;
		}
		int m = (((0xFFFFFFFF00000000uL & flag) != 0L) ? 8 : 4);
		ulong c;
		int i;
		if ((0xFFFFFFFFu & flag) != 0L)
		{
			c = 255uL;
			i = 0;
		}
		else
		{
			c = 1095216660480uL;
			i = 4;
		}
		for (; i < m; i++)
		{
			if ((c & flag) != 0L)
			{
				ulong k = (ulong)(1L << i * 8);
				for (int j = 0; j < 8; j++)
				{
					if ((flag & k) != 0L)
					{
						yield return j + i * 8;
					}
					k <<= 1;
				}
			}
			c <<= 8;
		}
	}
}
