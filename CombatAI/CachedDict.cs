using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CombatAI;

public class CachedDict<A, B>
{
	private const int MAX_CACHE_SIZE = 2000;

	private readonly bool autoCleanUp;

	private readonly Dictionary<A, CachedUnit<B>> cache;

	public B this[A key]
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return cache[key].value;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			AddPair(key, value);
		}
	}

	public CachedDict(int initialSize, bool autoCleanUp = true)
	{
		cache = new Dictionary<A, CachedUnit<B>>(initialSize);
		this.autoCleanUp = autoCleanUp;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool TryGetValue(A key, out B value, int expiry = 0)
	{
		CleanUp();
		if (cache.TryGetValue(key, out var store))
		{
			if (store.IsValid(expiry))
			{
				value = store.value;
				return true;
			}
			Remove(key);
		}
		value = default(B);
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool TryGetValue(A key, out B value, out bool failed, int expiry = 0)
	{
		CleanUp();
		if (cache.TryGetValue(key, out var store))
		{
			if (store.IsValid(expiry))
			{
				failed = false;
				value = store.value;
				return true;
			}
			Remove(key);
		}
		failed = true;
		value = default(B);
		return false;
	}

	public void AddPair(A key, B value)
	{
		cache[key] = new CachedUnit<B>(value);
	}

	public void Remove(A key)
	{
		cache.Remove(key);
	}

	public void Clear()
	{
		cache.Clear();
	}

	private void CleanUp()
	{
		if (autoCleanUp && 2000 < cache.Count)
		{
			cache.Clear();
		}
	}
}
