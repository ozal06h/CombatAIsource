using System.Runtime.CompilerServices;
using Verse;

namespace CombatAI;

public struct CachedUnit<T>(T value)
{
	public readonly int tick = GenTicks.TicksGame;

	public readonly T value = value;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool IsValid(int expiry = 0)
	{
		if (GenTicks.TicksGame - tick <= expiry)
		{
			return true;
		}
		return false;
	}
}
