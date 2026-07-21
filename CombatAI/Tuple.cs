using System;
using System.Runtime.CompilerServices;

namespace CombatAI;

public struct Tuple<A1, A2> : IEquatable<Tuple<A1, A2>>
{
	public A1 val1;

	public A2 val2;

	public Tuple(A1 val1, A2 val2)
	{
		this.val1 = val1;
		this.val2 = val2;
	}

	public Tuple(Tuple<A1, A2> other)
	{
		val1 = other.val1;
		val2 = other.val2;
	}

	public override bool Equals(object obj)
	{
		if (obj is Tuple<A1, A2> other)
		{
			return Equals(other);
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool Equals(Tuple<A1, A2> other)
	{
		ref A1 reference = ref val1;
		object obj = other.val1;
		if (reference.Equals(obj))
		{
			ref A2 reference2 = ref val2;
			object obj2 = other.val2;
			return reference2.Equals(obj2);
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override int GetHashCode()
	{
		int hash = 36469;
		hash = hash * 17 + val1.GetHashCode();
		return hash * 17 + val2.GetHashCode();
	}

	public override string ToString()
	{
		return "(" + val1.ToString() + ", " + val2.ToString() + ")";
	}
}
public struct Tuple<A1, A2, A3> : IEquatable<Tuple<A1, A2, A3>>
{
	public A1 val1;

	public A2 val2;

	public A3 val3;

	public Tuple(A1 val1, A2 val2, A3 val3)
	{
		this.val1 = val1;
		this.val2 = val2;
		this.val3 = val3;
	}

	public Tuple(Tuple<A1, A2, A3> other)
	{
		val1 = other.val1;
		val2 = other.val2;
		val3 = other.val3;
	}

	public override bool Equals(object obj)
	{
		if (obj is Tuple<A1, A2, A3> other)
		{
			return Equals(other);
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool Equals(Tuple<A1, A2, A3> other)
	{
		ref A1 reference = ref val1;
		object obj = other.val1;
		if (reference.Equals(obj))
		{
			ref A2 reference2 = ref val2;
			object obj2 = other.val2;
			if (reference2.Equals(obj2))
			{
				ref A3 reference3 = ref val3;
				object obj3 = other.val3;
				return reference3.Equals(obj3);
			}
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override int GetHashCode()
	{
		int hash = 36469;
		hash = hash * 17 + val1.GetHashCode();
		hash = hash * 17 + val2.GetHashCode();
		return hash * 17 + val3.GetHashCode();
	}

	public override string ToString()
	{
		return "(" + val1.ToString() + ", " + val2.ToString() + ", " + val3.ToString() + ")";
	}
}
public struct Tuple<A1, A2, A3, A4> : IEquatable<Tuple<A1, A2, A3, A4>>
{
	public A1 val1;

	public A2 val2;

	public A3 val3;

	public A4 val4;

	public Tuple(A1 val1, A2 val2, A3 val3, A4 val4)
	{
		this.val1 = val1;
		this.val2 = val2;
		this.val3 = val3;
		this.val4 = val4;
	}

	public Tuple(Tuple<A1, A2, A3, A4> other)
	{
		val1 = other.val1;
		val2 = other.val2;
		val3 = other.val3;
		val4 = other.val4;
	}

	public override bool Equals(object obj)
	{
		if (obj is Tuple<A1, A2, A3, A4> other)
		{
			return Equals(other);
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool Equals(Tuple<A1, A2, A3, A4> other)
	{
		ref A1 reference = ref val1;
		object obj = other.val1;
		if (reference.Equals(obj))
		{
			ref A2 reference2 = ref val2;
			object obj2 = other.val2;
			if (reference2.Equals(obj2))
			{
				ref A3 reference3 = ref val3;
				object obj3 = other.val3;
				if (reference3.Equals(obj3))
				{
					ref A4 reference4 = ref val4;
					object obj4 = other.val4;
					return reference4.Equals(obj4);
				}
			}
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override int GetHashCode()
	{
		int hash = 36469;
		hash = hash * 17 + val1.GetHashCode();
		hash = hash * 17 + val2.GetHashCode();
		hash = hash * 17 + val3.GetHashCode();
		return hash * 17 + val4.GetHashCode();
	}

	public override string ToString()
	{
		return "(" + val1.ToString() + ", " + val2.ToString() + ", " + val3.ToString() + ", " + val4.ToString() + ")";
	}
}
public struct Tuple<A1, A2, A3, A4, A5> : IEquatable<Tuple<A1, A2, A3, A4, A5>>
{
	public A1 val1;

	public A2 val2;

	public A3 val3;

	public A4 val4;

	public A5 val5;

	public Tuple(A1 val1, A2 val2, A3 val3, A4 val4, A5 val5)
	{
		this.val1 = val1;
		this.val2 = val2;
		this.val3 = val3;
		this.val4 = val4;
		this.val5 = val5;
	}

	public Tuple(Tuple<A1, A2, A3, A4, A5> other)
	{
		val1 = other.val1;
		val2 = other.val2;
		val3 = other.val3;
		val4 = other.val4;
		val5 = other.val5;
	}

	public override bool Equals(object obj)
	{
		if (obj is Tuple<A1, A2, A3, A4, A5> other)
		{
			return Equals(other);
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool Equals(Tuple<A1, A2, A3, A4, A5> other)
	{
		ref A1 reference = ref val1;
		object obj = other.val1;
		if (reference.Equals(obj))
		{
			ref A2 reference2 = ref val2;
			object obj2 = other.val2;
			if (reference2.Equals(obj2))
			{
				ref A3 reference3 = ref val3;
				object obj3 = other.val3;
				if (reference3.Equals(obj3))
				{
					ref A4 reference4 = ref val4;
					object obj4 = other.val4;
					if (reference4.Equals(obj4))
					{
						ref A5 reference5 = ref val5;
						object obj5 = other.val5;
						return reference5.Equals(obj5);
					}
				}
			}
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override int GetHashCode()
	{
		int hash = 36469;
		hash = hash * 17 + val1.GetHashCode();
		hash = hash * 17 + val2.GetHashCode();
		hash = hash * 17 + val3.GetHashCode();
		hash = hash * 17 + val4.GetHashCode();
		return hash * 17 + val5.GetHashCode();
	}

	public override string ToString()
	{
		return "(" + val1.ToString() + ", " + val2.ToString() + ", " + val3.ToString() + ", " + val4.ToString() + ", " + val5.ToString() + ")";
	}
}
