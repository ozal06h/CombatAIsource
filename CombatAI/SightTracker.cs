using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CombatAI.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace CombatAI;

public class SightTracker : MapComponent
{
	public class SightReader
	{
		private readonly CellIndices indices;

		public ArmorReport armor;

		public readonly ITSignalGrid[] friendlies;

		public readonly ITRegionGrid[] friendlies_regions;

		public readonly ITSignalGrid[] hostiles;

		public readonly ITRegionGrid[] hostiles_regions;

		public readonly ITSignalGrid[] neutrals;

		private readonly SightGrid[] hSight;

		private readonly SightGrid[] fSight;

		private readonly SightGrid[] nSight;

		private readonly bool readerIsPlayer;

		public SightTracker Tracker { get; }

		public Map Map
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get;
		}

		public SightReader(SightTracker tracker, SightGrid[] friendlies, SightGrid[] hostiles, SightGrid[] neutrals)
		{
			Tracker = tracker;
			Map = tracker.map;
			indices = tracker.map.cellIndices;
			hSight = hostiles;
			this.hostiles = new ITSignalGrid[hostiles.Length];
			hostiles_regions = new ITRegionGrid[hostiles.Length];
			for (int i = 0; i < hostiles.Length; i++)
			{
				this.hostiles[i] = hostiles[i].grid;
				hostiles_regions[i] = hostiles[i].grid_regions;
			}
			fSight = friendlies;
			this.friendlies = new ITSignalGrid[friendlies.Length];
			friendlies_regions = new ITRegionGrid[friendlies.Length];
			for (int j = 0; j < friendlies.Length; j++)
			{
				this.friendlies[j] = friendlies[j].grid;
				friendlies_regions[j] = friendlies[j].grid_regions;
			}
			nSight = neutrals;
			this.neutrals = new ITSignalGrid[neutrals.Length];
			for (int k = 0; k < neutrals.Length; k++)
			{
				this.neutrals[k] = neutrals[k].grid;
			}
			bool _isPlayer = false;
			for (int l = 0; l < friendlies.Length; l++)
			{
				if (friendlies[l] != null && friendlies[l].playerAlliance)
				{
					_isPlayer = true;
					break;
				}
			}
			readerIsPlayer = _isPlayer;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public float GetThreat(IntVec3 cell)
		{
			return GetThreat(indices.CellToIndex(cell));
		}

		public float GetThreat(int index)
		{
			MetaCombatAttribute attributes = GetMetaAttributes(index);
			if ((attributes & armor.weaknessAttributes) != MetaCombatAttribute.None)
			{
				return 2f;
			}
			if (!Mod_CE.active)
			{
				return (armor.createdAt != 0) ? Mathf.Clamp01(2f * Maths.Max(GetBlunt(index) / (armor.Blunt + 0.001f), GetSharp(index) / (armor.Sharp + 0.001f), 0f)) : 0f;
			}
			return (armor.createdAt != 0) ? Mathf.Clamp01(Maths.Max(GetBlunt(index) / (armor.Blunt + 0.001f), GetSharp(index) / (armor.Sharp + 0.001f), 0f)) : 0f;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public float GetBlunt(IntVec3 cell)
		{
			return GetBlunt(indices.CellToIndex(cell));
		}

		public float GetBlunt(int index)
		{
			float value = 0f;
			for (int i = 0; i < hostiles.Length; i++)
			{
				value += hostiles[i].GetBlunt(index);
			}
			return value;
		}

		public int GetEnemyAvailability(IntVec3 cell)
		{
			return GetEnemyAvailability(indices.CellToIndex(cell));
		}

		public int GetEnemyAvailability(int index)
		{
			int value = 0;
			for (int i = 0; i < hostiles.Length; i++)
			{
				value += hostiles[i].GetAvailability(index);
			}
			return value;
		}

		public int GetFriendlyAvailability(IntVec3 cell)
		{
			return GetFriendlyAvailability(indices.CellToIndex(cell));
		}

		public int GetFriendlyAvailability(int index)
		{
			int value = 0;
			for (int i = 0; i < friendlies.Length; i++)
			{
				value += friendlies[i].GetAvailability(index);
			}
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public float GetSharp(IntVec3 cell)
		{
			return GetSharp(indices.CellToIndex(cell));
		}

		public float GetSharp(int index)
		{
			float value = 0f;
			for (int i = 0; i < hostiles.Length; i++)
			{
				value += hostiles[i].GetSharp(index);
			}
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public MetaCombatAttribute GetMetaAttributes(IntVec3 cell)
		{
			return GetMetaAttributes(indices.CellToIndex(cell));
		}

		public MetaCombatAttribute GetMetaAttributes(int index)
		{
			MetaCombatAttribute value = MetaCombatAttribute.None;
			for (int i = 0; i < hostiles.Length; i++)
			{
				value |= hostiles[i].GetCombatAttributesAt(index);
			}
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public int GetRegionAbsVisibilityToEnemies(Region region)
		{
			if (region != null)
			{
				int value = 0;
				for (int i = 0; i < hostiles_regions.Length; i++)
				{
					value += hostiles_regions[i].GetSignalNumByRegion(region);
				}
				return value;
			}
			return 0;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public int GetRegionAbsVisibilityToFriendlies(Region region)
		{
			if (region != null)
			{
				int value = 0;
				for (int i = 0; i < friendlies_regions.Length; i++)
				{
					value += friendlies_regions[i].GetSignalNumByRegion(region);
				}
				return value;
			}
			return 0;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public float GetAbsVisibilityToNeutrals(IntVec3 cell)
		{
			return GetAbsVisibilityToNeutrals(indices.CellToIndex(cell));
		}

		public float GetAbsVisibilityToNeutrals(int index)
		{
			float value = 0f;
			for (int i = 0; i < neutrals.Length; i++)
			{
				value += (float)neutrals[i].GetSignalNum(index);
			}
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public float GetAbsVisibilityToEnemies(IntVec3 cell)
		{
			return GetAbsVisibilityToEnemies(indices.CellToIndex(cell));
		}

		public float GetAbsVisibilityToEnemies(int index)
		{
			float value = 0f;
			for (int i = 0; i < hostiles.Length; i++)
			{
				value += (float)hostiles[i].GetSignalNum(index);
			}
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public IntVec3 GetNearestEnemy(int index)
		{
			return GetNearestEnemy(indices.IndexToCell(index));
		}

		public IntVec3 GetNearestEnemy(IntVec3 pos)
		{
			IntVec3 result = IntVec3.Invalid;
			int min = 998001;
			for (int i = 0; i < hostiles.Length; i++)
			{
				IntVec3 cell = hostiles[i].GetNearestSourceAt(pos);
				if (cell.IsValid)
				{
					int dist = cell.DistanceToSquared(pos);
					if (dist < min)
					{
						min = dist;
						result = cell;
					}
				}
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public IntVec3 GetNearestEnemy(int index, List<Thing> store)
		{
			return GetNearestEnemy(indices.IndexToCell(index), store);
		}

		public IntVec3 GetNearestEnemy(IntVec3 pos, List<Thing> store)
		{
			IntVec3 result = GetNearestEnemy(pos);
			if (result.IsValid)
			{
				ulong flags = GetStaticEnemyFlags(result);
				if (flags != 0L)
				{
					for (int i = 0; i < hSight.Length; i++)
					{
						hSight[i].GetThings(flags, result, store);
					}
				}
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public float GetAbsVisibilityToFriendlies(IntVec3 cell)
		{
			return GetAbsVisibilityToFriendlies(indices.CellToIndex(cell));
		}

		public float GetAbsVisibilityToFriendlies(int index)
		{
			float value = 0f;
			for (int i = 0; i < friendlies.Length; i++)
			{
				value += (float)friendlies[i].GetSignalNum(index);
			}
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public float GetVisibilityToNeutrals(IntVec3 cell)
		{
			return GetVisibilityToNeutrals(indices.CellToIndex(cell));
		}

		public float GetVisibilityToNeutrals(int index)
		{
			float value = 0f;
			for (int i = 0; i < neutrals.Length; i++)
			{
				value += neutrals[i].GetSignalStrengthAt(index);
			}
			return value;
		}

		public void GetEnemies(IntVec3 cell, List<Thing> store)
		{
			ulong flags = GetDynamicEnemyFlags(cell);
			if (flags != 0L)
			{
				for (int i = 0; i < hSight.Length; i++)
				{
					hSight[i].GetThings(flags, cell, store);
				}
			}
		}

		public void GetFriendlies(IntVec3 cell, List<Thing> store)
		{
			ulong flags = GetDynamicFriendlyFlags(cell);
			if (flags != 0L)
			{
				for (int i = 0; i < fSight.Length; i++)
				{
					fSight[i].GetThings(flags, cell, store);
				}
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public float GetVisibilityToEnemies(IntVec3 cell)
		{
			return GetVisibilityToEnemies(indices.CellToIndex(cell));
		}

		public float GetVisibilityToEnemies(int index)
		{
			float value = 0f;
			for (int i = 0; i < hostiles.Length; i++)
			{
				value += hostiles[i].GetSignalStrengthAt(index);
			}
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public float GetVisibilityToFriendlies(IntVec3 cell)
		{
			return GetVisibilityToFriendlies(indices.CellToIndex(cell));
		}

		public float GetVisibilityToFriendlies(int index)
		{
			float value = 0f;
			for (int i = 0; i < friendlies.Length; i++)
			{
				value += friendlies[i].GetSignalStrengthAt(index);
			}
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public ulong GetStaticEnemyFlags(IntVec3 cell)
		{
			return GetStaticEnemyFlags(indices.CellToIndex(cell));
		}

		public ulong GetStaticEnemyFlags(int index)
		{
			if (readerIsPlayer && Tracker?.fogGrid != null && Tracker.fogGrid.Get(index) <= 0.001f)
			{
				return 0uL;
			}
			ulong value = 0uL;
			for (int i = 0; i < hostiles.Length; i++)
			{
				value |= hostiles[i].GetStaticFlagsAt(index);
			}
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public ulong GetDynamicEnemyFlags(IntVec3 cell)
		{
			return GetDynamicEnemyFlags(indices.CellToIndex(cell));
		}

		public ulong GetDynamicEnemyFlags(int index)
		{
			if (readerIsPlayer && Tracker?.fogGrid != null && Tracker.fogGrid.Get(index) <= 0.001f)
			{
				return 0uL;
			}
			ulong value = 0uL;
			for (int i = 0; i < hostiles.Length; i++)
			{
				value |= hostiles[i].GetDynamicFlagsAt(index);
			}
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public ulong GetStaticFriendlyFlags(IntVec3 cell)
		{
			return GetStaticFriendlyFlags(indices.CellToIndex(cell));
		}

		public ulong GetStaticFriendlyFlags(int index)
		{
			ulong value = 0uL;
			for (int i = 0; i < friendlies.Length; i++)
			{
				value |= friendlies[i].GetStaticFlagsAt(index);
			}
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public ulong GetDynamicFriendlyFlags(IntVec3 cell)
		{
			return GetDynamicFriendlyFlags(indices.CellToIndex(cell));
		}

		public ulong GetDynamicFriendlyFlags(int index)
		{
			ulong value = 0uL;
			for (int i = 0; i < friendlies.Length; i++)
			{
				value |= friendlies[i].GetDynamicFlagsAt(index);
			}
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector2 GetEnemyDirection(IntVec3 cell)
		{
			return GetEnemyDirection(indices.CellToIndex(cell));
		}

		public Vector2 GetEnemyDirection(int index)
		{
			Vector2 value = Vector2.zero;
			for (int i = 0; i < hostiles.Length; i++)
			{
				value -= hostiles[i].GetSignalDirectionAt(index);
			}
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector2 GetFriendlyDirection(IntVec3 cell)
		{
			return GetFriendlyDirection(indices.CellToIndex(cell));
		}

		public Vector2 GetFriendlyDirection(int index)
		{
			Vector2 value = Vector2.zero;
			for (int i = 0; i < friendlies.Length; i++)
			{
				value += friendlies[i].GetSignalDirectionAt(index);
			}
			return value;
		}
	}

	private readonly HashSet<IntVec3> _drawnCells = new HashSet<IntVec3>();

	private int updateCounter;

	public readonly SightGrid colonistsAndFriendlies;

	public readonly IThingsUInt64Map factionedUInt64Map;

	public readonly ITFloatGrid fogGrid;

	public readonly SightGrid insectsAndMechs;

	public readonly SightGrid raidersAndHostiles;

	public readonly SightGrid wildlife;

	public readonly IThingsUInt64Map wildUInt64Map;

	public SightTracker(Map map)
		: base(map)
	{
		fogGrid = new ITFloatGrid(map);
		colonistsAndFriendlies = new SightGrid(this, Finder.Settings.SightSettings_FriendliesAndRaiders, 0);
		colonistsAndFriendlies.gridFog = fogGrid;
		colonistsAndFriendlies.playerAlliance = true;
		colonistsAndFriendlies.trackFactions = true;
		raidersAndHostiles = new SightGrid(this, Finder.Settings.SightSettings_FriendliesAndRaiders, 1);
		raidersAndHostiles.trackFactions = true;
		insectsAndMechs = new SightGrid(this, Finder.Settings.SightSettings_MechsAndInsects, 2);
		insectsAndMechs.trackFactions = false;
		wildlife = new SightGrid(this, Finder.Settings.SightSettings_Wildlife, 3);
		wildlife.trackFactions = false;
		factionedUInt64Map = new IThingsUInt64Map();
		wildUInt64Map = new IThingsUInt64Map();
	}

	public override void FinalizeInit()
	{
		base.FinalizeInit();
		colonistsAndFriendlies.FinalizeInit();
		raidersAndHostiles.FinalizeInit();
		insectsAndMechs.FinalizeInit();
		wildlife.FinalizeInit();
	}

	public override void MapComponentUpdate()
	{
		base.MapComponentUpdate();
		updateCounter++;
		bool gamePaused = false;
		bool performanceOkay = false;
		if (Find.TickManager != null)
		{
			gamePaused = Find.TickManager.Paused;
			performanceOkay = Finder.Performance.TpsDeficit <= 5f * Find.TickManager.TickRateMultiplier;
		}
		colonistsAndFriendlies.SightGridUpdate();
		colonistsAndFriendlies.SightGridOptionalUpdate(gamePaused, performanceOkay);
		if (colonistsAndFriendlies.FactionNum > 1 || updateCounter % 3 == 0)
		{
			raidersAndHostiles.SightGridUpdate();
		}
		raidersAndHostiles.SightGridOptionalUpdate(gamePaused, performanceOkay);
		if ((!Finder.Performance.TpsCriticallyLow && colonistsAndFriendlies.FactionNum > 1) || updateCounter % 3 == 1)
		{
			insectsAndMechs.SightGridUpdate();
		}
		insectsAndMechs.SightGridOptionalUpdate(gamePaused, performanceOkay);
		wildlife.SightGridUpdate();
		if (!Finder.Performance.TpsCriticallyLow || updateCounter % 3 == 2)
		{
			wildlife.SightGridOptionalUpdate(gamePaused, performanceOkay);
		}
	}

	public override void MapComponentTick()
	{
		base.MapComponentTick();
		if ((!Finder.Settings.Debug_DrawShadowCasts && !Finder.Settings.Debug_DrawThreatCasts && !Finder.Settings.Debug_DebugAvailability) || GenTicks.TicksGame % 15 != 0)
		{
			return;
		}
		_drawnCells.Clear();
		if (!Find.Selector.SelectedPawns.NullOrEmpty())
		{
			foreach (Pawn pawn in Find.Selector.SelectedPawns)
			{
				TryGetReader(pawn, out var reader);
				reader.armor = pawn.GetArmorReport();
				if (reader == null)
				{
					continue;
				}
				if (Input.GetKey(KeyCode.LeftShift))
				{
					IntVec3 cell = reader.GetNearestEnemy(pawn.Position);
					if (cell.IsValid && cell.InBounds(map))
					{
						map.debugDrawer.FlashCell(cell, 0.99f, "XXXX", 15);
						map.debugDrawer.FlashCell(cell, 0.99f, "XXXX", 15);
					}
				}
				IntVec3 center = pawn.Position;
				if (!center.InBounds(map))
				{
					continue;
				}
				for (int i = center.x - 64; i < center.x + 64; i++)
				{
					for (int j = center.z - 64; j < center.z + 64; j++)
					{
						IntVec3 cell2 = new IntVec3(i, 0, j);
						if (!cell2.InBounds(map) || _drawnCells.Contains(cell2))
						{
							continue;
						}
						_drawnCells.Add(cell2);
						if (Finder.Settings.Debug_DrawThreatCasts)
						{
							float value = reader.GetThreat(cell2);
							if (value > 0f)
							{
								map.debugDrawer.FlashCell(cell2, Mathf.Clamp01(value / 20f), $"{Math.Round(value, 2)}", 15);
							}
						}
						else if (Finder.Settings.Debug_DrawShadowCasts)
						{
							float value2 = reader.GetVisibilityToEnemies(cell2);
							if (value2 > 0f)
							{
								map.debugDrawer.FlashCell(cell2, Mathf.Clamp01(value2 / 20f), $"{Math.Round(value2, 2)}", 15);
							}
						}
						else
						{
							if (!Finder.Settings.Debug_DebugAvailability)
							{
								continue;
							}
							if (!Input.GetKey(KeyCode.LeftShift))
							{
								float value3 = reader.GetEnemyAvailability(cell2);
								if (value3 > 0f)
								{
									map.debugDrawer.FlashCell(cell2, Mathf.Clamp01(value3 / 20f), $"{Math.Round(value3, 2)}", 15);
								}
							}
							else
							{
								IntVec3 loc = reader.GetNearestEnemy(cell2);
								if (loc.IsValid)
								{
									map.debugDrawer.FlashCell(loc, 0.99f, $"{loc}", 15);
								}
							}
						}
					}
				}
			}
		}
		else if (Finder.Settings.Debug_DrawShadowCasts || Finder.Settings.Debug_DebugAvailability)
		{
			IntVec3 center2 = UI.MouseMapPosition().ToIntVec3();
			if (center2.InBounds(map))
			{
				for (int k = center2.x - 64; k < center2.x + 64; k++)
				{
					for (int l = center2.z - 64; l < center2.z + 64; l++)
					{
						IntVec3 cell3 = new IntVec3(k, 0, l);
						if (!cell3.InBounds(map) || _drawnCells.Contains(cell3))
						{
							continue;
						}
						_drawnCells.Add(cell3);
						if (Finder.Settings.Debug_DrawShadowCasts)
						{
							if (!Input.GetKey(KeyCode.LeftShift))
							{
								int enemies1;
								int enemies2;
								int enemies4;
								int enemies5;
								float value4 = raidersAndHostiles.grid.GetSignalStrengthAt(cell3, out enemies1) + colonistsAndFriendlies.grid.GetSignalStrengthAt(cell3, out enemies2) + insectsAndMechs.grid.GetSignalStrengthAt(cell3, out enemies4) + wildlife.grid.GetSignalStrengthAt(cell3, out enemies5);
								if (value4 > 0f)
								{
									map.debugDrawer.FlashCell(cell3, Mathf.Clamp01(value4 / 20f), $"{Math.Round(value4, 2)}", 15);
									continue;
								}
								MetaCombatAttribute attr = raidersAndHostiles.grid.GetCombatAttributesAt(cell3) | colonistsAndFriendlies.grid.GetCombatAttributesAt(cell3) | insectsAndMechs.grid.GetCombatAttributesAt(cell3);
								if ((attr & MetaCombatAttribute.Free) == MetaCombatAttribute.Free)
								{
									map.debugDrawer.FlashCell(cell3, 0.001f, "F", 15);
								}
							}
							else
							{
								Region region = cell3.GetRegion(map);
								float value5 = raidersAndHostiles.grid_regions.GetSignalNumByRegion(region) + colonistsAndFriendlies.grid_regions.GetSignalNumByRegion(region) + insectsAndMechs.grid_regions.GetSignalNumByRegion(region) + wildlife.grid_regions.GetSignalNumByRegion(region);
								if (value5 > 0f)
								{
									map.debugDrawer.FlashCell(cell3, Mathf.Clamp01(value5 / 20f), $"{Math.Round(value5, 2)}", 15);
								}
							}
						}
						else
						{
							if (!Finder.Settings.Debug_DebugAvailability)
							{
								continue;
							}
							if (!Input.GetKey(KeyCode.LeftShift))
							{
								float value6 = raidersAndHostiles.grid.GetAvailability(cell3) + colonistsAndFriendlies.grid.GetAvailability(cell3) + insectsAndMechs.grid.GetAvailability(cell3);
								if (value6 > 0f)
								{
									map.debugDrawer.FlashCell(cell3, Mathf.Clamp01(value6 / 20f), $"{Math.Round(value6, 2)}", 15);
								}
								continue;
							}
							IntVec3 loc2 = raidersAndHostiles.grid.GetNearestSourceAt(cell3);
							if (loc2.IsValid)
							{
								float value7 = loc2.DistanceTo(cell3);
								if (value7 > 0f)
								{
									map.debugDrawer.FlashCell(cell3, Mathf.Clamp01(value7 / 80f), $"{loc2}", 15);
								}
							}
						}
					}
				}
			}
		}
		if (_drawnCells.Count > 0)
		{
			_drawnCells.Clear();
		}
	}

	public override void MapComponentOnGUI()
	{
		base.MapComponentOnGUI();
		if (Finder.Settings.Debug_DrawShadowCasts)
		{
			Vector3 mousePos = UI.MouseMapPosition();
			Widgets.Label(new Rect(0f, 0f, 25f, 200f), $"{mousePos}");
		}
		if (!Finder.Settings.Debug_DrawShadowCastsVectors)
		{
			return;
		}
		TurretTracker turretTracker = map.GetComponent<TurretTracker>();
		IntVec3 center = UI.MouseMapPosition().ToIntVec3();
		if (!center.InBounds(map))
		{
			return;
		}
		foreach (IntVec3 cell in GenRadial.RadialCellsAround(center, 24f, useCenter: true))
		{
			float enemies = raidersAndHostiles.grid.GetSignalNum(cell) + colonistsAndFriendlies.grid.GetSignalNum(cell);
			Vector3 dir = (colonistsAndFriendlies.grid.GetSignalDirectionAt(cell) + raidersAndHostiles.grid.GetSignalDirectionAt(cell)).normalized * 3f;
			if (cell.InBounds(map) && enemies > 0f)
			{
				Vector2 direction = dir * 0.25f;
				Vector2 start = cell.ToVector3Shifted().MapToUIPosition();
				Vector2 end = (cell.ToVector3Shifted() + new Vector3(direction.x, 0f, direction.y)).MapToUIPosition();
				if (Vector2.Distance(start, end) > 1f && start.x > 0f && start.y > 0f && end.x > 0f && end.y > 0f && start.x < (float)UI.screenWidth && start.y < (float)UI.screenHeight && end.x < (float)UI.screenWidth && end.y < (float)UI.screenHeight)
				{
					Widgets.DrawLine(start, end, Color.white, 1f);
				}
			}
		}
	}

	public bool TryGetReader(Thing thing, out SightReader reader)
	{
		Faction faction = thing.Faction;
		if (faction == null)
		{
			reader = new SightReader(this, new SightGrid[0], new SightGrid[1] { insectsAndMechs }, new SightGrid[3] { wildlife, colonistsAndFriendlies, raidersAndHostiles });
			return true;
		}
		if (faction.def == FactionDefOf.Mechanoid || faction.def == FactionDefOf.Insect)
		{
			reader = new SightReader(this, new SightGrid[1] { insectsAndMechs }, new SightGrid[2] { colonistsAndFriendlies, raidersAndHostiles }, new SightGrid[1] { wildlife });
			return true;
		}
		Faction playerFaction = Faction.OfPlayerSilentFail;
		if (playerFaction != null && !thing.HostileTo(playerFaction))
		{
			reader = new SightReader(this, new SightGrid[1] { colonistsAndFriendlies }, new SightGrid[2] { raidersAndHostiles, insectsAndMechs }, new SightGrid[1] { wildlife });
		}
		else
		{
			reader = new SightReader(this, new SightGrid[1] { raidersAndHostiles }, new SightGrid[2] { colonistsAndFriendlies, insectsAndMechs }, new SightGrid[1] { wildlife });
		}
		return true;
	}

	public bool TryGetReader(Faction faction, out SightReader reader)
	{
		if (faction == null)
		{
			reader = new SightReader(this, new SightGrid[0], new SightGrid[1] { insectsAndMechs }, new SightGrid[3] { wildlife, colonistsAndFriendlies, raidersAndHostiles });
			return true;
		}
		if (faction.def == FactionDefOf.Mechanoid || faction.def == FactionDefOf.Insect)
		{
			reader = new SightReader(this, new SightGrid[1] { insectsAndMechs }, new SightGrid[2] { colonistsAndFriendlies, raidersAndHostiles }, new SightGrid[1] { wildlife });
			return true;
		}
		Faction playerFaction = Faction.OfPlayerSilentFail;
		if (playerFaction != null && !faction.HostileTo(playerFaction))
		{
			reader = new SightReader(this, new SightGrid[1] { colonistsAndFriendlies }, new SightGrid[2] { raidersAndHostiles, insectsAndMechs }, new SightGrid[1] { wildlife });
		}
		else
		{
			reader = new SightReader(this, new SightGrid[1] { raidersAndHostiles }, new SightGrid[2] { colonistsAndFriendlies, insectsAndMechs }, new SightGrid[1] { wildlife });
		}
		return true;
	}

	public void Register(Thing thing)
	{
		factionedUInt64Map.Remove(thing);
		wildUInt64Map.Remove(thing);
		colonistsAndFriendlies.TryDeRegister(thing);
		raidersAndHostiles.TryDeRegister(thing);
		insectsAndMechs.TryDeRegister(thing);
		wildlife.TryDeRegister(thing);
		Faction faction = thing.Faction;
		Faction playerFaction;
		if (faction == null)
		{
			wildlife.Register(thing);
			wildUInt64Map.Add(thing);
		}
		else if (faction.def == FactionDefOf.Insect || faction.def == FactionDefOf.Mechanoid)
		{
			insectsAndMechs.Register(thing);
			factionedUInt64Map.Add(thing);
		}
		else if ((playerFaction = Faction.OfPlayerSilentFail) != null && !thing.HostileTo(playerFaction))
		{
			colonistsAndFriendlies.Register(thing);
			factionedUInt64Map.Add(thing);
		}
		else
		{
			raidersAndHostiles.Register(thing);
			factionedUInt64Map.Add(thing);
		}
		ThingComp_CombatAI comp = thing.GetComp_Fast<ThingComp_CombatAI>();
		if (comp != null)
		{
			TryGetReader(thing, out var reader);
			comp.Notify_SightReaderChanged(reader);
		}
		try
		{
			map.GetComp_Fast<WallGrid>()?.RecalculateCell(thing.Position, thing);
		}
		catch (Exception)
		{
		}
	}

	public void DeRegister(Thing thing)
	{
		factionedUInt64Map.Remove(thing);
		wildUInt64Map.Remove(thing);
		raidersAndHostiles.TryDeRegister(thing);
		colonistsAndFriendlies.TryDeRegister(thing);
		insectsAndMechs.TryDeRegister(thing);
		wildlife.TryDeRegister(thing);
		thing.GetComp_Fast<ThingComp_CombatAI>()?.Notify_SightReaderChanged(null);
		try
		{
			map.GetComp_Fast<WallGrid>()?.RecalculateCell(thing.Position, null);
		}
		catch (Exception)
		{
		}
	}

	public void Notify_PlayerRelationChanged(Faction faction)
	{
		List<Thing> things = new List<Thing>();
		things.AddRange(factionedUInt64Map.GetAllThings());
		things.AddRange(wildUInt64Map.GetAllThings());
		Faction player = Faction.OfPlayerSilentFail;
		if (player == null)
		{
			return;
		}
		for (int i = 0; i < things.Count; i++)
		{
			Thing thing = things[i];
			if (thing.Faction == faction)
			{
				DeRegister(thing);
				Register(thing);
			}
		}
	}

	public void Notify_RegionChanged(IntVec3 cell, Region region)
	{
		colonistsAndFriendlies.grid_regions.SetRegionAt(cell, region);
		raidersAndHostiles.grid_regions.SetRegionAt(cell, region);
		insectsAndMechs.grid_regions.SetRegionAt(cell, region);
		wildlife.grid_regions.SetRegionAt(cell, region);
	}

	public override void MapRemoved()
	{
		wildUInt64Map.Clear();
		factionedUInt64Map.Clear();
		base.MapRemoved();
		raidersAndHostiles.Destroy();
		colonistsAndFriendlies.Destroy();
		insectsAndMechs.Destroy();
		wildlife.Destroy();
	}
}
