using System;
using System.Runtime.CompilerServices;

namespace CombatAI;

public class FastHeap<T> where T : IComparable<T>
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

	private T this[int index]
	{
		get
		{
			return nodes[(index + start) % nodes.Length];
		}
		set
		{
			nodes[(index + start) % nodes.Length] = value;
		}
	}

	private FastHeap()
	{
	}

	public FastHeap(int initialSize = 64)
	{
		nodes = new T[initialSize];
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Enqueue(T element)
	{
		T node = (nodes[end] = element);
		int k = Count;
		while (k > 0)
		{
			int parentIndex = (k - 1) / 2;
			T parentNode;
			T val = (parentNode = this[parentIndex]);
			if (val.CompareTo(node) >= 0)
			{
				break;
			}
			this[k] = parentNode;
			this[parentIndex] = node;
			k = parentIndex;
		}
		end++;
		Count++;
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
		T val = nodes[start++];
		if (Count > 0)
		{
			T curNode = this[0];
			int k = 0;
			while (true)
			{
				int parentIndex = k;
				int first = 2 * k + 1;
				int second = first + 1;
				if (first < Count)
				{
					T tempNode;
					T val2 = (tempNode = this[first]);
					if (val2.CompareTo(curNode) > 0)
					{
						k = first;
						curNode = tempNode;
					}
				}
				if (second < Count)
				{
					T tempNode;
					T val2 = (tempNode = this[second]);
					if (val2.CompareTo(curNode) > 0)
					{
						k = second;
						curNode = tempNode;
					}
				}
				if (k == parentIndex)
				{
					break;
				}
				this[k] = this[parentIndex];
				this[parentIndex] = curNode;
			}
		}
		if (start >= nodes.Length)
		{
			start = 0;
		}
		return val;
	}

	public void Clear()
	{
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
