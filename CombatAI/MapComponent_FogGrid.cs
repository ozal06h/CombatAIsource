using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using CombatAI.Compatibility;
using CombatAI.Patches;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace CombatAI;

[StaticConstructorOnStartup]
public class MapComponent_FogGrid : MapComponent
{
	private class ISection
	{
		public readonly float[] cells;

		private readonly MapComponent_FogGrid comp;

		public readonly List<ITempCell> extraCells;

		private readonly Material mat;

		private readonly Mesh mesh;

		private readonly Vector3 pos;

		public bool dirty = true;

		public Rect rect;

		public float s_color;

		private readonly int[] _pendingBatch = new int[256];

		private int _pendingBatchCount;

		public ISection(MapComponent_FogGrid comp, Rect rect, Rect mapRect, Mesh mesh, Texture2D tex, Shader shader)
		{
			extraCells = new List<ITempCell>();
			this.comp = comp;
			this.rect = rect;
			this.mesh = mesh;
			pos = new Vector3(rect.position.x, AltitudeLayer.MapDataOverlay.AltitudeFor(), rect.position.y);
			mat = new Material(shader);
			mat.SetVector("_Color", new Vector4(0.1f, 0.1f, 0.1f, 0.8f));
			mat.SetTexture("_Tex", tex);
			cells = new float[256];
			cells.Initialize();
			mat.SetFloatArray("_Fog", cells);
		}

		public void ApplyColor()
		{
			mat.SetVector("_Color", new Vector4(0.1f, 0.1f, 0.1f, s_color = Finder.Settings.FogOfWar_FogColor));
		}

		public void ApplyFogged()
		{
			mat.SetFloatArray("_Fog", cells);
			dirty = false;
		}

		public void Update(bool runOnMainThread = false)
		{
			CellIndices? indicesNullable = comp.map?.cellIndices;
			if (!indicesNullable.HasValue)
			{
				return;
			}
			CellIndices indices = indicesNullable.Value;
			int numGridCells = indices.NumGridCells;
			WallGrid walls = comp.walls;
			ITFloatGrid fogGrid = comp.sight?.gridFog;
			IntVec3 pos = this.pos.ToIntVec3();
			ColorInt[] glowGrid = GlowGridCompat.GetGlowGrid(comp.glow);
			float glowSky = comp.SkyGlow;
			bool changed = false;
			IntVec3 loc;
			if (fogGrid != null)
			{
				for (int x = 0; x < 16; x++)
				{
					for (int z = 0; z < 16; z++)
					{
						SetCell(x, z, 0f, 0f, allowLowerValues: true);
					}
				}
				int ticks = comp.ticksGame;
				int i = 0;
				while (i < extraCells.Count)
				{
					ITempCell tCell = extraCells[i];
					if (tCell.timestamp + tCell.duration < ticks)
					{
						extraCells.RemoveAt(i);
						changed = true;
					}
					else
					{
						i++;
						float fade = Mathf.Lerp(0.7f, 1f, 1f - (float)(GenTicks.TicksGame - tCell.timestamp) / (float)tCell.duration);
						SetCell(tCell.u, tCell.v, 0.5f * fade * tCell.val, fade * tCell.val, allowLowerValues: false);
					}
				}
			}
			if (_pendingBatchCount > 0)
			{
				int count = _pendingBatchCount;
				int[] batch = new int[count];
				Array.Copy(_pendingBatch, batch, count);
				_pendingBatchCount = 0;
				comp.asyncActions.EnqueueMainThreadAction(delegate
				{
					for (int j = 0; j < batch.Length; j++)
					{
						comp.ApplyWarFogChangeMainThread(batch[j]);
					}
				});
			}
			dirty = changed;
			void SetCell(int num, int num2, float glowOffset, float visibilityOffset, bool allowLowerValues)
			{
				int index = indices.CellToIndex(loc = pos + new IntVec3(num, 0, num2));
				bool[] indoorCache = comp._indoorRoomCache;
				if (indoorCache != null && index >= 0 && index < indoorCache.Length && indoorCache[index])
				{
					cells[num * 16 + num2] = 0f;
					if (comp.fogState[index] == CellFogState.CAIFogged)
					{
						comp.fogState[index] = CellFogState.VanillaExplored;
					}
				}
				else if (index >= 0 && index < numGridCells)
				{
					float old = cells[num * 16 + num2];
					bool isWall = walls != null && !walls.CanBeSeenOver(index);
					float visRLimit = 0f;
					float visibility = fogGrid.Get(index);
					float visibilityAdj = 0f;
					for (int j = 0; j < 9; j++)
					{
						int adjIndex = index + CellIndicesCompat.GetMapSizeX(indices) * (j / 3 - 1) + j % 3 - 1;
						if (adjIndex >= 0 && adjIndex < numGridCells && !isWall && walls != null && walls.CanBeSeenOver(adjIndex))
						{
							visibilityAdj += fogGrid.Get(adjIndex);
						}
					}
					visibility = Maths.Max(visibilityAdj / 9f, visibility) + visibilityOffset;
					if (glowSky < 1f)
					{
						ColorInt glow = default(ColorInt);
						if (glowGrid != null && index >= 0 && index < glowGrid.Length)
						{
							glow = glowGrid[index];
						}
						float glowMax = Mathf.Max(Maths.Max(glow.r, glow.g), glow.b);
						float glowFactor = ((!isWall) ? 1f : Mathf.Clamp01(glowMax / 255f * 3.6f));
						visRLimit = Mathf.Lerp(0f, 0.5f, 1f - (Maths.Max(glowFactor, glowSky) + glowOffset));
					}
					float val = Maths.Max(1f - visibility, 0f);
					CellFogState prevState = comp.fogState[index];
					bool prevFog = prevState != CellFogState.VanillaExplored;
					bool newFog = visibility <= visRLimit + 0.001f;
					if (allowLowerValues || old >= val)
					{
						if (newFog)
						{
							if (prevState == CellFogState.VanillaExplored)
							{
								bool[] protect = comp._indoorProtectCache;
								if (protect == null || (uint)index >= (uint)protect.Length || !protect[index])
								{
									comp.fogState[index] = CellFogState.CAIFogged;
								}
							}
						}
						else
						{
							switch (prevState)
							{
							case CellFogState.CAIFogged:
								comp.fogState[index] = CellFogState.VanillaExplored;
								break;
							case CellFogState.VanillaUnexplored:
								try
								{
									if (comp.map?.fogGrid != null && !comp.map.fogGrid.IsFogged(index))
									{
										comp.fogState[index] = CellFogState.VanillaExplored;
									}
								}
								catch
								{
								}
								break;
							}
						}
						bool newEffFog = comp.fogState[index] != CellFogState.VanillaExplored;
						if (prevFog != newEffFog)
						{
							if (runOnMainThread)
							{
								comp.ApplyWarFogChangeMainThread(index);
							}
							else if (_pendingBatchCount < _pendingBatch.Length)
							{
								int[] pendingBatch = _pendingBatch;
								ISection section = this;
								int pendingBatchCount = _pendingBatchCount;
								section._pendingBatchCount = pendingBatchCount + 1;
								pendingBatch[pendingBatchCount] = index;
							}
						}
					}
					try
					{
						switch (comp.fogState[index])
						{
						case CellFogState.VanillaUnexplored:
							if (!comp.EffectiveUseVanillaUnexplored)
							{
								break;
							}
							goto end_IL_0392;
						case CellFogState.CAIFogged:
							break;
						default:
							goto end_IL_0392;
						}
						val = 1f;
						end_IL_0392:;
					}
					catch
					{
					}
					if (old != val)
					{
						changed = true;
						if (allowLowerValues)
						{
							if (val > old)
							{
								cells[num * 16 + num2] = Maths.Min(old + 0.5f, val);
							}
							else
							{
								cells[num * 16 + num2] = Maths.Max(old - 0.5f, val);
							}
						}
						else
						{
							cells[num * 16 + num2] = Maths.Min(old, val);
						}
					}
				}
				else
				{
					cells[num * 16 + num2] = 0f;
				}
			}
		}

		public void Draw()
		{
			GenDraw.DrawMeshNowOrLater(mesh, pos, Quaternion.identity, mat, drawNow: false);
		}
	}

	private struct ITempSpot : IEquatable<ITempSpot>
	{
		public IntVec3 center;

		public float radius;

		public int duration;

		public override bool Equals(object obj)
		{
			if (obj is ITempSpot other)
			{
				return other.Equals(this);
			}
			return false;
		}

		public bool Equals(ITempSpot other)
		{
			return center == other.center;
		}

		public override int GetHashCode()
		{
			return center.GetHashCode();
		}
	}

	private struct ITempCell
	{
		public byte u;

		public byte v;

		public float val;

		public int timestamp;

		public short duration;
	}

	private const int SECTION_SIZE = 16;

	private const int SIGHT_GLOW_BLOCK_SIZE = 6;

	private const int SIGHT_GLOW_BUCKET_COUNT = 16;

	private const int SIGHT_GLOW_REFRESH_INTERVAL = 15;

	private const int SHOT_REVEAL_COOLDOWN_TICKS = 20;

	private const int SHOT_REVEAL_DURATION_TICKS = 90;

	private const float SHOT_REVEAL_RADIUS_MIN = 1.4f;

	private const float SHOT_REVEAL_RADIUS_MAX = 3f;

	private static readonly Texture2D fogTex;

	private static readonly Mesh mesh;

	private static readonly Shader fogShader;

	private readonly object _lockerSpots = new object();

	private readonly AsyncActions asyncActions;

	private readonly ISection[][] grid2d;

	private readonly Rect mapRect;

	private readonly List<Vector3> spotBuffer;

	private readonly HashSet<ITempSpot> spotsQueued;

	private bool alive;

	public CellIndices cellIndices;

	public GlowGrid glow;

	public CellFogState[] fogState;

	private byte _fogSaveVersion;

	private const byte FOG_SAVE_VERSION = 1;

	private FieldInfo _cachedFogGridField;

	private object _cachedNativeFog;

	private MethodInfo _cachedNativeFogSet;

	private PropertyInfo _cachedNativeFogIndexer;

	private bool initialized;

	private bool previousFogEnabled;

	private bool previousUseVanillaUnexplored;

	private bool vanillaRebuildPending;

	private Rect mapScreenRect;

	private bool ready;

	public SightGrid sight;

	private volatile int ticksGame;

	private volatile float tickRateMultiplier;

	private int updateNum;

	private volatile int screenMinU;

	private volatile int screenMinV;

	private volatile int screenMaxU;

	private volatile int screenMaxV;

	private byte[] sightGlowBuckets;

	private int[] shotRevealLastTick;

	private int sightGlowBlocksX;

	private int sightGlowBlocksZ;

	private volatile int sightGlowLastRefreshTick = -9999;

	private int backgroundNextU;

	private int backgroundNextV;

	public WallGrid walls;

	private volatile bool _cachedIsPlayerHome;

	private volatile bool[] _indoorRoomCache;

	private volatile bool[] _indoorProtectCache;

	private int _indoorCacheLastTick = -9999;

	private const int INDOOR_CACHE_REBUILD_INTERVAL = 120;

	private bool[] _indoorCacheBuffer;

	private bool[] _indoorExpandBuffer;

	private bool[] _indoorProtectBuffer;

	private bool[] _indoorProtectExpBuffer;

	internal static bool IsGravshipLandingSelectionActive
	{
		get
		{
			if (!ModsConfig.OdysseyActive)
			{
				return false;
			}
			try
			{
				if (Current.ProgramState != ProgramState.Playing)
				{
					return false;
				}
				WorldComponent_GravshipController ctrl = Find.GravshipController;
				if (ctrl == null)
				{
					return false;
				}
				return ctrl.LandingAreaConfirmationInProgress || WorldComponent_GravshipController.CutsceneInProgress;
			}
			catch
			{
				return false;
			}
		}
	}

	internal bool EffectiveUseVanillaUnexplored
	{
		get
		{
			if (Finder.Settings.FogOfWar_UseVanillaUnexplored)
			{
				return !IsGravshipLandingSelectionActive;
			}
			return false;
		}
	}

	public float SkyGlow { get; private set; }

	static MapComponent_FogGrid()
	{
		fogTex = new Texture2D(16, 16, TextureFormat.RGBAFloat, mipChain: true);
		fogTex.Apply();
		mesh = CombatAI_MeshMaker.NewPlaneMesh(Vector2.zero, Vector2.one * 16f);
		fogShader = AssetBundleDatabase.Get<Shader>("assets/fogshader.shader");
	}

	public MapComponent_FogGrid(Map map)
		: base(map)
	{
		alive = true;
		spotsQueued = new HashSet<ITempSpot>(16);
		spotBuffer = new List<Vector3>(256);
		asyncActions = new AsyncActions();
		cellIndices = map.cellIndices;
		mapRect = new Rect(0f, 0f, CellIndicesCompat.GetMapSizeX(cellIndices), CellIndicesCompat.GetMapSizeZ(cellIndices));
		fogState = new CellFogState[map.cellIndices.NumGridCells];
		shotRevealLastTick = new int[map.cellIndices.NumGridCells];
		for (int i = 0; i < shotRevealLastTick.Length; i++)
		{
			shotRevealLastTick[i] = -9999;
		}
		sightGlowBlocksX = Mathf.Max(1, Mathf.CeilToInt((float)CellIndicesCompat.GetMapSizeX(cellIndices) / 6f));
		sightGlowBlocksZ = Mathf.Max(1, Mathf.CeilToInt((float)CellIndicesCompat.GetMapSizeZ(cellIndices) / 6f));
		sightGlowBuckets = new byte[sightGlowBlocksX * sightGlowBlocksZ];
		grid2d = new ISection[Mathf.CeilToInt((float)CellIndicesCompat.GetMapSizeX(cellIndices) / 16f)][];
	}

	public byte GetSightGlowBucket(IntVec3 cell)
	{
		byte[] cache = sightGlowBuckets;
		if (cache == null || cache.Length == 0)
		{
			return 0;
		}
		int x = Mathf.Clamp(cell.x, 0, CellIndicesCompat.GetMapSizeX(cellIndices) - 1);
		int z = Mathf.Clamp(cell.z, 0, CellIndicesCompat.GetMapSizeZ(cellIndices) - 1);
		int bx = x / 6;
		int bz = z / 6;
		int index = bz * sightGlowBlocksX + bx;
		if ((uint)index >= (uint)cache.Length)
		{
			return 0;
		}
		return cache[index];
	}

	private void RefreshSightGlowCacheIfNeeded()
	{
		if (!Finder.Settings.NewSightSystem_Enabled || ticksGame - sightGlowLastRefreshTick < 15)
		{
			return;
		}
		if (glow == null)
		{
			glow = map?.glowGrid;
		}
		if (glow == null || map == null)
		{
			return;
		}
		int mapSizeX = CellIndicesCompat.GetMapSizeX(cellIndices);
		int mapSizeZ = CellIndicesCompat.GetMapSizeZ(cellIndices);
		byte[] cache = sightGlowBuckets;
		if (cache == null || cache.Length != sightGlowBlocksX * sightGlowBlocksZ)
		{
			cache = (sightGlowBuckets = new byte[sightGlowBlocksX * sightGlowBlocksZ]);
		}
		for (int bz = 0; bz < sightGlowBlocksZ; bz++)
		{
			int sampleZ = Mathf.Min(bz * 6 + 3, mapSizeZ - 1);
			for (int bx = 0; bx < sightGlowBlocksX; bx++)
			{
				int sampleX = Mathf.Min(bx * 6 + 3, mapSizeX - 1);
				float glowVal = Mathf.Clamp01(glow.GroundGlowAt(new IntVec3(sampleX, 0, sampleZ)));
				int bucket = Mathf.Clamp(Mathf.RoundToInt(glowVal * 15f), 0, 15);
				cache[bz * sightGlowBlocksX + bx] = (byte)bucket;
			}
		}
		sightGlowLastRefreshTick = ticksGame;
	}

	public override void FinalizeInit()
	{
		base.FinalizeInit();
		asyncActions.Start();
		map.events.RegionsRoomsChanged += OnRegionsRoomsChanged;
	}

	public override void ExposeData()
	{
		base.ExposeData();
		try
		{
			if (Scribe.mode == LoadSaveMode.Saving)
			{
				_fogSaveVersion = 1;
				Scribe_Values.Look<byte>(ref _fogSaveVersion, "fogSaveVersion", 0);
			}
			if (Scribe.mode == LoadSaveMode.LoadingVars)
			{
				Scribe_Values.Look<byte>(ref _fogSaveVersion, "fogSaveVersion", 0);
			}
			if (Scribe.mode != LoadSaveMode.PostLoadInit)
			{
				return;
			}
			try
			{
				initialized = false;
				ready = false;
				InitializeFogStateFromVanilla();
				RecomputeOnceMainThread();
				if (Finder.Settings.FogOfWar_UseVanillaUnexplored)
				{
					ApplyVanillaUnexploredOverlay();
				}
				if (_fogSaveVersion == 0 && Finder.Settings.FogOfWar_Enabled)
				{
					LongEventHandler.ExecuteWhenFinished(delegate
					{
						Find.LetterStack.ReceiveLetter("[CAI-5000] Legacy save detected", "[CAI-5000] Legacy save detected: the fog-of-war state may be incorrect. Please open Mod Settings → CAI-5000 → Fog of War and click \"Reinitialize fog from scratch\" to fix it.", LetterDefOf.NegativeEvent);
					});
				}
			}
			catch (Exception arg)
			{
				Log.Error($"MapComponent_FogGrid: error during PostLoadInit recompute: {arg}");
			}
		}
		catch (Exception arg2)
		{
			Log.Error($"MapComponent_FogGrid: ExposeData error: {arg2}");
		}
	}

	public bool IsFogged(IntVec3 cell)
	{
		if (map == null || fogState == null)
		{
			return false;
		}
		if (!cell.IsValid || !cell.InBounds(map))
		{
			return false;
		}
		int index;
		try
		{
			index = cellIndices.CellToIndex(cell);
		}
		catch
		{
			return false;
		}
		return IsFogged(index);
	}

	public bool IsFogged(int index)
	{
		Settings settings = Finder.Settings;
		if (settings == null || !settings.FogOfWar_Enabled)
		{
			return false;
		}
		if (map == null || fogState == null)
		{
			return false;
		}
		bool isPlayerHome = _cachedIsPlayerHome;
		if (settings.FogOfWar_DisableOnPlayerMap && isPlayerHome)
		{
			return map.fogGrid?.IsFogged(index) ?? false;
		}
		if (isPlayerHome && settings.FogOfWar_IndoorVisible)
		{
			bool[] cache = _indoorRoomCache;
			if (cache != null && index >= 0 && index < cache.Length && cache[index])
			{
				return false;
			}
		}
		if (index >= 0 && index < cellIndices.NumGridCells && index < fogState.Length)
		{
			return fogState[index] != CellFogState.VanillaExplored;
		}
		return false;
	}

	internal void ClearCAIFogBitsForSave()
	{
		if (map?.fogGrid == null)
		{
			return;
		}
		for (int i = 0; i < fogState.Length; i++)
		{
			if (fogState[i] == CellFogState.CAIFogged)
			{
				WriteNativeFogBit(i, value: false);
			}
		}
	}

	internal void RestoreCAIFogBitsAfterSave()
	{
		if (!EffectiveUseVanillaUnexplored || map?.fogGrid == null)
		{
			return;
		}
		for (int i = 0; i < fogState.Length; i++)
		{
			if (fogState[i] == CellFogState.CAIFogged)
			{
				WriteNativeFogBit(i, value: true);
			}
		}
	}

	public void RestoreAllAppliedWarFog()
	{
		try
		{
			int cleared = 0;
			for (int i = 0; i < fogState.Length; i++)
			{
				if (fogState[i] == CellFogState.CAIFogged)
				{
					WriteNativeFogBit(i, value: false);
					fogState[i] = CellFogState.VanillaExplored;
					cleared++;
				}
			}
			for (int u = 0; u < grid2d.Length; u++)
			{
				if (grid2d[u] == null)
				{
					continue;
				}
				for (int v = 0; v < grid2d[u].Length; v++)
				{
					ISection sec = grid2d[u][v];
					if (sec != null)
					{
						sec.dirty = true;
						for (int ci = 0; ci < sec.cells.Length; ci++)
						{
							sec.cells[ci] = 0f;
						}
					}
				}
			}
			if (map?.mapDrawer != null)
			{
				foreach (IntVec3 cell in map.AllCells)
				{
					map.mapDrawer.MapMeshDirty(cell, (ulong)MapMeshFlagDefOf.FogOfWar | (ulong)MapMeshFlagDefOf.Things);
				}
			}
			if (Finder.Settings.Debug)
			{
				Log.Message($"MapComponent_FogGrid: restored {cleared} CAIFogged cells for map {map}");
			}
		}
		catch (Exception arg)
		{
			Log.Error($"MapComponent_FogGrid: error in RestoreAllAppliedWarFog for map {map}: {arg}");
		}
	}

	public void RecomputeOnceMainThread()
	{
		if (!ready)
		{
			sight = map.GetComp_Fast<SightTracker>()?.colonistsAndFriendlies;
			walls = map.GetComp_Fast<WallGrid>();
			glow = map.glowGrid;
			ready = sight != null;
		}
		if (!ready || grid2d == null)
		{
			return;
		}
		for (int u = 0; u < grid2d.Length; u++)
		{
			ISection[] inner = grid2d[u];
			if (inner == null)
			{
				continue;
			}
			foreach (ISection sec in inner)
			{
				if (sec != null)
				{
					sec.Update(runOnMainThread: true);
					sec.ApplyFogged();
				}
			}
		}
		asyncActions.ExecuteMainThreadActions();
	}

	public void ApplyVanillaUnexploredOverlay()
	{
		try
		{
			InitializeFogStateFromVanilla();
			for (int i = 0; i < fogState.Length; i++)
			{
				if (fogState[i] == CellFogState.CAIFogged)
				{
					WriteNativeFogBit(i, value: true);
				}
			}
			foreach (IntVec3 c in map.AllCells)
			{
				map.mapDrawer.MapMeshDirty(c, (ulong)MapMeshFlagDefOf.FogOfWar | (ulong)MapMeshFlagDefOf.Things);
			}
			if (Finder.Settings.Debug)
			{
				Log.Message($"MapComponent_FogGrid: Applied DeepWarFog visual overlay for map {map}");
			}
		}
		catch (Exception arg)
		{
			Log.Error($"MapComponent_FogGrid: error while applying DeepWarFog visual overlay for map {map}: {arg}");
		}
	}

	public void ScheduleVanillaUnexploredRebuild()
	{
		if (Finder.Settings.FogOfWar_Enabled && EffectiveUseVanillaUnexplored && (!Finder.Settings.FogOfWar_DisableOnPlayerMap || !map.IsPlayerHome) && !vanillaRebuildPending)
		{
			vanillaRebuildPending = true;
			asyncActions.EnqueueMainThreadAction(delegate
			{
				vanillaRebuildPending = false;
				ApplyVanillaUnexploredOverlay();
			});
		}
	}

	public void ScheduleOnVanillaFloodUnfog()
	{
		if (!Finder.Settings.FogOfWar_Enabled || (Finder.Settings.FogOfWar_DisableOnPlayerMap && map.IsPlayerHome))
		{
			return;
		}
		asyncActions.EnqueueMainThreadAction(delegate
		{
			FogGrid_IsFogged_Patch.PushSuppressDeepFogForVanillaChecks();
			try
			{
				InitializeFogStateFromVanilla();
			}
			finally
			{
				FogGrid_IsFogged_Patch.PopSuppressDeepFogForVanillaChecks();
			}
			if (EffectiveUseVanillaUnexplored)
			{
				for (int i = 0; i < fogState.Length; i++)
				{
					if (fogState[i] == CellFogState.CAIFogged)
					{
						WriteNativeFogBit(i, value: true);
					}
				}
			}
			if (map?.mapDrawer != null)
			{
				foreach (IntVec3 current in map.AllCells)
				{
					map.mapDrawer.MapMeshDirty(current, (ulong)MapMeshFlagDefOf.FogOfWar | (ulong)MapMeshFlagDefOf.Things);
				}
			}
		});
	}

	public void ReinitializeFogFromScratch()
	{
		if (map?.fogGrid == null)
		{
			return;
		}
		try
		{
			for (int i = 0; i < fogState.Length; i++)
			{
				fogState[i] = CellFogState.VanillaUnexplored;
				WriteNativeFogBit(i, value: true);
			}
			foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
			{
				if (pawn.Faction != null && pawn.Faction.IsPlayer)
				{
					FloodFillerFog.FloodUnfog(pawn.Position, map);
				}
			}
			FogGrid_IsFogged_Patch.PushSuppressDeepFogForVanillaChecks();
			try
			{
				InitializeFogStateFromVanilla();
			}
			finally
			{
				FogGrid_IsFogged_Patch.PopSuppressDeepFogForVanillaChecks();
			}
			if (EffectiveUseVanillaUnexplored)
			{
				for (int j = 0; j < fogState.Length; j++)
				{
					if (fogState[j] == CellFogState.CAIFogged)
					{
						WriteNativeFogBit(j, value: true);
					}
				}
			}
			if (map?.mapDrawer != null)
			{
				foreach (IntVec3 cell in map.AllCells)
				{
					map.mapDrawer.MapMeshDirty(cell, (ulong)MapMeshFlagDefOf.FogOfWar | (ulong)MapMeshFlagDefOf.Things);
				}
			}
			RecomputeOnceMainThread();
			Log.Message($"MapComponent_FogGrid: ReinitializeFogFromScratch completed for map {map}");
		}
		catch (Exception arg)
		{
			Log.Error($"MapComponent_FogGrid: error in ReinitializeFogFromScratch: {arg}");
		}
	}

	public void ApplyWarFogChangeMainThread(int index)
	{
		if (Finder.Settings.FogOfWar_DisableOnPlayerMap && map.IsPlayerHome)
		{
			return;
		}
		int mapSizeX = map.Size.x;
		int x = index % mapSizeX;
		int z = index / mapSizeX;
		IntVec3 cell = new IntVec3(x, 0, z);
		map.mapDrawer.MapMeshDirty(cell, (ulong)MapMeshFlagDefOf.FogOfWar | (ulong)MapMeshFlagDefOf.Things);
		if (!EffectiveUseVanillaUnexplored || map?.fogGrid == null)
		{
			return;
		}
		try
		{
			switch (fogState[index])
			{
			case CellFogState.CAIFogged:
				WriteNativeFogBit(index, value: true);
				break;
			case CellFogState.VanillaExplored:
				WriteNativeFogBit(index, value: false);
				break;
			}
		}
		catch
		{
		}
	}

	private object GetOrCacheNativeFog()
	{
		if (_cachedNativeFog != null)
		{
			return _cachedNativeFog;
		}
		if (map?.fogGrid == null)
		{
			return null;
		}
		if (_cachedFogGridField == null)
		{
			_cachedFogGridField = typeof(FogGrid).GetField("fogGrid", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		}
		if (_cachedFogGridField == null)
		{
			return null;
		}
		_cachedNativeFog = _cachedFogGridField.GetValue(map.fogGrid);
		if (_cachedNativeFog != null)
		{
			Type t = _cachedNativeFog.GetType();
			_cachedNativeFogSet = t.GetMethod("Set", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[2]
			{
				typeof(int),
				typeof(bool)
			}, null) ?? t.GetMethod("Set", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[1] { typeof(int) }, null);
			_cachedNativeFogIndexer = t.GetProperty("Item", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		}
		return _cachedNativeFog;
	}

	private void WriteNativeFogBit(int index, bool value)
	{
		object nativeFog = GetOrCacheNativeFog();
		if (nativeFog == null)
		{
			return;
		}
		try
		{
			if (_cachedNativeFogSet != null)
			{
				ParameterInfo[] p = _cachedNativeFogSet.GetParameters();
				if (p.Length == 2)
				{
					_cachedNativeFogSet.Invoke(nativeFog, new object[2] { index, value });
				}
			}
			else if (_cachedNativeFogIndexer != null && _cachedNativeFogIndexer.CanWrite)
			{
				_cachedNativeFogIndexer.SetValue(nativeFog, value, new object[1] { index });
			}
		}
		catch
		{
		}
	}

	private void OnRegionsRoomsChanged()
	{
		if (!map.IsPlayerHome)
		{
			return;
		}
		_indoorCacheLastTick = -9999;
		try
		{
			int mapSizeX = map.Size.x;
			int mapSizeZ = map.Size.z;
			RegionGrid rg = map.regionGrid;
			int[] dx = new int[8] { -1, 0, 1, -1, 1, -1, 0, 1 };
			int[] dz = new int[8] { -1, -1, -1, 0, 0, 1, 1, 1 };
			foreach (Room room in map.regionAndRoomUpdater.roomLookup.Values)
			{
				if (!room.ProperRoom || room.Dereferenced)
				{
					continue;
				}
				bool roomHasUnexplored = false;
				foreach (IntVec3 cell in room.Cells)
				{
					int idx = cellIndices.CellToIndex(cell);
					if ((uint)idx < (uint)fogState.Length && fogState[idx] == CellFogState.VanillaUnexplored)
					{
						roomHasUnexplored = true;
						break;
					}
				}
				if (roomHasUnexplored)
				{
					continue;
				}
				foreach (IntVec3 cell2 in room.Cells)
				{
					int idx2 = cellIndices.CellToIndex(cell2);
					ClearCAICell(idx2, cell2);
					int cx = cell2.x;
					int cz = cell2.z;
					for (int d = 0; d < 8; d++)
					{
						int nx = cx + dx[d];
						int nz = cz + dz[d];
						if ((uint)nx < (uint)mapSizeX && (uint)nz < (uint)mapSizeZ)
						{
							int ni = nz * mapSizeX + nx;
							Region nReg = rg.GetValidRegionAt_NoRebuild(new IntVec3(nx, 0, nz));
							if (nReg == null || nReg.type == RegionType.Portal || (nReg.Room != null && nReg.Room.ProperRoom))
							{
								ClearCAICell(ni, new IntVec3(nx, 0, nz));
							}
						}
					}
				}
			}
		}
		catch
		{
		}
		void ClearCAICell(int num, IntVec3 loc)
		{
			if ((uint)num < (uint)fogState.Length && fogState[num] == CellFogState.CAIFogged)
			{
				fogState[num] = CellFogState.VanillaExplored;
				WriteNativeFogBit(num, value: false);
				map.mapDrawer.MapMeshDirty(loc, (ulong)MapMeshFlagDefOf.FogOfWar | (ulong)MapMeshFlagDefOf.Things);
			}
		}
	}

	private void RebuildIndoorRoomCache()
	{
		if (map == null)
		{
			return;
		}
		int count = cellIndices.NumGridCells;
		int mapSizeX = map.Size.x;
		int mapSizeZ = map.Size.z;
		if (_indoorCacheBuffer == null || _indoorCacheBuffer.Length != count)
		{
			_indoorCacheBuffer = new bool[count];
		}
		if (_indoorExpandBuffer == null || _indoorExpandBuffer.Length != count)
		{
			_indoorExpandBuffer = new bool[count];
		}
		if (_indoorProtectBuffer == null || _indoorProtectBuffer.Length != count)
		{
			_indoorProtectBuffer = new bool[count];
		}
		if (_indoorProtectExpBuffer == null || _indoorProtectExpBuffer.Length != count)
		{
			_indoorProtectExpBuffer = new bool[count];
		}
		bool[] cache = _indoorCacheBuffer;
		bool[] expanded = _indoorExpandBuffer;
		bool[] protect = _indoorProtectBuffer;
		bool[] protectExp = _indoorProtectExpBuffer;
		Array.Clear(cache, 0, count);
		Array.Clear(expanded, 0, count);
		Array.Clear(protect, 0, count);
		Array.Clear(protectExp, 0, count);
		if (Finder.Settings.FogOfWar_IndoorVisible)
		{
			foreach (Room room in map.regionAndRoomUpdater.roomLookup.Values)
			{
				if (!room.ProperRoom || room.Dereferenced)
				{
					continue;
				}
				bool hasUnexplored = false;
				foreach (IntVec3 cell in room.Cells)
				{
					int idx = cellIndices.CellToIndex(cell);
					if ((uint)idx < (uint)count && fogState[idx] == CellFogState.VanillaUnexplored)
					{
						hasUnexplored = true;
						break;
					}
				}
				if (hasUnexplored)
				{
					continue;
				}
				foreach (IntVec3 cell2 in room.Cells)
				{
					int idx2 = cellIndices.CellToIndex(cell2);
					if ((uint)idx2 < (uint)count)
					{
						protect[idx2] = true;
						cache[idx2] = true;
					}
				}
			}
		}
		Array.Copy(cache, expanded, count);
		Array.Copy(protect, protectExp, count);
		RegionGrid regionGrid = map.regionGrid;
		int[] dx = new int[8] { -1, 0, 1, -1, 1, -1, 0, 1 };
		int[] dz = new int[8] { -1, -1, -1, 0, 0, 1, 1, 1 };
		for (int i = 0; i < count; i++)
		{
			bool doVis = cache[i];
			bool doPro = protect[i];
			if (!doVis && !doPro)
			{
				continue;
			}
			int cx = i % mapSizeX;
			int cz = i / mapSizeX;
			for (int d = 0; d < 8; d++)
			{
				int nx = cx + dx[d];
				int nz = cz + dz[d];
				if ((uint)nx >= (uint)mapSizeX || (uint)nz >= (uint)mapSizeZ)
				{
					continue;
				}
				int ni = nz * mapSizeX + nx;
				Region nRegion = regionGrid.GetValidRegionAt_NoRebuild(new IntVec3(nx, 0, nz));
				if (nRegion == null || nRegion.type == RegionType.Portal || (nRegion.Room != null && nRegion.Room.ProperRoom))
				{
					if (doVis && !expanded[ni])
					{
						expanded[ni] = true;
					}
					if (doPro && !protectExp[ni])
					{
						protectExp[ni] = true;
					}
				}
			}
		}
		_indoorRoomCache = expanded;
		_indoorProtectCache = protectExp;
		_indoorExpandBuffer = cache;
		_indoorCacheBuffer = expanded;
		_indoorProtectExpBuffer = protect;
		_indoorProtectBuffer = protectExp;
	}

	private void InitializeFogStateFromVanilla()
	{
		if (map?.fogGrid == null)
		{
			return;
		}
		try
		{
			for (int i = 0; i < fogState.Length; i++)
			{
				if (fogState[i] != CellFogState.CAIFogged)
				{
					fogState[i] = (map.fogGrid.IsFogged(i) ? CellFogState.VanillaUnexplored : CellFogState.VanillaExplored);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Error($"MapComponent_FogGrid: error in InitializeFogStateFromVanilla: {arg}");
		}
	}

	private void ClearVanillaFogBitsOnly()
	{
		try
		{
			for (int i = 0; i < fogState.Length; i++)
			{
				if (fogState[i] == CellFogState.CAIFogged)
				{
					WriteNativeFogBit(i, value: false);
				}
			}
			if (map?.mapDrawer != null)
			{
				foreach (IntVec3 cell in map.AllCells)
				{
					map.mapDrawer.MapMeshDirty(cell, (ulong)MapMeshFlagDefOf.FogOfWar | (ulong)MapMeshFlagDefOf.Things);
				}
			}
			if (Finder.Settings.Debug)
			{
				Log.Message($"MapComponent_FogGrid: cleared vanilla fog bits (CAI state retained) for map {map}");
			}
		}
		catch (Exception arg)
		{
			Log.Error($"MapComponent_FogGrid: error in ClearVanillaFogBitsOnly: {arg}");
		}
	}

	public override void MapComponentUpdate()
	{
		try
		{
			_cachedIsPlayerHome = map.IsPlayerHome;
		}
		catch
		{
		}
		if (Finder.Settings.FogOfWar_Enabled && !previousFogEnabled)
		{
			previousFogEnabled = true;
		}
		if (previousFogEnabled && !Finder.Settings.FogOfWar_Enabled)
		{
			asyncActions.EnqueueMainThreadAction(RestoreAllAppliedWarFog);
			previousFogEnabled = false;
			return;
		}
		if (EffectiveUseVanillaUnexplored != previousUseVanillaUnexplored)
		{
			if (EffectiveUseVanillaUnexplored)
			{
				asyncActions.EnqueueMainThreadAction(ApplyVanillaUnexploredOverlay);
			}
			else
			{
				asyncActions.EnqueueMainThreadAction(ClearVanillaFogBitsOnly);
			}
			previousUseVanillaUnexplored = EffectiveUseVanillaUnexplored;
		}
		if (!initialized && Finder.Settings.FogOfWar_Enabled)
		{
			initialized = true;
			InitializeFogStateFromVanilla();
			for (int i = 0; i < grid2d.Length; i++)
			{
				grid2d[i] = new ISection[Mathf.CeilToInt((float)CellIndicesCompat.GetMapSizeZ(cellIndices) / 16f)];
				for (int j = 0; j < grid2d[i].Length; j++)
				{
					grid2d[i][j] = new ISection(this, new Rect(new Vector2(i * 16, j * 16), Vector2.one * 16f), mapRect, mesh, fogTex, fogShader);
				}
			}
			asyncActions.EnqueueOffThreadAction(OffThreadLoop);
		}
		if (!alive || !Finder.Settings.FogOfWar_Enabled)
		{
			return;
		}
		if (Find.CurrentMap != map)
		{
			ready = false;
		}
		else
		{
			if (WorldRendererUtility.WorldRendered)
			{
				return;
			}
			ticksGame = GenTicks.TicksGame;
			try
			{
				tickRateMultiplier = Find.TickManager?.TickRateMultiplier ?? 1f;
			}
			catch
			{
				tickRateMultiplier = 1f;
			}
			if (!ready)
			{
				sight = map.GetComp_Fast<SightTracker>().colonistsAndFriendlies;
				walls = map.GetComp_Fast<WallGrid>();
				glow = map.glowGrid;
				ready = sight != null;
			}
			if (ready)
			{
				RefreshSightGlowCacheIfNeeded();
			}
			base.MapComponentUpdate();
			if (ready)
			{
				SkyGlow = map.skyManager.CurSkyGlow;
				Rect rect = default(Rect);
				CellRect cellRect = Find.CameraDriver.CurrentViewRect;
				rect.xMin = Mathf.Clamp(cellRect.minX - 16, 0, CellIndicesCompat.GetMapSizeX(cellIndices));
				rect.xMax = Mathf.Clamp(cellRect.maxX + 16, 0, CellIndicesCompat.GetMapSizeX(cellIndices));
				rect.yMin = Mathf.Clamp(cellRect.minZ - 16, 0, CellIndicesCompat.GetMapSizeZ(cellIndices));
				rect.yMax = Mathf.Clamp(cellRect.maxZ + 16, 0, CellIndicesCompat.GetMapSizeZ(cellIndices));
				mapScreenRect = rect;
				screenMinU = Mathf.FloorToInt(mapScreenRect.xMin / 16f);
				screenMinV = Mathf.FloorToInt(mapScreenRect.yMin / 16f);
				screenMaxU = Mathf.FloorToInt(mapScreenRect.xMax / 16f);
				screenMaxV = Mathf.FloorToInt(mapScreenRect.yMax / 16f);
				if (map.IsPlayerHome && ticksGame - _indoorCacheLastTick >= 120)
				{
					_indoorCacheLastTick = ticksGame;
					RebuildIndoorRoomCache();
				}
				asyncActions.ExecuteMainThreadActions();
				DrawFog(Mathf.FloorToInt(mapScreenRect.xMin / 16f), Mathf.FloorToInt(mapScreenRect.yMin / 16f), Mathf.FloorToInt(mapScreenRect.xMax / 16f), Mathf.FloorToInt(mapScreenRect.yMax / 16f));
			}
		}
	}

	public void RevealSpot(IntVec3 cell, float radius, int duration, bool applyRangeMultiplier = true)
	{
		ITempSpot spot = new ITempSpot
		{
			center = cell
		};
		float rangeMul = (applyRangeMultiplier ? Finder.Settings.FogOfWar_RangeMultiplier : 1f);
		spot.radius = Maths.Max(radius, 1f) * rangeMul;
		spot.duration = duration;
		lock (_lockerSpots)
		{
			spotsQueued.Add(spot);
		}
	}

	public void RevealShotSpot(IntVec3 cell, float muzzleScale)
	{
		if (map == null || !cell.IsValid || !cell.InBounds(map))
		{
			return;
		}
		int now = GenTicks.TicksGame;
		int index = cellIndices.CellToIndex(cell);
		if (shotRevealLastTick != null && index >= 0 && index < shotRevealLastTick.Length)
		{
			if (now - shotRevealLastTick[index] < 20)
			{
				return;
			}
			shotRevealLastTick[index] = now;
		}
		float norm = Mathf.Clamp01(muzzleScale / 6f);
		float radius = Mathf.Lerp(1.4f, 3f, norm);
		RevealSpot(cell, radius, 90, applyRangeMultiplier: false);
	}

	public override void MapRemoved()
	{
		RestoreAllAppliedWarFog();
		sightGlowBuckets = null;
		shotRevealLastTick = null;
		map.events.RegionsRoomsChanged -= OnRegionsRoomsChanged;
		alive = false;
		asyncActions.Kill();
		base.MapRemoved();
	}

	private void DrawFog(int minU, int minV, int maxU, int maxV)
	{
		if (Finder.Settings.FogOfWar_DisableOnPlayerMap && map.IsPlayerHome && Find.CurrentMap == map)
		{
			return;
		}
		maxU = Mathf.Clamp(Maths.Max(maxU, minU + 1), 0, grid2d.Length - 1);
		minU = Mathf.Clamp(minU - 1, 0, grid2d.Length - 1);
		maxV = Mathf.Clamp(Maths.Max(maxV, minV + 1), 0, grid2d[0].Length - 1);
		minV = Mathf.Clamp(minV - 1, 0, grid2d[0].Length - 1);
		bool update = updateNum % 2 == 0;
		bool updateForced = updateNum % 4 == 0;
		float color = Finder.Settings.FogOfWar_FogColor;
		for (int u = minU; u <= maxU; u++)
		{
			for (int v = minV; v <= maxV; v++)
			{
				ISection section = grid2d[u][v];
				if (section.s_color != color)
				{
					section.ApplyColor();
				}
				if (updateForced || (update && section.dirty))
				{
					section.ApplyFogged();
				}
				section.Draw();
			}
		}
		updateNum++;
	}

	private void OffThreadLoop()
	{
		Stopwatch stopwatch = new Stopwatch();
		List<ITempSpot> spots = new List<ITempSpot>();
		while (alive)
		{
			stopwatch.Restart();
			if (ready && Finder.Settings.FogOfWar_Enabled)
			{
				lock (_lockerSpots)
				{
					if (spotsQueued.Count > 0)
					{
						spots.AddRange(spotsQueued);
						spotsQueued.Clear();
					}
				}
				if (spots.Count > 0)
				{
					int ticks = ticksGame;
					while (spots.Count > 0)
					{
						ITempSpot spot = spots.Pop();
						Action<IntVec3, int, int, float> setAction = delegate(IntVec3 cell, int carry, int dist, float coverRating)
						{
							if (cell.InBounds(map))
							{
								int num = cell.x / 16;
								int num2 = cell.z / 16;
								ISection section = grid2d[num][num2];
								if (section != null)
								{
									ITempCell item = new ITempCell
									{
										u = (byte)(cell.x % 16),
										v = (byte)(cell.z % 16),
										val = Mathf.Clamp01(1f - cell.DistanceTo_Fast(spot.center) / spot.radius),
										timestamp = GenTicks.TicksGame,
										duration = (short)spot.duration
									};
									section.extraCells.Add(item);
								}
							}
						};
						setAction(spot.center, 0, 0, 0f);
						ShadowCastingUtility.CastWeighted(map, spot.center, setAction, Mathf.CeilToInt(spot.radius), 16, spotBuffer);
					}
				}
				int visMinU = Mathf.Clamp(screenMinU - 1, 0, grid2d.Length - 1);
				int visMinV = Mathf.Clamp(screenMinV - 1, 0, grid2d[0].Length - 1);
				int visMaxU = Mathf.Clamp(screenMaxU + 1, 0, grid2d.Length - 1);
				int visMaxV = Mathf.Clamp(screenMaxV + 1, 0, grid2d[0].Length - 1);
				for (int u = visMinU; u <= visMaxU; u++)
				{
					for (int v = visMinV; v <= visMaxV; v++)
					{
						grid2d[u][v].Update();
					}
				}
				int bgBudget = Mathf.Clamp(Mathf.CeilToInt(16f * tickRateMultiplier), 4, grid2d.Length * grid2d[0].Length);
				int totalU = grid2d.Length;
				int totalV = grid2d[0].Length;
				while (bgBudget > 0)
				{
					if (backgroundNextU >= totalU)
					{
						backgroundNextU = 0;
						backgroundNextV = 0;
					}
					grid2d[backgroundNextU][backgroundNextV].Update();
					bgBudget--;
					backgroundNextV++;
					if (backgroundNextV >= totalV)
					{
						backgroundNextV = 0;
						backgroundNextU++;
					}
				}
				stopwatch.Stop();
				float elapsed = (float)stopwatch.ElapsedTicks / (float)Stopwatch.Frequency;
				float multiplier = tickRateMultiplier;
				if (multiplier < 1f)
				{
					multiplier = 1f;
				}
				float frameTarget = 0.016f / multiplier;
				float remaining = frameTarget - elapsed;
				if (!(remaining > 0f))
				{
					continue;
				}
				if (remaining > 0.005f)
				{
					int sleepMs = Mathf.FloorToInt((remaining - 0.003f) * 1000f);
					if (sleepMs > 0)
					{
						Thread.Sleep(sleepMs);
					}
				}
				while ((float)stopwatch.ElapsedTicks / (float)Stopwatch.Frequency < frameTarget)
				{
					Thread.SpinWait(10);
				}
			}
			else
			{
				Thread.Sleep(100);
			}
		}
	}
}
