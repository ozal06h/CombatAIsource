using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using Verse;

namespace CombatAI;

public static class Maths
{
	private const int DistTh1 = 1225;

	private const int DistTh2 = 4900;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float DistanceTo_Fast(this IntVec3 first, IntVec3 second)
	{
		float a = first.x - second.x;
		float b = first.z - second.z;
		float distSqr = a * a + b * b;
		if (distSqr < 1225f)
		{
			return Sqrt_Fast(distSqr, 3);
		}
		if (distSqr < 4900f)
		{
			return Sqrt_Fast(distSqr, 5);
		}
		return Sqrt_Fast(distSqr, 7);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float DistanceTo_Fast(this Thing first, Thing second)
	{
		return first.Position.DistanceTo_Fast(second.Position);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Max(float a, float b)
	{
		if (!(a > b))
		{
			return b;
		}
		return a;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Max(int a, int b)
	{
		if (a <= b)
		{
			return b;
		}
		return a;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Max(short a, short b)
	{
		if (a <= b)
		{
			return b;
		}
		return a;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Max(byte a, byte b)
	{
		if (a <= b)
		{
			return b;
		}
		return a;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Max(float a, float b, float c)
	{
		float temp;
		if (!((temp = ((a > b) ? a : b)) > c))
		{
			return c;
		}
		return temp;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Max(int a, int b, int c)
	{
		int temp;
		if ((temp = ((a > b) ? a : b)) <= c)
		{
			return c;
		}
		return temp;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Max(short a, short b, short c)
	{
		short temp;
		if ((temp = ((a > b) ? a : b)) <= c)
		{
			return c;
		}
		return temp;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Max(byte a, byte b, byte c)
	{
		byte temp;
		if ((temp = ((a > b) ? a : b)) <= c)
		{
			return c;
		}
		return temp;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Min(float a, float b)
	{
		if (!(a < b))
		{
			return b;
		}
		return a;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Min(int a, int b)
	{
		if (a >= b)
		{
			return b;
		}
		return a;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Min(short a, short b)
	{
		if (a >= b)
		{
			return b;
		}
		return a;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Min(byte a, byte b)
	{
		if (a >= b)
		{
			return b;
		}
		return a;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Min(float a, float b, float c)
	{
		float temp;
		if (!((temp = ((a < b) ? a : b)) < c))
		{
			return c;
		}
		return temp;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Min(int a, int b, int c)
	{
		int temp;
		if ((temp = ((a < b) ? a : b)) >= c)
		{
			return c;
		}
		return temp;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Min(short a, short b, short c)
	{
		short temp;
		if ((temp = ((a < b) ? a : b)) >= c)
		{
			return c;
		}
		return temp;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Min(byte a, byte b, byte c)
	{
		byte temp;
		if ((temp = ((a < b) ? a : b)) >= c)
		{
			return c;
		}
		return temp;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Sqr(float a)
	{
		return a * a;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Sqr(int a)
	{
		return a * a;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Sqr(short a)
	{
		return (short)(a * a);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Sqr(byte a)
	{
		return (byte)(a * a);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Sqrt_Fast(float x, int iterations)
	{
		if (x < 0.001f)
		{
			if (iterations < 5)
			{
				return x;
			}
			return Mathf.Sqrt(x);
		}
		if (x < 0f)
		{
			throw new Exception("Input cannot be a negative value");
		}
		int a = (int)(x * 1024f);
		int n = (((a & 0xFFFF0000u) != 0L) ? (((a & 0xFFF00000u) == 0L) ? 16 : 20) : (((a & 0xFFFFF000u) != 0L) ? 12 : (((a & 0xFFFFFFC0u) != 0L) ? 6 : 0)));
		int k = a >> n;
		while (k != 0)
		{
			k >>= 1;
			n++;
		}
		int bot = 1 << (n - 1 >> 1);
		int top = bot << 1;
		while (iterations-- > 0)
		{
			int mid = bot + top >> 1;
			int midSqr = mid * mid;
			if (midSqr == a)
			{
				return (float)mid / 32f;
			}
			if (midSqr < a)
			{
				bot = mid;
			}
			else
			{
				top = mid;
			}
		}
		return (float)(bot + top) / 64f;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Sqrt_Fast(int a, int iterations)
	{
		if (a == 0)
		{
			return 0;
		}
		if (a < 0)
		{
			throw new Exception("Input cannot be a negative value");
		}
		int n = (((a & 0xFFFFFF00u) != 0L) ? (((a & 0xFFFFF000u) == 0L) ? 8 : 12) : (((a & 0xFFFFFFF0u) != 0L) ? 4 : 0));
		int k = a >> n;
		while (k != 0)
		{
			k >>= 1;
			n++;
		}
		int bot = 1 << (n - 1 >> 1);
		int top = bot << 1;
		while (iterations-- > 0)
		{
			int mid = bot + top >> 1;
			int midSqr = mid * mid;
			if (midSqr == a)
			{
				return mid;
			}
			if (midSqr < a)
			{
				bot = mid;
			}
			else
			{
				top = mid;
			}
		}
		return bot + top >> 1;
	}
}
