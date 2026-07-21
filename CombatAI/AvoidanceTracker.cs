using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CombatAI.Compatibility;
using CombatAI.Comps;
using CombatAI.Squads;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace CombatAI;

public class AvoidanceTracker : MapComponent
{
	private struct IBucketablePawn : IBucketable
	{
		public readonly Pawn pawn;

		public readonly int bucketIndex;

		public readonly List<IntVec3> tempPath;

		public readonly List<IntVec3> tempPathSquad;

		public int BucketIndex => bucketIndex;

		public int UniqueIdNumber => pawn.thingIDNumber;

		public IBucketablePawn(Pawn pawn, int bucketIndex)
		{
			this.pawn = pawn;
			this.bucketIndex = bucketIndex;
			tempPath = new List<IntVec3>(64);
			tempPathSquad = new List<IntVec3>();
		}
	}

	public class AvoidanceReader
	{
		private readonly ulong iflags;

		private readonly ulong sflags;

		private readonly CellIndices indices;

		public IHeatGrid affliction_dmg;

		public IHeatGrid affliction_pen;

		public ITByteGrid path;

		public ITByteGrid path_squads;

		public ITByteGrid proximity;

		public ITByteGrid proximity_squads;

		public AvoidanceReader(AvoidanceTracker tracker, ulong iflags, ulong sflags)
		{
			indices = tracker.map.cellIndices;
			this.iflags = iflags;
			this.sflags = sflags;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public float GetDanger(IntVec3 cell)
		{
			return GetDanger(indices.CellToIndex(cell));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public float GetDanger(int index)
		{
			return affliction_dmg.Get(index) + affliction_pen.Get(index);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public int GetProximity(IntVec3 cell)
		{
			return GetProximity(indices.CellToIndex(cell));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public int GetProximity(int index)
		{
			return Maths.Max((int)proximity.Get(index) - (((proximity.GetFlags(index) & iflags) != 0) ? 1 : 0), (proximity_squads != null) ? ((int)proximity_squads.Get(index) - (((proximity_squads.GetFlags(index) & sflags) != 0) ? 1 : 0)) : 0, 0);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public int GetPath(IntVec3 cell)
		{
			return GetPath(indices.CellToIndex(cell));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public int GetPath(int index)
		{
			return Maths.Max((int)path.Get(index) - (((path.GetFlags(index) & iflags) != 0) ? 1 : 0), (path_squads != null) ? ((int)path_squads.Get(index) - (((path_squads.GetFlags(index) & sflags) != 0) ? 1 : 0)) : 0, 0);
		}
	}

	private readonly HashSet<IntVec3> _drawnCells = new HashSet<IntVec3>();

	private readonly List<Pawn> _removalList = new List<Pawn>();

	private readonly AsyncActions asyncActions;

	private readonly IBuckets<IBucketablePawn> buckets;

	private readonly CellFlooder flooder;

	public IHeatGrid affliction_dmg;

	public IHeatGrid affliction_pen;

	public ITByteGrid path;

	public ITByteGrid path_squads;

	public ITByteGrid proximity;

	public ITByteGrid proximity_squads;

	public ITByteGrid shootLine;

	private bool wait;

	public AvoidanceTracker(Map map)
		: base(map)
	{
		path = new ITByteGrid(map);
		path_squads = new ITByteGrid(map);
		proximity = new ITByteGrid(map);
		proximity_squads = new ITByteGrid(map);
		shootLine = new ITByteGrid(map);
		buckets = new IBuckets<IBucketablePawn>(30);
		flooder = new CellFlooder(map);
		affliction_dmg = new IHeatGrid(map, 60, 64, 6f);
		affliction_pen = new IHeatGrid(map, 60, 64, 6f);
		asyncActions = new AsyncActions();
	}

	public override void FinalizeInit()
	{
		base.FinalizeInit();
		asyncActions.Start();
	}

	public override void MapComponentUpdate()
	{
		base.MapComponentUpdate();
		asyncActions.ExecuteMainThreadActions();
		if (wait)
		{
			return;
		}
		_removalList.Clear();
		List<IBucketablePawn> items = buckets.Next();
		for (int i = 0; i < items.Count; i++)
		{
			IBucketablePawn item = items[i];
			if (!Valid(item.pawn))
			{
				_removalList.Add(item.pawn);
			}
			else if (!item.pawn.Downed && GenTicks.TicksGame - NeedCompat.GetLastRestTick(item.pawn.needs?.rest) >= 30)
			{
				TryCastProximity(item.pawn, IntVec3.Invalid);
				if (PawnPathCompatExtras.IsPawnMoving(item.pawn))
				{
					TryCastPath(item);
				}
			}
		}
		for (int j = 0; j < _removalList.Count; j++)
		{
			DeRegister(_removalList[j]);
		}
		if (buckets.Index == 0)
		{
			wait = true;
			asyncActions.EnqueueOffThreadAction(delegate
			{
				proximity.NextCycle();
				proximity_squads.NextCycle();
				path.NextCycle();
				path_squads.NextCycle();
				wait = false;
			});
		}
	}

	public override void MapComponentTick()
	{
		base.MapComponentTick();
		if (Finder.Settings.Debug_DrawAvoidanceGrid_Proximity)
		{
			if (Find.Selector.SelectedPawns.NullOrEmpty())
			{
				IntVec3 center = UI.MouseMapPosition().ToIntVec3();
				if (center.InBounds(map))
				{
					for (int i = center.x - 64; i < center.x + 64; i++)
					{
						for (int j = center.z - 64; j < center.z + 64; j++)
						{
							IntVec3 cell = new IntVec3(i, 0, j);
							if (cell.InBounds(map))
							{
								int value = Maths.Max(path_squads.Get(cell), path.Get(cell)) + Maths.Max(proximity_squads.Get(cell), proximity.Get(cell));
								if (value > 0)
								{
									map.debugDrawer.FlashCell(cell, Mathf.Clamp((float)value / 10f, 0f, 0.99f), $"{Maths.Max(path_squads.Get(cell), path.Get(cell))} {Maths.Max(proximity_squads.Get(cell), proximity.Get(cell))}", 15);
								}
							}
						}
					}
				}
			}
			else
			{
				_drawnCells.Clear();
				foreach (Pawn pawn in Find.Selector.SelectedPawns)
				{
					TryGetReader(pawn, out var reader);
					if (reader == null)
					{
						continue;
					}
					IntVec3 center2 = pawn.Position;
					if (!center2.InBounds(map))
					{
						continue;
					}
					for (int k = center2.x - 64; k < center2.x + 64; k++)
					{
						for (int l = center2.z - 64; l < center2.z + 64; l++)
						{
							IntVec3 cell2 = new IntVec3(k, 0, l);
							if (cell2.InBounds(map) && !_drawnCells.Contains(cell2))
							{
								_drawnCells.Add(cell2);
								int value2 = reader.GetPath(cell2) + reader.GetProximity(cell2);
								if (value2 > 0)
								{
									map.debugDrawer.FlashCell(cell2, Mathf.Clamp((float)value2 / 10f, 0f, 0.99f), $"{reader.GetPath(cell2)} {reader.GetProximity(cell2)}", 15);
								}
							}
						}
					}
				}
			}
		}
		if (!Finder.Settings.Debug_DrawAvoidanceGrid_Danger)
		{
			return;
		}
		IntVec3 center3 = UI.MouseMapPosition().ToIntVec3();
		if (!center3.InBounds(map))
		{
			return;
		}
		for (int m = center3.x - 64; m < center3.x + 64; m++)
		{
			for (int n = center3.z - 64; n < center3.z + 64; n++)
			{
				IntVec3 cell3 = new IntVec3(m, 0, n);
				if (cell3.InBounds(map))
				{
					float value3 = affliction_pen.Get(cell3) + affliction_dmg.Get(cell3);
					if (value3 > 0f)
					{
						map.debugDrawer.FlashCell(cell3, Mathf.Clamp(value3 / 32f, 0f, 0.99f), $"{Math.Round(affliction_pen.Get(cell3), 1)} {Math.Round(affliction_dmg.Get(cell3), 1)}", 15);
					}
				}
			}
		}
	}

	public bool TryGetReader(Pawn pawn, out AvoidanceReader reader)
	{
		reader = null;
		if (buckets.ContainsId(pawn.thingIDNumber))
		{
			reader = new AvoidanceReader(this, pawn.GetThingFlags(), pawn.GetThingFlags());
			reader.proximity = proximity;
			reader.path = path;
			if (!pawn.Faction.IsPlayerSafe())
			{
				reader.path_squads = path_squads;
				reader.proximity_squads = proximity_squads;
			}
			reader.affliction_dmg = affliction_dmg;
			reader.affliction_pen = affliction_pen;
			return true;
		}
		return false;
	}

	public void Register(Pawn pawn)
	{
		if (buckets.ContainsId(pawn.thingIDNumber))
		{
			buckets.RemoveId(pawn.thingIDNumber);
		}
		if (Valid(pawn))
		{
			buckets.Add(new IBucketablePawn(pawn, pawn.thingIDNumber % buckets.numBuckets));
		}
	}

	public override void MapRemoved()
	{
		asyncActions.Kill();
		buckets.Release();
		base.MapRemoved();
	}

	public void DeRegister(Pawn pawn)
	{
		buckets.RemoveId(pawn.thingIDNumber);
	}

	public void Notify_Injury(Pawn pawn, DamageInfo dinfo)
	{
		IntVec3 loc = pawn.Position;
		asyncActions.EnqueueOffThreadAction(delegate
		{
			flooder.Flood(loc, delegate(CellFlooder.Node node)
			{
				float num = Maths.Max(1f - node.dist / 5.656854f, 0.25f);
				affliction_dmg.Push(node.cell, dinfo.Amount * num);
				affliction_pen.Push(node.cell, dinfo.ArmorPenetrationInt * num);
			}, null, null, 30, 25, passThroughDoors: true);
		});
	}

	public void Notify_Death(Pawn pawn, IntVec3 cell)
	{
	}

	public void Notify_PathFound(Pawn pawn, PawnPath path)
	{
	}

	public void Notify_CoverPositionSelected(Pawn pawn, IntVec3 cell)
	{
	}

	private void TryCastProximity(Pawn pawn, IntVec3 dest)
	{
		IntVec3 orig = pawn.Position;
		ulong flags = pawn.GetThingFlags();
		Pawn_PathFollower pather = pawn.pather;
		if (pather != null && pather.MovingNow)
		{
			if (!dest.IsValid)
			{
				IntVec3 ıntVec = (dest = pawn.pather.Destination.Cell);
				if (!ıntVec.IsValid)
				{
					goto IL_008b;
				}
			}
			asyncActions.EnqueueOffThreadAction(delegate
			{
				proximity.Next();
				proximity_squads.Next();
				flooder.Flood(orig, delegate(CellFlooder.Node node)
				{
					proximity.Set(node.cell, 1, flags);
				}, null, null, 4, 9, passThroughDoors: true);
				flooder.Flood(dest, delegate(CellFlooder.Node node)
				{
					proximity.Set(node.cell, 1, flags);
				}, null, null, 4, 9, passThroughDoors: true);
			});
			return;
		}
		goto IL_008b;
		IL_008b:
		asyncActions.EnqueueOffThreadAction(delegate
		{
			proximity.Next();
			flooder.Flood(orig, delegate(CellFlooder.Node node)
			{
				proximity.Set(node.cell, 1, flags);
			}, null, null, 4, 9, passThroughDoors: true);
		});
	}

	private void TryCastPath(IBucketablePawn item, PawnPath pawnPath = null)
	{
		Pawn pawn = item.pawn;
		if (pawnPath == null)
		{
			pawnPath = pawn.pather?.curPath;
		}
		if (pawnPath?.GetNodes() == null || pawnPath.GetCurNodeIndex() <= 5)
		{
			return;
		}
		ulong flags = pawn.GetThingFlags();
		List<IntVec3> cells = item.tempPath;
		List<IntVec3> cells2 = item.tempPathSquad;
		cells.Clear();
		cells2.Clear();
		int curIndex = pawnPath.GetCurNodeIndex();
		int index = Maths.Max(curIndex - 90, 0);
		int limit = Maths.Min(index + 80, curIndex + 1);
		for (int i = index; i < limit; i++)
		{
			cells.Add(pawnPath.GetNodes()[i]);
		}
		if (cells.Count == 0)
		{
			return;
		}
		int width = Finder.Settings.Pathfinding_SquadPathWidth;
		ulong sflags = flags;
		ThingComp_CombatAI comp = pawn.AI();
		Squad squad = null;
		if (comp != null)
		{
			squad = comp.squad;
			if (squad != null)
			{
				width = Maths.Max(width, squad.members.Count);
				sflags = squad.GetSquadFlags();
			}
		}
		WallGrid walls = map.GetComp_Fast<WallGrid>();
		asyncActions.EnqueueOffThreadAction(delegate
		{
			if (walls != null)
			{
				path.Next();
				path_squads.Next();
				IntVec3 ıntVec = cells[0];
				for (int j = 1; j < cells.Count; j++)
				{
					IntVec3 ıntVec2 = cells[j];
					int num = Math.Sign(ıntVec.x - ıntVec2.x);
					int num2 = Math.Sign(ıntVec.z - ıntVec2.z);
					int num3 = 1;
					IntVec3 ıntVec3;
					IntVec3 ıntVec4;
					if (num == 0)
					{
						ıntVec3 = new IntVec3(-1, 0, 0);
						ıntVec4 = new IntVec3(1, 0, 0);
					}
					else if (num2 == 0)
					{
						ıntVec3 = new IntVec3(0, 0, -1);
						ıntVec4 = new IntVec3(0, 0, 1);
					}
					else
					{
						ıntVec3 = new IntVec3(num, 0, 0);
						ıntVec4 = new IntVec3(0, 0, num2);
					}
					IntVec3 ıntVec5 = ıntVec2 + ıntVec3;
					IntVec3 ıntVec6 = ıntVec2 + ıntVec4;
					if (!ıntVec5.InBounds(map) || walls.GetFillCategory(ıntVec5) == FillCategory.Full)
					{
						num3++;
					}
					if (!ıntVec6.InBounds(map) || walls.GetFillCategory(ıntVec6) == FillCategory.Full)
					{
						num3++;
					}
					path.Set(ıntVec5, (byte)num3, flags);
					path.Set(ıntVec6, (byte)num3, flags);
					path.Set(ıntVec2, (byte)num3, flags);
					ıntVec = ıntVec2;
					if (sflags != 0L)
					{
						cells2.Clear();
						for (int k = 2; k <= width; k++)
						{
							IntVec3 ıntVec7 = ıntVec2 + ıntVec3 * k;
							if (!ıntVec7.InBounds(map) || walls.GetFillCategory(ıntVec7) == FillCategory.Full)
							{
								num3++;
							}
							IntVec3 ıntVec8 = ıntVec2 + ıntVec4 * k;
							if (!ıntVec8.InBounds(map) || walls.GetFillCategory(ıntVec8) == FillCategory.Full)
							{
								num3++;
							}
							cells2.Add(ıntVec8);
							cells2.Add(ıntVec7);
						}
						for (int l = 0; l < cells2.Count; l++)
						{
							path_squads.Set(cells2[l], (byte)num3, sflags);
						}
						path_squads.Set(ıntVec5, (byte)num3, flags);
						path_squads.Set(ıntVec6, (byte)num3, flags);
						path_squads.Set(ıntVec2, (byte)num3, flags);
					}
				}
				cells.Clear();
				cells2.Clear();
			}
		});
	}

	private void TryCastShootLine(Pawn pawn)
	{
	}

	private bool Valid(Pawn pawn)
	{
		if (!pawn.Destroyed && pawn.Spawned && !pawn.Dead)
		{
			if (!pawn.RaceProps.Humanlike)
			{
				return pawn.RaceProps.IsMechanoid;
			}
			return true;
		}
		return false;
	}
}
