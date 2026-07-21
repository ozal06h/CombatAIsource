using System;
using RimWorld;
using Verse;

namespace CombatAI;

public static class StatCache
{
	private struct ICacheKey : IEquatable<ICacheKey>
	{
		public int thingIdNumber;

		public int statDefIndex;

		public bool applyPostProcess;

		public static ICacheKey For(Thing thing, StatDef stat, bool applyPostProcess)
		{
			return new ICacheKey
			{
				thingIdNumber = thing.thingIDNumber,
				statDefIndex = stat.index,
				applyPostProcess = applyPostProcess
			};
		}

		public static ICacheKey For(int thingIdNumber, int statDefIndex, bool applyPostProcess)
		{
			return new ICacheKey
			{
				thingIdNumber = thingIdNumber,
				statDefIndex = statDefIndex,
				applyPostProcess = applyPostProcess
			};
		}

		public override int GetHashCode()
		{
			int hash = 17;
			hash = hash * 23 + thingIdNumber.GetHashCode();
			hash = hash * 23 + statDefIndex.GetHashCode();
			return hash * 23 + (applyPostProcess ? 17 : 0);
		}

		public override bool Equals(object obj)
		{
			if (obj is ICacheKey)
			{
				return Equals((ICacheKey)obj);
			}
			return false;
		}

		public int GetHashCode(ICacheKey obj)
		{
			return obj.GetHashCode();
		}

		public bool Equals(ICacheKey other)
		{
			if (thingIdNumber == other.thingIdNumber && statDefIndex == other.statDefIndex)
			{
				return applyPostProcess == other.applyPostProcess;
			}
			return false;
		}
	}

	private static readonly CachedDict<ICacheKey, float> cache = new CachedDict<ICacheKey, float>(1024);

	public static float GetStatValue_Fast(this Thing thing, StatDef stat, int expiry, bool applyPostProcess = true)
	{
		if (thing == null)
		{
			return stat.defaultBaseValue;
		}
		ICacheKey key = ICacheKey.For(thing, stat, applyPostProcess);
		if (cache.TryGetValue(key, out var value, expiry))
		{
			return value;
		}
		return cache[key] = thing.GetStatValue(stat, applyPostProcess);
	}

	public static void ClearCache()
	{
		cache.Clear();
	}
}
