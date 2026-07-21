using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;

namespace CombatAI;

public static class TKVCache<T, K, V>
{
	private static readonly CachedDict<int, V> dict_indexed;

	private static readonly CachedDict<T, V> dict;

	private unsafe static readonly delegate*<T, out V, int, bool> getter;

	private unsafe static readonly delegate*<T, V, void> setter;

	unsafe static TKVCache()
	{
		if (TCacheHelper.IndexGetter<T>.indexable)
		{
			if (Finder.Settings.Debug)
			{
				Log.Message($"ISMA: {typeof(T)} using indexed cached!");
			}
			dict_indexed = new CachedDict<int, V>(128);
			TCacheHelper.clearFuncs.Add(dict_indexed.Clear);
			getter = (delegate*<T, out V, int, bool>)(void*)typeof(TKVCache<T, K, V>).GetMethod("TryGet_Indexed", AccessTools.all).MethodHandle.GetFunctionPointer();
			setter = (delegate*<T, V, void>)(void*)typeof(TKVCache<T, K, V>).GetMethod("Put_Indexed", AccessTools.all).MethodHandle.GetFunctionPointer();
		}
		else
		{
			dict = new CachedDict<T, V>(128);
			TCacheHelper.clearFuncs.Add(dict.Clear);
			getter = (delegate*<T, out V, int, bool>)(void*)typeof(TKVCache<T, K, V>).GetMethod("TryGet_Default", AccessTools.all).MethodHandle.GetFunctionPointer();
			setter = (delegate*<T, V, void>)(void*)typeof(TKVCache<T, K, V>).GetMethod("Put_Default", AccessTools.all).MethodHandle.GetFunctionPointer();
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public unsafe static bool TryGet(T key, out V val, int expiry = -1)
	{
		return getter(key, out val, expiry);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public unsafe static void Put(T key, V value)
	{
		setter(key, value);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private unsafe static bool TryGet_Indexed(T key, out V val, int expiry)
	{
		return dict_indexed.TryGetValue(TCacheHelper.IndexGetter<T>.Default(key), out val, expiry);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static bool TryGet_Default(T key, out V val, int expiry)
	{
		return dict.TryGetValue(key, out val, expiry);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private unsafe static void Put_Indexed(T key, V val)
	{
		dict_indexed[TCacheHelper.IndexGetter<T>.Default(key)] = val;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void Put_Default(T key, V val)
	{
		dict[key] = val;
	}
}
