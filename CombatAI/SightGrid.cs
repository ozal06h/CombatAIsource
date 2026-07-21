using System;
using System.Collections.Generic;
using CombatAI.Compatibility;
using CombatAI.Comps;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace CombatAI;

public class SightGrid
{
	public struct ISightRadius
	{
		public int scan;

		public int sight;

		public int fog;

		public int createdAt;

		public bool IsValid
		{
			get
			{
				if (createdAt != 0)
				{
					return GenTicks.TicksGame - createdAt < 600;
				}
				return false;
			}
		}
	}

	private struct ISpotRecord
	{
		public ulong flag;

		public IntVec3 cell;

		public int state;

		public float score;
	}

	private class IBucketableThing : IBucketable
	{
		public readonly ThingComp_CombatAI ai;

		public readonly ThingComp_CCTVTop CctvTop;

		public readonly CompCanBeDormant dormant;

		public readonly SightGrid grid;

		public readonly List<IntVec3> path = new List<IntVec3>(16);

		public readonly Faction registeredFaction;

		public readonly ThingComp_Sighter sighter;

		public readonly List<ISpotRecord> spottings = new List<ISpotRecord>(16);

		public readonly Thing thing;

		public DamageReport cachedDamage;

		public ISightRadius cachedSightRadius;

		public int lastCycle;

		public int lastScannedForEnemies;

		public Pawn Pawn => thing as Pawn;

		public Building_TurretGun TurretGun => thing as Building_TurretGun;

		public int BucketIndex { get; }

		public int UniqueIdNumber => thing.thingIDNumber;

		public IBucketableThing(SightGrid grid, Thing thing, int bucketIndex)
		{
			this.grid = grid;
			this.thing = thing;
			dormant = thing.GetComp_Fast<CompCanBeDormant>();
			ai = thing.GetComp_Fast<ThingComp_CombatAI>();
			sighter = thing.GetComp_Fast<ThingComp_Sighter>();
			registeredFaction = thing.Faction;
			BucketIndex = bucketIndex;
			cachedDamage = DamageUtility.GetDamageReport(thing);
			cachedSightRadius = SightUtility.GetSightRadius(thing);
			CctvTop = thing.GetComp_Fast<ThingComp_CCTVTop>();
		}
	}

	private const int COVERCARRYLIMIT = 6;

	private const int NEW_SIGHT_RADIUS_REFRESH_TICKS = 45;

	private const int SIGHT_GLOW_BUCKET_COUNT = 16;

	private const float SIGHT_GLOW_MIN_COEFF = 0.5f;

	private static readonly float[] sightGlowCoeffLut = BuildSightGlowCoeffLut();

	private readonly AsyncActions asyncActions;

	private readonly IBuckets<IBucketableThing> buckets;

	private readonly List<Vector3> buffer = new List<Vector3>(1024);

	private readonly CellFlooder flooder;

	public readonly ITSignalGrid grid;

	public readonly ITRegionGrid grid_regions;

	public readonly int gridId;

	public readonly Map map;

	private readonly Dictionary<Faction, int> numsByFaction = new Dictionary<Faction, int>();

	public readonly Settings.SightPerformanceSettings settings;

	public readonly SightTracker sightTracker;

	private readonly List<Thing> thingBuffer1 = new List<Thing>(256);

	private readonly List<Thing> thingBuffer2 = new List<Thing>(256);

	public readonly IThingsUInt64Map thingsUInt64Map;

	private readonly List<IBucketableThing> tmpDeRegisterList = new List<IBucketableThing>(64);

	private readonly List<IBucketableThing> tmpInconsistentRecords = new List<IBucketableThing>(64);

	private readonly List<IBucketableThing> tmpInvalidRecords = new List<IBucketableThing>(64);

	private readonly List<Thing> _getThings = new List<Thing>();

	private WallGrid _walls;

	public ITFloatGrid gridFog;

	private int ops;

	private volatile bool destroyed;

	public bool playerAlliance;

	private int regionUpdateIndex;

	private IntVec3 suCentroid;

	private IntVec3 suCentroidPrev;

	private CellRect suRect_Combatant = CellRect.Empty;

	private CellRect suRectPrev_Combatant = CellRect.Empty;

	private int ticksUntilUpdate;

	public bool trackFactions;

	private bool wait;

	public int FactionNum => numsByFaction.Count;

	public CellRect SuRect_Combatant => suRectPrev_Combatant;

	public IntVec3 SuCentroid => suCentroidPrev;

	public WallGrid Walls
	{
		get
		{
			if (_walls == null)
			{
				return _walls = sightTracker.map.GetComp_Fast<WallGrid>();
			}
			return _walls;
		}
	}

	public SightGrid(SightTracker sightTracker, Settings.SightPerformanceSettings settings, int gridId)
	{
		this.gridId = gridId;
		this.sightTracker = sightTracker;
		thingsUInt64Map = new IThingsUInt64Map();
		map = sightTracker.map;
		this.settings = settings;
		grid = new ITSignalGrid(map);
		if (!Extern.active)
		{
			grid_regions = new ITRegionGridLegacy(map);
		}
		else
		{
			grid_regions = new ITRegionGridPrepatched(map, gridId);
		}
		asyncActions = new AsyncActions(1);
		ticksUntilUpdate = gridId * (this.settings.interval / 4);
		buckets = new IBuckets<IBucketableThing>(settings.buckets);
		suRect_Combatant = default(CellRect);
		suRect_Combatant.minX = CellIndicesCompat.GetMapSizeX(map.cellIndices);
		suRect_Combatant.maxX = 0;
		suRect_Combatant.minZ = CellIndicesCompat.GetMapSizeZ(map.cellIndices);
		suRect_Combatant.maxZ = 0;
		suRectPrev_Combatant = CellRect.Empty;
		flooder = new CellFlooder(map);
	}

	public void FinalizeInit()
	{
		for (int i = 0; i < map.cellIndices.NumGridCells; i++)
		{
			grid_regions.SetRegionAt(i, RegionGridCompat.RegionAt(map.regionGrid, i));
		}
		asyncActions.Start();
	}

	public virtual void SightGridOptionalUpdate(bool gamePaused, bool performanceOkay)
	{
		if (!(gamePaused || performanceOkay))
		{
			return;
		}
		int limit = (gamePaused ? 32 : 8);
		int numGridCells = map.cellIndices.NumGridCells;
		for (int i = 0; i < limit; i++)
		{
			Region region = RegionGridCompat.RegionAt(map.regionGrid, regionUpdateIndex);
			if (region != null && region.valid)
			{
				grid_regions.SetRegionAt(regionUpdateIndex, region);
				regionUpdateIndex++;
				if (regionUpdateIndex >= numGridCells)
				{
					regionUpdateIndex = 0;
				}
			}
		}
	}

	public void SightGridUpdate()
	{
		asyncActions.ExecuteMainThreadActions();
		if (ticksUntilUpdate-- > 0 || wait)
		{
			return;
		}
		tmpInvalidRecords.Clear();
		tmpInconsistentRecords.Clear();
		List<IBucketableThing> bucket = buckets.Current;
		for (int i = 0; i < bucket.Count; i++)
		{
			try
			{
				IBucketableThing item = bucket[i];
				if (!Valid(item))
				{
					tmpInvalidRecords.Add(item);
				}
				else if (!Consistent(item))
				{
					tmpInconsistentRecords.Add(item);
				}
				else
				{
					TryCastSight(item);
				}
			}
			catch (Exception er)
			{
				er.ShowExceptionGui();
			}
		}
		if (tmpInvalidRecords.Count != 0)
		{
			for (int j = 0; j < tmpInvalidRecords.Count; j++)
			{
				TryDeRegister(tmpInvalidRecords[j].thing);
			}
			tmpInvalidRecords.Clear();
		}
		if (tmpInconsistentRecords.Count != 0)
		{
			for (int k = 0; k < tmpInconsistentRecords.Count; k++)
			{
				TryDeRegister(tmpInconsistentRecords[k].thing);
				sightTracker.Register(tmpInconsistentRecords[k].thing);
			}
			tmpInconsistentRecords.Clear();
		}
		ticksUntilUpdate = settings.interval + Mathf.CeilToInt((float)settings.interval * (1f - Finder.P50));
		buckets.Next();
		if (buckets.Index == 0)
		{
			wait = true;
			asyncActions.EnqueueOffThreadAction(delegate
			{
				asyncActions.EnqueueMainThreadAction(Continue);
			});
		}
	}

	public void GetThings(ulong flags, IntVec3 cell, List<Thing> buffer, bool validateLoS = false)
	{
		_getThings.Clear();
		thingsUInt64Map.GetThings(flags, _getThings);
		if (_getThings.Count <= 0)
		{
			return;
		}
		for (int i = 0; i < _getThings.Count; i++)
		{
			Thing thing = _getThings[i];
			if (thing == null || !thing.Spawned || !((float)thing.Position.DistanceToSquared(cell) < Maths.Sqr(SightUtility.GetSightRadius_Fast(thing))))
			{
				continue;
			}
			if (validateLoS)
			{
				Verb verb = thing.TryGetAttackVerb();
				if (verb != null && ((verb.IsMeleeAttack && !GenSight.LineOfSight(cell, thing.Position, map, skipFirstCell: true)) || !VerbCompat.CanHitCellFromCellIgnoringRange(verb, thing.Position, cell)))
				{
					continue;
				}
			}
			buffer.Add(thing);
		}
		_getThings.Clear();
	}

	public virtual void Register(Thing thing)
	{
		buckets.RemoveId(thing.thingIDNumber);
		if (Valid(thing))
		{
			thingsUInt64Map.Add(thing);
			IBucketableThing item;
			buckets.Add(item = new IBucketableThing(this, thing, (thing.thingIDNumber + 19) % settings.buckets));
			if (trackFactions)
			{
				numsByFaction.TryGetValue(thing.Faction, out var num);
				numsByFaction[thing.Faction] = num + 1;
			}
		}
	}

	public virtual void TryDeRegister(Thing thing)
	{
		if (trackFactions)
		{
			IBucketableThing bucketable = buckets.GetById(thing.thingIDNumber);
			thingsUInt64Map.Remove(thing);
			if (bucketable != null && numsByFaction.TryGetValue(bucketable.registeredFaction, out var num))
			{
				if (num > 1)
				{
					numsByFaction[bucketable.registeredFaction] = num - 1;
				}
				else
				{
					numsByFaction.Remove(bucketable.registeredFaction);
				}
			}
		}
		buckets.RemoveId(thing.thingIDNumber);
	}

	public virtual void Destroy()
	{
		try
		{
			destroyed = true;
			buckets.Release();
			asyncActions.Kill();
		}
		catch (Exception arg)
		{
			Log.Error($"CAI: SightGridManager Notify_MapRemoved failed to stop thread with {arg}");
		}
	}

	private void Continue()
	{
		suRectPrev_Combatant = suRect_Combatant;
		suRect_Combatant.minX = CellIndicesCompat.GetMapSizeX(map.cellIndices);
		suRect_Combatant.maxX = 0;
		suRect_Combatant.minZ = CellIndicesCompat.GetMapSizeZ(map.cellIndices);
		suRect_Combatant.maxZ = 0;
		suRectPrev_Combatant.minX -= 5;
		suRectPrev_Combatant.minZ -= 5;
		suRectPrev_Combatant.maxX += 5;
		suRectPrev_Combatant.maxZ += 5;
		suCentroidPrev = suCentroid;
		gridFog?.NextCycle();
		grid.NextCycle();
		grid_regions.NextCycle();
		wait = false;
		suCentroidPrev = suCentroid;
		suCentroidPrev.x = Mathf.CeilToInt((float)suCentroidPrev.x / ((float)ops + 0.001f));
		suCentroidPrev.z = Mathf.CeilToInt((float)suCentroidPrev.z / ((float)ops + 0.001f));
		suCentroid = IntVec3.Zero;
		ops = 0;
	}

	private bool Consistent(IBucketableThing item)
	{
		if (item.registeredFaction != item.thing.Faction)
		{
			return false;
		}
		return true;
	}

	private bool Valid(Thing thing)
	{
		if (thing == null)
		{
			return false;
		}
		if (thing.Destroyed || !thing.Spawned)
		{
			return false;
		}
		if ((!(thing is Pawn pawn) || Mod_ZombieLand.IsZombie(pawn) || pawn.Dead) && !(thing is Building_Turret) && !thing.def.HasComp(typeof(ThingComp_Sighter)))
		{
			return thing.def.HasComp(typeof(ThingComp_CCTVTop));
		}
		return true;
	}

	private bool Valid(IBucketableThing item)
	{
		if (!item.thing.Destroyed && item.thing.Spawned)
		{
			if (item.Pawn != null)
			{
				return !item.Pawn.Dead;
			}
			return true;
		}
		return false;
	}

	private bool Skip(IBucketableThing item)
	{
		if (!playerAlliance && item.dormant != null)
		{
			if (CompatHelpers.DormantIsAwake(item.dormant))
			{
				return CompatHelpers.DormantWaitingToWakeUp(item.dormant);
			}
			return true;
		}
		if (item.Pawn != null)
		{
			if (!playerAlliance)
			{
				if (GenTicks.TicksGame - NeedCompat.GetLastRestTick(item.Pawn.needs?.rest) > 30)
				{
					return item.Pawn.Downed;
				}
				return true;
			}
			return false;
		}
		if (item.sighter != null)
		{
			if (playerAlliance)
			{
				return !item.sighter.Active;
			}
			return false;
		}
		if (item.TurretGun != null)
		{
			if (playerAlliance)
			{
				if (item.TurretGun.Active)
				{
					if (item.TurretGun.IsMannable)
					{
						return !CompatHelpers.IsTurretManned(item.TurretGun);
					}
					return false;
				}
				return true;
			}
			return false;
		}
		if (Mod_CE.active && item.thing is Building_Turret turret)
		{
			return !Mod_CE.IsTurretActiveCE(turret);
		}
		return false;
	}

	private ulong GetFlags(IBucketableThing item)
	{
		return item.thing.GetThingFlags();
	}

	private bool TryCastSight(IBucketableThing item)
	{
		if (grid.CycleNum == item.lastCycle || Skip(item))
		{
			return false;
		}
		bool useNewSightSystem = Finder.Settings.NewSightSystem_Enabled;
		int ticksNow = GenTicks.TicksGame;
		bool needsFrequentRefresh = useNewSightSystem && item.cachedSightRadius.createdAt != 0 && ticksNow - item.cachedSightRadius.createdAt >= 45;
		if (!item.cachedSightRadius.IsValid || needsFrequentRefresh)
		{
			item.cachedSightRadius = SightUtility.GetSightRadius(item.thing);
		}
		if (item.cachedSightRadius.sight == 0)
		{
			return false;
		}
		if (item.cachedDamage.IsValid)
		{
			item.cachedDamage = DamageUtility.GetDamageReport(item.thing);
		}
		int ticks = ticksNow;
		IntVec3 origin = item.thing.Position;
		IntVec3 pos = GetShiftedPosition(item.thing, (int)Maths.Min((float)(settings.interval * settings.buckets) * Find.TickManager.TickRateMultiplier, 90f), item.path);
		if (!pos.InBounds(map))
		{
			Log.Error($"ISMA: SighGridUpdater {item.thing} position is outside the map's bounds!");
			return false;
		}
		IntVec3 flagPos = pos;
		if (item.Pawn != null)
		{
			flagPos = GetShiftedPosition(item.Pawn, (int)Maths.Min(60f * Find.TickManager.TickRateMultiplier, 80f), null);
		}
		SightTracker.SightReader reader = item.ai?.sightReader ?? null;
		Settings.DefKindAISettings defKindSettings = Finder.Settings.GetDefKindSettings(item.Pawn);
		bool scanForEnemies;
		if (scanForEnemies = (defKindSettings == null || defKindSettings.React_Enabled) && item.sighter == null && reader != null && item.ai != null && !item.ai.ReactedRecently(45) && ticks - item.lastScannedForEnemies >= ((!Finder.Performance.TpsCriticallyLow) ? 10 : 15))
		{
			if (item.registeredFaction.IsPlayerSafe())
			{
				ThingComp_CombatAI ai = item.ai;
				if (ai == null || !ai.forcedTarget.IsValid)
				{
					goto IL_0325;
				}
			}
			if (item.dormant != null && !item.dormant.Awake)
			{
				scanForEnemies = false;
			}
			else if (item.Pawn != null && item.Pawn.mindState?.duty?.def == DutyDefOf.SleepForever)
			{
				scanForEnemies = false;
			}
		}
		goto IL_0325;
		IL_0325:
		bool defenseMode = false;
		if (scanForEnemies)
		{
			if (item.Pawn != null && (item.Pawn.mindState.duty.Is(DutyDefOf.Defend) || item.Pawn.mindState.duty.Is(CombatAI_DutyDefOf.CombatAI_AssaultPoint)) && item.Pawn.CurJob.Is(JobDefOf.Wait_Wander))
			{
				defenseMode = true;
			}
			item.lastScannedForEnemies = ticks;
			try
			{
				item.ai.OnScanStarted();
			}
			catch (Exception er)
			{
				er.ShowExceptionGui();
			}
			item.spottings.Clear();
		}
		if (scanForEnemies || (item.sighter == null && item.CctvTop == null))
		{
			suRect_Combatant.minX = Maths.Min(suRect_Combatant.minX, pos.x);
			suRect_Combatant.maxX = Maths.Max(suRect_Combatant.maxX, pos.x);
			suRect_Combatant.minZ = Maths.Min(suRect_Combatant.minZ, pos.z);
			suRect_Combatant.maxZ = Maths.Max(suRect_Combatant.maxZ, pos.z);
			ops++;
			suCentroid += pos;
		}
		MetaCombatAttribute availability = MetaCombatAttribute.None;
		bool engagedInMelee = false;
		if (item.Pawn != null)
		{
			if ((engagedInMelee = item.Pawn.mindState.MeleeThreatStillThreat) || item.Pawn.stances?.curStance is Stance_Warmup)
			{
				availability = MetaCombatAttribute.Occupied;
			}
			else
			{
				availability = MetaCombatAttribute.Free;
			}
		}
		Vector3 drawPos = item.thing.DrawPos;
		scanForEnemies &= !engagedInMelee;
		ISightRadius sightRadius = item.cachedSightRadius;
		float nightVisionLutReduction = (useNewSightSystem ? SightUtility.GetNightVisionLutReduction(item.thing) : 0f);
		Action action = delegate
		{
			if (!destroyed)
			{
				bool useGlowAdaptiveRange = Finder.Settings.NewSightSystem_Enabled;
				float r_fade = (float)sightRadius.fog * Finder.Settings.FogOfWar_RangeFadeMultiplier;
				float d_fade = (float)sightRadius.fog - r_fade;
				float rSqr_sight = Maths.Sqr(sightRadius.sight);
				float rSqr_scan = Maths.Sqr(sightRadius.scan);
				float rSqr_fog = Maths.Sqr(sightRadius.fog);
				float rSqr_fade = Maths.Sqr(r_fade);
				if (playerAlliance && sightRadius.fog > 0)
				{
					gridFog.Next();
					gridFog.Set(origin, 1f);
					for (int i = 0; i < item.path.Count; i++)
					{
						IntVec3 cell = item.path[i];
						float num = Maths.Sqr(drawPos.x - (float)cell.x) + Maths.Sqr(drawPos.z - (float)cell.z);
						float value = ((!(num < rSqr_fade)) ? (1f - Mathf.Clamp01((Maths.Sqrt_Fast(num, 5) - r_fade) / d_fade)) : 1f);
						gridFog.Set(cell, value);
					}
				}
				MetaCombatAttribute meta = item.cachedDamage.attributes | availability;
				grid.Next(pos, GetFlags(item), item.cachedDamage.adjustedSharp, item.cachedDamage.adjustedBlunt, meta);
				grid_regions.Next();
				MapComponent_FogGrid fogComp = map.GetComponent<MapComponent_FogGrid>();
				byte sourceGlowBucket = 15;
				if (useGlowAdaptiveRange && fogComp != null)
				{
					sourceGlowBucket = fogComp.GetSightGlowBucket(pos);
				}
				Action<IntVec3, int, int, float> action2 = delegate(IntVec3 ıntVec, int carry, int dist, float coverRating)
				{
					float num2 = pos.DistanceToSquared(ıntVec);
					float num3 = 0f;
					float num4 = 1f;
					if (useGlowAdaptiveRange && fogComp != null)
					{
						byte sightGlowBucket = fogComp.GetSightGlowBucket(ıntVec);
						int num5 = sourceGlowBucket * 16 + sightGlowBucket;
						if ((uint)num5 < (uint)sightGlowCoeffLut.Length)
						{
							num4 = sightGlowCoeffLut[num5];
							if (nightVisionLutReduction > 0f)
							{
								num4 = 1f - (1f - num4) * (1f - nightVisionLutReduction);
							}
						}
					}
					float num6 = num4 * num4;
					float num7 = rSqr_sight * num6;
					float num8 = rSqr_scan * num6;
					float num9 = rSqr_fog * num6;
					float num10 = rSqr_fade * num6;
					float num11 = r_fade * num4;
					float num12 = d_fade * num4;
					if (!engagedInMelee)
					{
						if (num2 < num7)
						{
							num3 = Maths.Max(1f - coverRating, 0.2f);
							if (num3 > 0f)
							{
								grid.Set(ıntVec, num3, new Vector2(ıntVec.x - pos.x, ıntVec.z - pos.z));
								grid_regions.Set(ıntVec);
							}
						}
						else if (num2 < 360f)
						{
							grid.Set(ıntVec, 0f, new Vector2(ıntVec.x - pos.x, ıntVec.z - pos.z));
							grid_regions.Set(ıntVec);
						}
					}
					if (playerAlliance && num2 < num9)
					{
						float num13 = Maths.Sqr(drawPos.x - (float)ıntVec.x) + Maths.Sqr(drawPos.z - (float)ıntVec.z);
						float value2 = ((!(num13 < num10)) ? (1f - Mathf.Clamp01((Maths.Sqrt_Fast(num13, 5) - num11) / (num12 + 0.001f))) : 1f);
						gridFog?.Set(ıntVec, value2);
					}
					if (scanForEnemies && num2 < num8 && (fogComp == null || !fogComp.IsFogged(ıntVec)))
					{
						ulong staticEnemyFlags = reader.GetStaticEnemyFlags(ıntVec);
						if (staticEnemyFlags != 0L)
						{
							ISpotRecord item2 = new ISpotRecord
							{
								cell = ıntVec,
								flag = staticEnemyFlags,
								state = 1,
								score = num3
							};
							item.spottings.Add(item2);
						}
					}
				};
				if (item.CctvTop == null)
				{
					ShadowCastingUtility.CastWeighted(map, pos, action2, Maths.Max(sightRadius.scan, sightRadius.fog, sightRadius.sight), settings.carryLimit, buffer);
				}
				else
				{
					ShadowCastingUtility.CastWeighted(map, pos, item.CctvTop.LookDirection, action2, Maths.Max(sightRadius.scan, sightRadius.fog, sightRadius.sight), item.CctvTop.BaseWidth, settings.carryLimit, buffer);
				}
				grid.curRoot = IntVec3.Invalid;
				flooder.Flood(origin, delegate(CellFlooder.Node node)
				{
					if (!grid.IsSet(node.cell))
					{
						grid.Set(node.cell, 0.198f, new Vector2(node.cell.x - node.parent.x, node.cell.z - node.parent.z));
						grid_regions.Set(node.cell);
					}
					if (scanForEnemies && (fogComp == null || !fogComp.IsFogged(node.cell)))
					{
						ulong num2 = reader.GetStaticEnemyFlags(node.cell) | reader.GetStaticFriendlyFlags(node.cell);
						if (num2 != 0L)
						{
							ISpotRecord item2 = new ISpotRecord
							{
								cell = node.cell,
								flag = num2,
								state = 2,
								score = node.distAbs
							};
							item.spottings.Add(item2);
						}
					}
				}, null, null, defenseMode ? 32 : 12, defenseMode ? 325 : 225, passThroughDoors: true);
				grid.Set(origin, 1f, new Vector2(origin.x - pos.x, origin.z - pos.z));
				grid.Set(pos, 1f, new Vector2(origin.x - pos.x, origin.z - pos.z));
				grid.Next(pos, GetFlags(item), 0f, 0f, item.cachedDamage.attributes);
				grid.Set(flagPos, (item.Pawn == null || !item.Pawn.Downed) ? GetFlags(item) : 0);
				if (scanForEnemies && (item.ai.data.NumEnemies > 0 || item.ai.data.NumAllies > 0 || item.spottings.Count > 0 || (Finder.Settings.Debug && Finder.Settings.Debug_ValidateSight)))
				{
					asyncActions.EnqueueMainThreadAction(delegate
					{
						if (!item.thing.Destroyed && item.thing.Spawned)
						{
							for (int j = 0; j < item.spottings.Count; j++)
							{
								ISpotRecord spotRecord = item.spottings[j];
								thingBuffer1.Clear();
								sightTracker.factionedUInt64Map.GetThings(spotRecord.flag, thingBuffer1);
								for (int k = 0; k < thingBuffer1.Count; k++)
								{
									Thing thing = thingBuffer1[k];
									if (thing != item.thing && thing.Spawned && (thing.Position.DistanceToSquared(spotRecord.cell) < 225 || (thing is Pawn pawn && PawnPathUtility.GetMovingShiftedPosition(pawn, 70f).DistanceToSquared(spotRecord.cell) < 255)) && !thing.IsDormant())
									{
										if (thing.HostileTo(item.thing))
										{
											item.ai.Notify_Enemy(new AIEnvAgentInfo(thing, (AIEnvAgentState)spotRecord.state));
										}
										else
										{
											item.ai.Notify_Ally(new AIEnvAgentInfo(thing, (AIEnvAgentState)spotRecord.state));
										}
									}
								}
							}
							int progress = 0;
							try
							{
								item.ai.OnScanFinished(ref progress);
							}
							catch (Exception er2)
							{
								Log.Error($"progress:{progress} {item.thing?.thingIDNumber} {item.thing?.ToString()} encountered an error while doing OnScanFinished");
								er2.ShowExceptionGui();
							}
							item.spottings.Clear();
						}
					});
				}
			}
		};
		asyncActions.EnqueueOffThreadAction(action);
		item.lastCycle = grid.CycleNum;
		return true;
	}

	private IntVec3 GetShiftedPosition(Thing thing, int ticksAhead, List<IntVec3> subPath)
	{
		if (thing is Pawn pawn)
		{
			WallGrid walls = Walls;
			subPath?.Clear();
			if (walls != null && PawnPathUtility.TryGetCellIndexAhead(pawn, ticksAhead, out var index))
			{
				PawnPath path = pawn.pather.curPath;
				IntVec3 cell = pawn.Position;
				for (int i = 0; i < index; i++)
				{
					IntVec3 temp;
					if (!walls.CanBeSeenOver(temp = path.Peek(i)))
					{
						return cell;
					}
					cell = temp;
					subPath?.Add(cell);
				}
				return cell;
			}
			return thing.Position;
		}
		return thing.Position;
	}

	private static float[] BuildSightGlowCoeffLut()
	{
		float[] lut = new float[256];
		for (int src = 0; src < 16; src++)
		{
			float srcN = (float)src / 15f;
			for (int dst = 0; dst < 16; dst++)
			{
				float dstN = (float)dst / 15f;
				float coeff = Mathf.Clamp01(0.5f + srcN * 0.2f + dstN * 0.4f);
				lut[src * 16 + dst] = coeff;
			}
		}
		return lut;
	}
}
