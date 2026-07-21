using System;
using System.Runtime.CompilerServices;

namespace CombatAI;

public class FastQueue<T>
{
	private int end;

	private T[] nodes;

	private int start;

	public bool IsEmpty
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Count == 0;
		}
	}

	public int Count { get; private set; }

	public T this[int index]
	{
		get
		{
			return nodes[(start + index) % Count];
		}
		set
		{
			nodes[(start + index) % Count] = value;
		}
	}

	private FastQueue()
	{
	}

	public FastQueue(int initialSize = 64)
	{
		nodes = new T[initialSize];
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Enqueue(T element)
	{
		Count++;
		nodes[end++] = element;
		if (end == start)
		{
			Expand();
		}
		if (end >= nodes.Length)
		{
			end = 0;
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public T Dequeue()
	{
		Count--;
		T val = nodes[start];
		nodes[start++] = default(T);
		if (start >= nodes.Length)
		{
			start = 0;
		}
		return val;
	}

	public void Clear(bool deep = false)
	{
		if (deep)
		{
			for (int i = 0; i < Count; i++)
			{
				nodes[(start + i) % Count] = default(T);
			}
		}
		start = 0;
		end = 0;
		Count = 0;
	}

	private void Expand()
	{
		T[] temp = new T[nodes.Length * 4];
		Array.Copy(nodes, start, temp, start, nodes.Length - start);
		Array.Copy(nodes, 0, temp, nodes.Length, end);
		end = start + nodes.Length;
		nodes = temp;
	}
}
