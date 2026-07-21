using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace CombatAI;

public static class ShadowCastingUtility
{
	private class CastRequest
	{
		public List<Vector3> buffer;

		public int carryLimit = 5;

		public VisibleRow firstRow;

		public WallGrid grid;

		public Map map;

		public Action<IntVec3, int, int, float> setAction;

		public IntVec3 source;
	}

	private struct VisibleRow
	{
		public float startSlope;

		public float endSlope;

		public int visibilityCarry;

		public int depth;

		public int quartor;

		public int maxDepth;

		public float blockChance;

		public bool visible;

		public static VisibleRow First => new VisibleRow
		{
			startSlope = -1f,
			endSlope = 1f,
			depth = 1,
			visibilityCarry = 1,
			visible = true
		};

		public void Tiles(List<Vector3> buffer)
		{
			int min = (int)Mathf.Floor(startSlope * (float)depth + 0.5f);
			int max = (int)Mathf.Ceil(endSlope * (float)depth - 0.5f);
			buffer.Clear();
			for (int i = min; i <= max; i++)
			{
				buffer.Add(new Vector3(depth, 0f, i));
			}
		}

		public void DebugFlash(Map map, IntVec3 root)
		{
			float startSlope = this.startSlope;
			float endSlope = this.endSlope;
			int min = (int)Mathf.Floor(startSlope * (float)this.depth + 0.5f);
			int max = (int)Mathf.Ceil(endSlope * (float)this.depth - 0.5f);
			IntVec3 left = root + _transformationFuncs[quartor](new IntVec3(this.depth, 0, min));
			IntVec3 right = root + _transformationFuncs[quartor](new IntVec3(this.depth, 0, max));
			int depth = this.depth;
			map.GetComponent<MapComponent_CombatAI>().EnqueueMainThreadAction(delegate
			{
				if (left.InBounds(map))
				{
					map.debugDrawer.FlashCell(left, 0.99f, $"{Math.Round(startSlope, 3)}");
				}
				if (right.InBounds(map))
				{
					map.debugDrawer.FlashCell(right, 0.01f, $"{Math.Round(endSlope, 3)}");
				}
			});
		}

		public IntVec3 Transform(IntVec3 oldOffset)
		{
			return _transformationFuncs[quartor](oldOffset);
		}

		public VisibleRow Next()
		{
			return new VisibleRow
			{
				endSlope = endSlope,
				startSlope = startSlope,
				depth = depth + 1,
				maxDepth = maxDepth,
				quartor = quartor,
				visibilityCarry = visibilityCarry,
				blockChance = blockChance,
				visible = visible
			};
		}
	}

	private const int VISIBILITY_CARRY_MAX = 5;

	private static readonly IntVec3 Back;

	private static readonly Func<IntVec3, IntVec3>[] _transformationFuncs;

	private static readonly Func<IntVec3, IntVec3>[] _transformationInverseFuncs;

	private static readonly Func<Vector3, Vector3>[] _transformationFuncsV3;

	private static readonly Func<Vector3, Vector3>[] _transformationInverseFuncsV3;

	private static readonly Vector3 InvalidOffset;

	private static object locker;

	private static readonly IntVec3 _offsetH;

	private static readonly IntVec3 _offsetV;

	static ShadowCastingUtility()
	{
		Back = new IntVec3(-1, 0, 0);
		InvalidOffset = new Vector3(0f, -1f, 0f);
		locker = new object();
		_offsetH = new IntVec3(1, 0, 0);
		_offsetV = new IntVec3(0, 0, 1);
		_transformationFuncs = new Func<IntVec3, IntVec3>[4];
		_transformationFuncs[0] = (IntVec3 cell) => cell;
		_transformationFuncs[1] = (IntVec3 cell) => new IntVec3(cell.z, 0, -1 * cell.x);
		_transformationFuncs[2] = (IntVec3 cell) => new IntVec3(-1 * cell.x, 0, -1 * cell.z);
		_transformationFuncs[3] = (IntVec3 cell) => new IntVec3(-1 * cell.z, 0, cell.x);
		_transformationInverseFuncs = new Func<IntVec3, IntVec3>[4];
		_transformationInverseFuncs[0] = (IntVec3 cell) => cell;
		_transformationInverseFuncs[1] = (IntVec3 cell) => new IntVec3(-1 * cell.z, 0, cell.x);
		_transformationInverseFuncs[2] = (IntVec3 cell) => new IntVec3(-1 * cell.x, 0, -1 * cell.z);
		_transformationInverseFuncs[3] = (IntVec3 cell) => new IntVec3(cell.z, 0, -1 * cell.x);
		_transformationFuncsV3 = new Func<Vector3, Vector3>[4];
		_transformationFuncsV3[0] = (Vector3 cell) => cell;
		_transformationFuncsV3[1] = (Vector3 cell) => new Vector3(cell.z, 0f, -1f * cell.x);
		_transformationFuncsV3[2] = (Vector3 cell) => new Vector3(-1f * cell.x, 0f, -1f * cell.z);
		_transformationFuncsV3[3] = (Vector3 cell) => new Vector3(-1f * cell.z, 0f, cell.x);
		_transformationInverseFuncsV3 = new Func<Vector3, Vector3>[4];
		_transformationInverseFuncsV3[0] = (Vector3 cell) => cell;
		_transformationInverseFuncsV3[1] = (Vector3 cell) => new Vector3(-1f * cell.z, 0f, cell.x);
		_transformationInverseFuncsV3[2] = (Vector3 cell) => new Vector3(-1f * cell.x, 0f, -1f * cell.z);
		_transformationInverseFuncsV3[3] = (Vector3 cell) => new Vector3(cell.z, 0f, -1f * cell.x);
	}

	private static bool IsValid(Vector3 point)
	{
		return point.y >= 0f;
	}

	private static float GetSlope(Vector3 point)
	{
		return (2f * point.z - 1f) / (2f * point.x);
	}

	private static int GetQurator(IntVec3 cell)
	{
		int x = cell.x;
		int z = cell.z;
		if (x > 0 && Math.Abs(z) < x)
		{
			return 0;
		}
		if (x < 0 && Math.Abs(z) < Math.Abs(x))
		{
			return 2;
		}
		if (z > 0 && Math.Abs(x) <= z)
		{
			return 3;
		}
		return 1;
	}

	private static void TryWeightedScan(CastRequest request)
	{
		int cellsScanned = 0;
		WallGrid grid = request.grid;
		if (grid == null || request.map == null || request.setAction == null)
		{
			if (grid == null)
			{
				Log.Error($"Wall grid not found for {request.map} with cast center {request.source}");
			}
			return;
		}
		List<VisibleRow> rowQueue = new List<VisibleRow>();
		rowQueue.Add(request.firstRow);
		float coverMinDist = Maths.Min(Maths.Max((float)request.firstRow.maxDepth / 3f, 4f), 8f);
		float coverBlockInc = 1f / (float)Maths.Max(request.firstRow.maxDepth, 1);
		while (rowQueue.Count > 0)
		{
			VisibleRow row = rowQueue.Pop();
			if (row.depth > row.maxDepth || (float)row.visibilityCarry <= 1E-05f)
			{
				continue;
			}
			Vector3 lastCell = InvalidOffset;
			bool lastIsWall = false;
			bool lastIsCover = false;
			float lastFill = 0f;
			int lastFillNum = 0;
			int lastNextIndex = 0;
			row.Tiles(request.buffer);
			VisibleRow nextRow;
			for (int i = 0; i < request.buffer.Count; i++)
			{
				Vector3 offset = request.buffer[i];
				FillCategory fill = FillCategory.None;
				IntVec3 cell = request.source + row.Transform(offset.ToIntVec3());
				bool isWall = !cell.InBounds(request.map) || (fill = grid.GetFillCategory(cell)) == FillCategory.Full;
				bool process = true;
				if (!isWall && (i == 0 || i - lastNextIndex == 1 || lastIsWall))
				{
					IntVec3 temp = request.source + row.Transform(offset.ToIntVec3() + Back);
					if (temp.InBounds(request.map) && grid.GetFillCategory(temp) == FillCategory.Full)
					{
						temp = request.source + row.Transform(offset.ToIntVec3() + new IntVec3(0, 0, (offset.z < 0f) ? 1 : (-1)));
						if (temp.InBounds(request.map) && grid.GetFillCategory(temp) == FillCategory.Full)
						{
							isWall = true;
							process = false;
							fill = FillCategory.Full;
						}
					}
				}
				bool isCover = !isWall && fill == FillCategory.Partial;
				if (process && (isWall || (offset.z >= (float)row.depth * row.startSlope && offset.z <= (float)row.depth * row.endSlope)))
				{
					request.setAction(cell, row.visibilityCarry, row.depth, row.blockChance);
				}
				if (isCover)
				{
					if (row.visibilityCarry >= request.carryLimit)
					{
						isCover = false;
						isWall = true;
					}
					else
					{
						lastFill += grid[cell];
						lastFillNum++;
					}
				}
				if (IsValid(lastCell))
				{
					if (lastIsWall == isWall)
					{
						if (isCover != lastIsCover)
						{
							nextRow = row.Next();
							nextRow.endSlope = GetSlope(offset);
							if ((float)row.depth > coverMinDist)
							{
								if (lastIsCover)
								{
									nextRow.blockChance += Maths.Min((1f - row.blockChance) * lastFill / (float)lastFillNum, 1f);
									nextRow.visibilityCarry++;
								}
								else
								{
									nextRow.blockChance = Maths.Max(nextRow.blockChance - coverBlockInc, 0f);
								}
							}
							rowQueue.Add(nextRow);
							lastNextIndex = i;
							row.startSlope = GetSlope(offset);
						}
					}
					else if (!isWall && lastIsWall)
					{
						row.startSlope = GetSlope(offset);
					}
					else if (isWall && !lastIsWall)
					{
						nextRow = row.Next();
						nextRow.endSlope = GetSlope(offset);
						if ((float)row.depth > coverMinDist)
						{
							if (lastIsCover)
							{
								nextRow.blockChance += Maths.Min((1f - row.blockChance) * lastFill / (float)lastFillNum, 1f);
								nextRow.visibilityCarry++;
							}
							else
							{
								nextRow.blockChance = Maths.Max(nextRow.blockChance - coverBlockInc, 0f);
							}
						}
						lastNextIndex = i;
						rowQueue.Add(nextRow);
					}
				}
				cellsScanned++;
				lastCell = offset;
				lastIsWall = isWall;
				lastIsCover = isCover;
			}
			if (!(lastCell.y >= 0f) || lastIsWall)
			{
				continue;
			}
			nextRow = row.Next();
			if ((float)row.depth > coverMinDist)
			{
				if (lastIsCover)
				{
					nextRow.blockChance += Maths.Min((1f - row.blockChance) * lastFill / (float)lastFillNum, 1f);
					nextRow.visibilityCarry++;
				}
				else
				{
					nextRow.blockChance = Maths.Max(nextRow.blockChance - coverBlockInc, 0f);
				}
			}
			rowQueue.Add(nextRow);
		}
	}

	private static void TryVisibilityScan(CastRequest request)
	{
		int cellsScanned = 0;
		WallGrid grid = request.grid;
		if (grid == null)
		{
			Log.Error($"Wall grid not found for {request.map} with cast center {request.source}");
			return;
		}
		List<VisibleRow> rowQueue = new List<VisibleRow>();
		rowQueue.Add(request.firstRow);
		while (rowQueue.Count > 0)
		{
			VisibleRow row = rowQueue.Pop();
			if (row.depth > row.maxDepth)
			{
				continue;
			}
			Vector3 lastCell = InvalidOffset;
			bool lastIsWall = false;
			int lastNextIndex = 0;
			row.Tiles(request.buffer);
			for (int i = 0; i < request.buffer.Count; i++)
			{
				Vector3 offset = request.buffer[i];
				IntVec3 cell = request.source + row.Transform(offset.ToIntVec3());
				bool isWall = !cell.InBounds(request.map) || !grid.CanBeSeenOver(cell);
				bool process = true;
				if (!isWall && (i == 0 || i - lastNextIndex == 1 || lastIsWall))
				{
					IntVec3 temp = request.source + row.Transform(offset.ToIntVec3() + Back);
					if (temp.InBounds(request.map) && grid.GetFillCategory(temp) == FillCategory.Full)
					{
						temp = request.source + row.Transform(offset.ToIntVec3() + new IntVec3(0, 0, (offset.z < 0f) ? 1 : (-1)));
						if (temp.InBounds(request.map) && grid.GetFillCategory(temp) == FillCategory.Full)
						{
							process = false;
							isWall = true;
						}
					}
				}
				if (process && (isWall || (offset.z >= (float)row.depth * row.startSlope && offset.z <= (float)row.depth * row.endSlope)))
				{
					request.setAction(cell, 1, row.depth, row.blockChance);
				}
				if (IsValid(lastCell))
				{
					if (!isWall && lastIsWall)
					{
						row.startSlope = GetSlope(offset);
					}
					else if (isWall && !lastIsWall)
					{
						VisibleRow nextRow = row.Next();
						nextRow.endSlope = GetSlope(offset);
						rowQueue.Add(nextRow);
						lastNextIndex = i;
					}
				}
				cellsScanned++;
				lastCell = offset;
				lastIsWall = isWall;
			}
			if (lastCell.y >= 0f && !lastIsWall)
			{
				rowQueue.Add(row.Next());
			}
		}
	}

	private static void TryCastVisibility(float startSlope, float endSlope, int quartor, int maxDepth, int carryLimit, IntVec3 source, Map map, Action<IntVec3, int, int, float> setAction, List<Vector3> buffer)
	{
		TryCast(TryVisibilityScan, startSlope, endSlope, quartor, maxDepth, carryLimit, source, map, setAction, buffer);
	}

	private static void TryCastWeighted(float startSlope, float endSlope, int quartor, int maxDepth, int carryLimit, IntVec3 source, Map map, Action<IntVec3, int, int, float> setAction, List<Vector3> buffer)
	{
		TryCast(TryWeightedScan, startSlope, endSlope, quartor, maxDepth, carryLimit, source, map, setAction, buffer);
	}

	private static void TryCastVisibilitySimple(float startSlope, float endSlope, int quartor, int maxDepth, int carryLimit, IntVec3 source, Map map, Action<IntVec3, int, int, float> setAction, List<Vector3> buffer)
	{
		TryCastSimple(TryVisibilityScan, startSlope, endSlope, quartor, maxDepth, carryLimit, source, map, setAction, buffer);
	}

	private static void TryCastWeightedSimple(float startSlope, float endSlope, int quartor, int maxDepth, int carryLimit, IntVec3 source, Map map, Action<IntVec3, int, int, float> setAction, List<Vector3> buffer)
	{
		TryCastSimple(TryWeightedScan, startSlope, endSlope, quartor, maxDepth, carryLimit, source, map, setAction, buffer);
	}

	private static void TryCast(Action<CastRequest> castAction, float startSlope, float endSlope, int quartor, int maxDepth, int carryLimit, IntVec3 source, Map map, Action<IntVec3, int, int, float> setAction, List<Vector3> buffer)
	{
		if (endSlope > 1f || startSlope < -1f || startSlope > endSlope)
		{
			throw new InvalidOperationException($"CE: Scan quartor {quartor} endSlope and start slop must be between (-1, 1) but got start:{startSlope}\tend:{endSlope}");
		}
		WallGrid grid = map.GetComponent<WallGrid>();
		if (grid == null)
		{
			Log.Error($"Wall grid not found for {map} with cast center {source}");
			return;
		}
		buffer.Clear();
		IntVec3 coverLoc = source + _transformationFuncs[quartor](new IntVec3(1, 0, 0));
		if (coverLoc.InBounds(map) && grid.GetFillCategory(coverLoc) == FillCategory.Full)
		{
			IntVec3 rightUpper = source + _transformationFuncs[quartor](new IntVec3(1, 0, -1));
			IntVec3 rightLower = source + _transformationFuncs[quartor](new IntVec3(0, 0, -1));
			bool rightBlocked = !rightUpper.InBounds(map) || grid.GetFillCategory(rightUpper) == FillCategory.Full || !rightLower.InBounds(map) || grid.GetFillCategory(rightLower) == FillCategory.Full;
			IntVec3 leftUpper = source + _transformationFuncs[quartor](new IntVec3(1, 0, 1));
			IntVec3 leftLower = source + _transformationFuncs[quartor](new IntVec3(0, 0, 1));
			bool leftBlocked = !leftUpper.InBounds(map) || grid.GetFillCategory(leftUpper) == FillCategory.Full || !leftLower.InBounds(map) || grid.GetFillCategory(leftLower) == FillCategory.Full;
			if (rightBlocked != leftBlocked || (!leftBlocked && !rightBlocked))
			{
				if (!leftBlocked)
				{
					CastRequest requestLeft = new CastRequest();
					VisibleRow arcLeft = VisibleRow.First;
					arcLeft.startSlope = ((!Finder.Settings.LeanCE_Enabled) ? startSlope : (-1f / (float)Maths.Max(maxDepth, 64)));
					arcLeft.endSlope = endSlope;
					arcLeft.visibilityCarry = 1;
					arcLeft.maxDepth = maxDepth - 1;
					arcLeft.quartor = quartor;
					arcLeft.visible = true;
					requestLeft.firstRow = arcLeft;
					requestLeft.grid = grid;
					requestLeft.carryLimit = carryLimit;
					requestLeft.map = map;
					requestLeft.source = leftLower;
					requestLeft.buffer = buffer;
					requestLeft.setAction = setAction;
					castAction(requestLeft);
				}
				if (!rightBlocked)
				{
					CastRequest requestRight = new CastRequest();
					VisibleRow arcRight = VisibleRow.First;
					arcRight.startSlope = startSlope;
					arcRight.endSlope = ((!Finder.Settings.LeanCE_Enabled) ? endSlope : (1f / (float)Maths.Max(maxDepth, 64)));
					arcRight.visibilityCarry = 1;
					arcRight.maxDepth = maxDepth - 1;
					arcRight.quartor = quartor;
					arcRight.visible = true;
					requestRight.firstRow = arcRight;
					requestRight.grid = grid;
					requestRight.carryLimit = carryLimit;
					requestRight.map = map;
					requestRight.source = rightLower;
					requestRight.setAction = setAction;
					requestRight.buffer = buffer;
					castAction(requestRight);
				}
			}
		}
		else
		{
			CastRequest request = new CastRequest();
			VisibleRow arc = VisibleRow.First;
			arc.startSlope = startSlope;
			arc.endSlope = endSlope;
			arc.visibilityCarry = 1;
			arc.maxDepth = maxDepth;
			arc.visible = true;
			arc.quartor = quartor;
			request.firstRow = arc;
			request.grid = grid;
			request.carryLimit = carryLimit;
			request.map = map;
			request.source = source;
			request.setAction = setAction;
			request.buffer = buffer;
			castAction(request);
		}
	}

	private static void TryCastSimple(Action<CastRequest> castAction, float startSlope, float endSlope, int quartor, int maxDepth, int carryLimit, IntVec3 source, Map map, Action<IntVec3, int, int, float> setAction, List<Vector3> buffer)
	{
		WallGrid grid = map.GetComponent<WallGrid>();
		if (grid == null)
		{
			Log.Error($"Wall grid not found for {map} with cast center {source}");
			return;
		}
		buffer.Clear();
		CastRequest request = new CastRequest();
		VisibleRow arc = VisibleRow.First;
		arc.startSlope = startSlope;
		arc.endSlope = endSlope;
		arc.visibilityCarry = 1;
		arc.maxDepth = maxDepth;
		arc.quartor = quartor;
		arc.visible = true;
		request.firstRow = arc;
		request.grid = grid;
		request.carryLimit = carryLimit;
		request.map = map;
		request.source = source;
		request.setAction = setAction;
		request.buffer = buffer;
		castAction(request);
	}

	private static IntVec3 GetBaseOffset(int quartor)
	{
		if (quartor != 0 && quartor != 2)
		{
			return _offsetH;
		}
		return _offsetV;
	}

	private static int GetNextQuartor(int quartor)
	{
		return (quartor + 1) % 4;
	}

	private static int GetPreviousQuartor(int quartor)
	{
		if (quartor - 1 >= 0)
		{
			return quartor - 1;
		}
		return 3;
	}

	public static void CastWeighted(Map map, IntVec3 source, Action<IntVec3, int, int, float> setAction, int radius, List<Vector3> buffer)
	{
		Cast(map, TryCastWeighted, setAction, source, radius, 5, buffer);
	}

	public static void CastWeighted(Map map, IntVec3 source, Action<IntVec3, int, int, float> setAction, int radius, int carryLimit, List<Vector3> buffer)
	{
		Cast(map, TryCastWeighted, setAction, source, radius, carryLimit, buffer);
	}

	public static void CastVisibility(Map map, IntVec3 source, Action<IntVec3, int> action, int radius, List<Vector3> buffer)
	{
		Cast(map, TryCastVisibility, delegate(IntVec3 cell, int _, int dist, float ignore)
		{
			action(cell, dist);
		}, source, radius, 5, buffer);
	}

	private static void Cast(Map map, Action<float, float, int, int, int, IntVec3, Map, Action<IntVec3, int, int, float>, List<Vector3>> castingAction, Action<IntVec3, int, int, float> action, IntVec3 source, int radius, int carryLimit, List<Vector3> buffer)
	{
		for (int i = 0; i < 4; i++)
		{
			castingAction(-1f, 1f, i, radius, carryLimit, source, map, action, buffer);
		}
	}

	public static void CastVisibility(Map map, IntVec3 source, Vector3 direction, Action<IntVec3, int> action, float radius, float baseWidth, List<Vector3> buffer)
	{
		Cast(map, TryCastVisibilitySimple, delegate(IntVec3 cell, int _, int dist, float ignore)
		{
			action(cell, dist);
		}, source, (source.ToVector3() + direction.normalized * radius).ToIntVec3(), baseWidth, 5, buffer);
	}

	public static void CastWeighted(Map map, IntVec3 source, Vector3 direction, Action<IntVec3, int, int, float> action, float range, float baseWidth, int carryLimit, List<Vector3> buffer)
	{
		Cast(map, TryCastWeightedSimple, action, source, (source.ToVector3() + direction.normalized * range).ToIntVec3(), baseWidth, carryLimit, buffer);
	}

	private static void Cast(Map map, Action<float, float, int, int, int, IntVec3, Map, Action<IntVec3, int, int, float>, List<Vector3>> castingAction, Action<IntVec3, int, int, float> setAction, IntVec3 source, IntVec3 target, float baseWidth, int carryLimit, List<Vector3> buffer)
	{
		int quartor = GetQurator(target - source);
		Vector3 relTarget = _transformationInverseFuncsV3[quartor]((target - source).ToVector3());
		Vector3 relDir = relTarget.normalized;
		Vector3 relStart = relTarget + new Vector3(relDir.y, 0f, 0f - relDir.x) * baseWidth / 2f;
		Vector3 relEnd = relTarget - new Vector3(relDir.y, 0f, 0f - relDir.x) * baseWidth / 2f;
		int maxDepth = (int)source.DistanceTo(target);
		float startSlope = GetSlope(relStart);
		float endSlope = GetSlope(relEnd);
		if (startSlope < -1f)
		{
			float slope = Maths.Max(startSlope + 2f, 0f);
			castingAction(slope, 1f, GetNextQuartor(quartor), maxDepth, carryLimit, source, map, setAction, buffer);
			startSlope = -1f;
		}
		if (endSlope > 1f)
		{
			float slope2 = Maths.Min(endSlope - 2f, 0f);
			castingAction(-1f, slope2, GetPreviousQuartor(quartor), maxDepth, carryLimit, source, map, setAction, buffer);
			endSlope = 1f;
		}
		castingAction(startSlope, endSlope, quartor, maxDepth, carryLimit, source, map, setAction, buffer);
	}
}
