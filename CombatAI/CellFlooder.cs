using System;
using UnityEngine;
using Verse;

namespace CombatAI;

public class CellFlooder
{
	public struct Node : IComparable<Node>
	{
		public IntVec3 cell;

		public IntVec3 parent;

		public float dist;

		public float distAbs;

		public int CompareTo(Node other)
		{
			return dist.CompareTo(other.dist) * -1;
		}
	}

	private static readonly IntVec3[] offsets = new IntVec3[4]
	{
		new IntVec3(-1, 0, 0),
		new IntVec3(0, 0, 1),
		new IntVec3(1, 0, 0),
		new IntVec3(0, 0, -1)
	};

	private readonly FastHeap<Node> floodQueue = new FastHeap<Node>();

	private readonly int[] sigArray;

	public Map map;

	private int sig;

	private WallGrid walls;

	public CellFlooder(Map map)
	{
		sig = 13;
		this.map = map;
		walls = map.GetComponent<WallGrid>();
		sigArray = new int[map.cellIndices.NumGridCells];
	}

	public void Flood(IntVec3 center, Action<IntVec3, IntVec3, float> action, Func<IntVec3, float> costFunction = null, Func<IntVec3, bool> validator = null, int maxDist = 25, int maxCellNum = 9999, bool passThroughDoors = false)
	{
		Flood(center, delegate(Node node)
		{
			action(node.cell, node.parent, node.dist);
		}, costFunction, validator, maxDist, maxCellNum, passThroughDoors);
	}

	public void Flood(IntVec3 center, Action<Node> action, Func<IntVec3, float> costFunction = null, Func<IntVec3, bool> validator = null, int maxDist = 25, int maxCellNum = 9999, bool passThroughDoors = false)
	{
		sig++;
		Func<IntVec3, bool> blocked = GetBlockedTestFunc(validator, passThroughDoors);
		walls = map.GetComponent<WallGrid>();
		Node node = GetIntialFloodedCell(center);
		node.dist = costFunction?.Invoke(node.cell) ?? 0f;
		sigArray[map.cellIndices.CellToIndex(node.cell)] = sig;
		floodQueue.Clear();
		floodQueue.Enqueue(node);
		int num = 0;
		while (floodQueue.Count > 0 && num++ < maxCellNum)
		{
			node = floodQueue.Dequeue();
			action(node);
			if (node.distAbs >= (float)maxDist)
			{
				continue;
			}
			for (int i = 0; i < 4; i++)
			{
				IntVec3 offset = offsets[i];
				IntVec3 nextCell = node.cell + offset;
				bool visited;
				int cellIndex;
				if (!nextCell.InBounds(map) || (visited = sigArray[cellIndex = map.cellIndices.CellToIndex(nextCell)] == sig))
				{
					continue;
				}
				sigArray[cellIndex] = sig;
				if (!blocked(nextCell))
				{
					Node nextNode = new Node
					{
						cell = nextCell
					};
					if (Mathf.Abs(nextCell.x - node.parent.x) == 1 && Mathf.Abs(nextCell.z - node.parent.z) == 1)
					{
						nextNode.parent = node.parent;
						nextNode.dist = node.dist + 0.4123f;
						nextNode.distAbs = node.distAbs + 0.4123f;
					}
					else
					{
						nextNode.parent = node.cell;
						nextNode.dist = node.dist + 1f;
						nextNode.distAbs = node.distAbs + 1f;
					}
					if (costFunction != null)
					{
						nextNode.dist += costFunction(nextCell);
					}
					floodQueue.Enqueue(nextNode);
				}
			}
		}
	}

	public void Flood(IntVec3 center, IntVec3 target, Action<IntVec3, IntVec3, float> action, Func<IntVec3, float> costFunction = null, Func<IntVec3, bool> validator = null, int maxDist = 25, int maxCellNum = 9999, bool passThroughDoors = false)
	{
		sig++;
		Func<IntVec3, bool> blocked = GetBlockedTestFunc(validator, passThroughDoors);
		walls = map.GetComponent<WallGrid>();
		Node node = GetIntialFloodedCell(center);
		node.dist = costFunction?.Invoke(node.cell) ?? 0f;
		sigArray[map.cellIndices.CellToIndex(node.cell)] = sig;
		floodQueue.Clear();
		floodQueue.Enqueue(node);
		int num = 0;
		while (floodQueue.Count > 0 && num++ < maxCellNum)
		{
			node = floodQueue.Dequeue();
			action(node.cell, node.parent, node.distAbs);
			if (node.cell == target)
			{
				break;
			}
			if (node.distAbs >= (float)maxDist)
			{
				continue;
			}
			for (int i = 0; i < 4; i++)
			{
				IntVec3 offset = offsets[i];
				IntVec3 nextCell = node.cell + offset;
				bool visited;
				int cellIndex;
				if (!nextCell.InBounds(map) || (visited = sigArray[cellIndex = map.cellIndices.CellToIndex(nextCell)] == sig))
				{
					continue;
				}
				sigArray[cellIndex] = sig;
				if (!blocked(nextCell))
				{
					Node nextNode = new Node
					{
						cell = nextCell
					};
					if (Mathf.Abs(nextCell.x - node.parent.x) == 1 && Mathf.Abs(nextCell.z - node.parent.z) == 1)
					{
						nextNode.parent = node.parent;
						nextNode.dist = node.cell.DistanceToSquared(target);
						nextNode.distAbs = node.distAbs + 0.4123f;
					}
					else
					{
						nextNode.parent = node.cell;
						nextNode.dist = node.cell.DistanceToSquared(target);
						nextNode.distAbs = node.distAbs + 1f;
					}
					if (costFunction != null)
					{
						nextNode.dist += costFunction(nextCell);
					}
					floodQueue.Enqueue(nextNode);
				}
			}
		}
	}

	private Func<IntVec3, bool> GetBlockedTestFunc(Func<IntVec3, bool> validator, bool passThroughDoors)
	{
		if (validator == null)
		{
			if (!passThroughDoors)
			{
				return (IntVec3 cell) => walls.GetFillCategory(cell) == FillCategory.Full;
			}
			return (IntVec3 cell) => walls.GetFillCategoryNoDoors(cell) == FillCategory.Full;
		}
		if (!passThroughDoors)
		{
			return (IntVec3 cell) => walls.GetFillCategory(cell) == FillCategory.Full || !validator(cell);
		}
		return (IntVec3 cell) => walls.GetFillCategoryNoDoors(cell) == FillCategory.Full || !validator(cell);
	}

	private Node GetIntialFloodedCell(IntVec3 center)
	{
		return new Node
		{
			cell = center,
			parent = center,
			dist = 0f
		};
	}
}
