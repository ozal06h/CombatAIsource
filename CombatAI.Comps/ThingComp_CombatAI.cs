using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using CombatAI.Abilities;
using CombatAI.Compatibility;
using CombatAI.R;
using CombatAI.Squads;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace CombatAI.Comps;

public class ThingComp_CombatAI : ThingComp
{
	private readonly Dictionary<Thing, AIEnvAgentInfo> allAllies;

	private readonly Dictionary<Thing, AIEnvAgentInfo> allEnemies;

	private readonly List<Pawn> escorts = new List<Pawn>();

	private readonly List<Thing> rangedEnemiesTargetingSelf = new List<Thing>(4);

	private readonly List<IntVec3> sapperNodes = new List<IntVec3>();

	private int aggroTicks;

	private LocalTargetInfo aggroTarget;

	private Thing _bestEnemy;

	private int _last;

	private int _sap;

	public Pawn_AbilityCaster abilities;

	public List<JobLog> jobLogs;

	public Squad squad;

	private ArmorReport armor;

	private IntVec3 cellBefore = IntVec3.Invalid;

	private IntVec3 cellAhead = IntVec3.Invalid;

	public AIAgentData data;

	public Pawn_CustomDutyTracker duties;

	public int enemiesInRangeNum;

	private bool findEscorts;

	public LocalTargetInfo forcedTarget = LocalTargetInfo.Invalid;

	public bool aiAutoControl;

	public bool aiSearchAndDestroy;

	public bool aiSearchAndDestroyMelee;

	private int sapperStartTick;

	private bool scanning;

	public Pawn selPawn;

	public SightTracker.SightReader sightReader;

	private int lastTookDamage;

	private int lastScanned;

	private int lastInterupted;

	private int lastRetreated;

	private int lastCEReloadCoverTick;

	private int lastSawEnemies;

	private Vector2 prevEnemyDir = Vector2.zero;

	private int releasedTick;

	public bool IsDeadOrDowned
	{
		get
		{
			if (!selPawn.Dead)
			{
				return selPawn.Downed;
			}
			return true;
		}
	}

	public bool IsSapping
	{
		get
		{
			if (cellBefore.IsValid)
			{
				return sapperNodes.Count > 0;
			}
			return false;
		}
	}

	public bool CanSappOrEscort
	{
		get
		{
			if (!IsSapping)
			{
				return GenTicks.TicksGame - releasedTick > 900;
			}
			return false;
		}
	}

	public bool IsAIAutoControlled
	{
		get
		{
			if (aiAutoControl)
			{
				return selPawn.Drafted;
			}
			return false;
		}
	}

	private bool IsPlayerOverriding
	{
		get
		{
			if (!IsAIAutoControlled)
			{
				return false;
			}
			Job curJob = selPawn.CurJob;
			if (curJob == null)
			{
				return false;
			}
			if (!curJob.playerForced && !curJob.playerInterruptedForced)
			{
				return false;
			}
			if (forcedTarget.IsValid)
			{
				return false;
			}
			int lastAIJobTick = Math.Max(data.LastInterrupted, data.LastRetreated);
			return curJob.startTick > lastAIJobTick;
		}
	}

	public ThingComp_CombatAI()
	{
		allEnemies = new Dictionary<Thing, AIEnvAgentInfo>(32);
		allAllies = new Dictionary<Thing, AIEnvAgentInfo>(32);
		data = new AIAgentData();
	}

	private bool IsMechanoidDestValid(IntVec3 cell)
	{
		if (!IsAIAutoControlled || !selPawn.RaceProps.IsMechanoid)
		{
			return true;
		}
		if (!MechanitorUtility.InMechanitorCommandRange(selPawn, new LocalTargetInfo(selPawn.Position)))
		{
			return true;
		}
		return MechanitorUtility.InMechanitorCommandRange(selPawn, new LocalTargetInfo(cell));
	}

	private bool TryIssueMechanoidReturnToRange()
	{
		if (!IsAIAutoControlled || !selPawn.RaceProps.IsMechanoid)
		{
			return false;
		}
		if (MechanitorUtility.InMechanitorCommandRange(selPawn, new LocalTargetInfo(selPawn.Position)))
		{
			return false;
		}
		Pawn overseer = selPawn.GetOverseer();
		if (overseer == null || !overseer.Spawned || overseer.MapHeld != selPawn.MapHeld)
		{
			return false;
		}
		IntVec3 mechPos = selPawn.Position;
		IntVec3 overseerPos = overseer.Position;
		Vector3 dir = (overseerPos - mechPos).ToVector3().normalized;
		IntVec3 dest = overseerPos;
		for (int step = 1; step <= 60; step++)
		{
			IntVec3 candidate = (mechPos.ToVector3() + dir * step).ToIntVec3();
			if (!candidate.InBounds(selPawn.Map))
			{
				break;
			}
			if (MechanitorUtility.InMechanitorCommandRange(selPawn, new LocalTargetInfo(candidate)))
			{
				dest = candidate;
				break;
			}
		}
		if (selPawn.CurJobDef.Is(JobDefOf.Goto) && selPawn.pather != null && MechanitorUtility.InMechanitorCommandRange(selPawn, new LocalTargetInfo(selPawn.pather.Destination.Cell)))
		{
			return true;
		}
		if (!IsPerformingMeleeAnimation(selPawn))
		{
			selPawn.jobs.ClearQueuedJobs();
			Job returnJob = JobMaker.MakeJob(JobDefOf.Goto, dest);
			returnJob.locomotionUrgency = LocomotionUrgency.Jog;
			returnJob.checkOverrideOnExpire = false;
			selPawn.jobs.StartJob(returnJob, JobCondition.InterruptForced);
			data.LastInterrupted = GenTicks.TicksGame;
		}
		return true;
	}

	private static bool IsPerformingMeleeAnimation(Pawn p)
	{
		try
		{
			if (p == null)
			{
				return false;
			}
			if (p.stances?.curStance != null)
			{
				string sname = p.stances.curStance.GetType().Name.ToLowerInvariant();
				if (sname.Contains("warmup") || sname.Contains("busy"))
				{
					return true;
				}
			}
			Job cj = p.CurJob;
			if (cj != null && cj.def != null)
			{
				string jn = cj.def.defName.ToLowerInvariant();
				if (jn.Contains("duel") || jn.Contains("melee") || jn.Contains("animation") || jn.Contains("am_"))
				{
					return true;
				}
			}
			JobDriver drv = p.jobs?.curDriver;
			if (drv != null)
			{
				string dn = drv.GetType().Name.ToLowerInvariant();
				if (dn.Contains("duel") || dn.Contains("melee") || dn.Contains("animation"))
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private static bool IsEnemyRetreating(Pawn enemy)
	{
		if (enemy == null || enemy.Dead || enemy.Downed)
		{
			return false;
		}
		JobDef curJobDef = enemy.CurJobDef;
		if (curJobDef != null && curJobDef.Is(JobDefOf.Flee))
		{
			return true;
		}
		PawnDuty duty = enemy.mindState?.duty;
		if (duty != null && (duty.Is(DutyDefOf.ExitMapRandom) || duty.Is(DutyDefOf.TravelOrLeave)))
		{
			return true;
		}
		return false;
	}

	private bool TryGetFocusFireTarget(ulong selFlags, Verb verb, out Thing target)
	{
		target = null;
		if (selPawn.Map == null)
		{
			return false;
		}
		float bestScore = -1f;
		Thing bestTarget = null;
		IEnumerator<AIEnvAgentInfo> enumerator = data.Enemies();
		while (enumerator.MoveNext())
		{
			AIEnvAgentInfo info = enumerator.Current;
			if (info.thing == null || !info.thing.Spawned || (sightReader.GetDynamicFriendlyFlags(info.thing.Position) & selFlags) == 0L || !verb.CanHitTarget(info.thing))
			{
				continue;
			}
			Pawn ep = info.thing as Pawn;
			float hpScore = ((ep != null) ? (1f - ep.health.summaryHealth.SummaryHealthPercent) : 0f);
			float throwScore = 0f;
			if (ep != null)
			{
				ThingDef proj = ep.CurrentEffectiveVerb?.verbProps?.defaultProjectile;
				if (proj?.projectile != null && (proj.projectile.flyOverhead || proj.projectile.explosionRadius > 0f))
				{
					throwScore = 1f;
				}
			}
			int allies = 0;
			IEnumerator<AIEnvAgentInfo> ae = data.Allies();
			while (ae.MoveNext())
			{
				if (ae.Current.thing is Pawn a && a.mindState?.enemyTarget == info.thing)
				{
					allies++;
				}
			}
			float score = throwScore * 0.5f + hpScore * 0.35f + Mathf.Min((float)allies * 0.15f, 0.45f) * 0.15f;
			if (score > bestScore)
			{
				bestScore = score;
				bestTarget = info.thing;
			}
		}
		if (bestTarget != null)
		{
			target = bestTarget;
			return true;
		}
		return false;
	}

	private bool TryGetFlankTarget(Verb verb, ulong selFlags, out Thing flankTarget, out IntVec3 flankPos)
	{
		flankTarget = null;
		flankPos = IntVec3.Invalid;
		if (selPawn.Map == null)
		{
			return false;
		}
		IEnumerator<AIEnvAgentInfo> alliesEnum = data.Allies();
		while (alliesEnum.MoveNext())
		{
			if (!(alliesEnum.Current.thing is Pawn ally))
			{
				continue;
			}
			ThingComp_CombatAI allyComp = ally.AI();
			if (allyComp == null)
			{
				continue;
			}
			List<Thing> attackers = allyComp.data.BeingTargetedBy;
			if (attackers == null || attackers.Count == 0)
			{
				continue;
			}
			for (int i = 0; i < attackers.Count; i++)
			{
				Thing attacker = attackers[i];
				if (attacker != null && attacker.Spawned && attacker.HostileTo(selPawn) && verb.CanHitTarget(attacker))
				{
					Vector3 dir = (attacker.Position - ally.Position).ToVector3().normalized;
					Vector3 perp = new Vector3(0f - dir.z, 0f, dir.x);
					if (CastPositionFinder.TryFindCastPosition(new CastPositionRequest
					{
						caster = selPawn,
						target = attacker,
						verb = verb,
						maxRangeFromTarget = verb.EffectiveRange * 0.9f,
						maxRangeFromCaster = Mathf.Max(selPawn.DistanceTo_Fast(attacker) * 1.2f, 12f),
						wantCoverFromTarget = true
					}, out var cell) && cell != selPawn.Position)
					{
						flankTarget = attacker;
						flankPos = cell;
						return true;
					}
				}
			}
		}
		return false;
	}

	private IntVec3? GetLateralSpreadPos(Thing target)
	{
		if (target == null || selPawn.Map == null)
		{
			return null;
		}
		IntVec3 selfPos = selPawn.Position;
		IntVec3 targetPos = target.Position;
		float dx = selfPos.x - targetPos.x;
		float dz = selfPos.z - targetPos.z;
		float len = Mathf.Sqrt(dx * dx + dz * dz);
		if (len < 2f)
		{
			return null;
		}
		float perpX = (0f - dz) / len;
		float perpZ = dx / len;
		int leftCount = 0;
		int rightCount = 0;
		IEnumerator<AIEnvAgentInfo> allies = data.Allies();
		while (allies.MoveNext())
		{
			Thing ally = allies.Current.thing;
			if (ally != null && ally.Spawned && ally != selPawn)
			{
				float side = (float)(ally.Position.x - selfPos.x) * perpX + (float)(ally.Position.z - selfPos.z) * perpZ;
				if (side > 1.5f)
				{
					rightCount++;
				}
				else if (side < -1.5f)
				{
					leftCount++;
				}
			}
		}
		if (leftCount + rightCount < 2)
		{
			return null;
		}
		float sign = ((leftCount <= rightCount) ? (-1f) : 1f);
		float dist = Mathf.Clamp((float)(leftCount + rightCount) * 2.5f, 5f, 14f);
		IntVec3 spread = new IntVec3(selfPos.x + Mathf.RoundToInt(perpX * sign * dist), selfPos.y, selfPos.z + Mathf.RoundToInt(perpZ * sign * dist));
		if (!spread.InBounds(selPawn.Map))
		{
			return null;
		}
		return spread;
	}

	private bool TrySearchAndDestroy()
	{
		bool isMelee = selPawn.CurrentEffectiveVerb?.IsMeleeAttack ?? (selPawn.equipment?.Primary == null || selPawn.equipment.Primary.def.IsMeleeWeapon);
		if (!IsAIAutoControlled || !(isMelee ? aiSearchAndDestroyMelee : aiSearchAndDestroy))
		{
			return false;
		}
		if (IsPlayerOverriding)
		{
			return false;
		}
		Map map = selPawn.Map;
		if (map == null)
		{
			return false;
		}
		float bodySize = selPawn.RaceProps.baseBodySize;
		if (data.InterruptedRecently((int)(30f * bodySize)))
		{
			return false;
		}
		MapComponent_FogGrid fogComp = (Finder.Settings.FogOfWar_Enabled ? map.GetComponent<MapComponent_FogGrid>() : null);
		List<IAttackTarget> potentialTargets = map.attackTargetsCache.GetPotentialTargetsFor(selPawn);
		Thing bestTarget = null;
		float bestDistSqr = float.MaxValue;
		foreach (IAttackTarget attackTarget in potentialTargets)
		{
			if (attackTarget.ThreatDisabled(selPawn) || !AttackTargetFinder.IsAutoTargetable(attackTarget))
			{
				continue;
			}
			Thing t = attackTarget.Thing;
			if (t != null && t.Spawned && (!(t is Pawn tp) || (!tp.Dead && !tp.Downed)) && (fogComp == null || !fogComp.IsFogged(t.Position)))
			{
				float distSqr = t.Position.DistanceToSquared(selPawn.Position);
				if (!(distSqr >= bestDistSqr) && selPawn.CanReach(t, PathEndMode.OnCell, Danger.Deadly))
				{
					bestTarget = t;
					bestDistSqr = distSqr;
				}
			}
		}
		if (bestTarget == null || IsPerformingMeleeAnimation(selPawn))
		{
			return false;
		}
		LocalTargetInfo gotoTarget = new LocalTargetInfo(bestTarget);
		if (selPawn.RaceProps.IsMechanoid && !MechanitorUtility.InMechanitorCommandRange(selPawn, new LocalTargetInfo(bestTarget.Position)))
		{
			IntVec3 mechPos = selPawn.Position;
			IntVec3 targetPos = bestTarget.Position;
			Vector3 dir = (targetPos - mechPos).ToVector3();
			float totalDist = dir.magnitude;
			if (totalDist > 0.01f)
			{
				dir /= totalDist;
				IntVec3 boundaryCell = mechPos;
				for (int step = 1; step <= (int)totalDist + 1; step++)
				{
					IntVec3 candidate = (mechPos.ToVector3() + dir * step).ToIntVec3();
					if (!candidate.InBounds(selPawn.Map) || !MechanitorUtility.InMechanitorCommandRange(selPawn, new LocalTargetInfo(candidate)))
					{
						break;
					}
					boundaryCell = candidate;
				}
				gotoTarget = new LocalTargetInfo(boundaryCell);
			}
		}
		Job gotoJob = JobMaker.MakeJob(JobDefOf.Goto, gotoTarget);
		gotoJob.expiryInterval = 60;
		gotoJob.checkOverrideOnExpire = true;
		gotoJob.collideWithPawns = true;
		gotoJob.locomotionUrgency = (Finder.Settings.Enable_Sprinting ? LocomotionUrgency.Sprint : LocomotionUrgency.Jog);
		selPawn.jobs.ClearQueuedJobs();
		selPawn.jobs.StartJob(gotoJob, JobCondition.InterruptForced);
		data.LastInterrupted = GenTicks.TicksGame;
		return true;
	}

	private bool TryEvadeAreaThreats(Verb verb, ref int progress)
	{
		bool isEnemy = selPawn.Faction == null || !selPawn.Faction.IsPlayerSafe();
		if (!IsAIAutoControlled && !isEnemy)
		{
			return false;
		}
		Map map = selPawn.Map;
		if (map == null)
		{
			return false;
		}
		IntVec3 selPos = selPawn.Position;
		bool needsEvade = false;
		IntVec3 threatCenter = IntVec3.Invalid;
		float evadeRadius = 0f;
		if (!needsEvade && (selPos.GasDensity(map, GasType.ToxGas) > 30 || selPos.GasDensity(map, GasType.BlindSmoke) > 50))
		{
			needsEvade = true;
			threatCenter = selPos;
			evadeRadius = 6f;
		}
		if (!needsEvade)
		{
			List<Thing> fires = map.listerThings.ThingsInGroup(ThingRequestGroup.Fire);
			for (int fi = 0; fi < fires.Count; fi++)
			{
				if ((float)fires[fi].Position.DistanceToSquared(selPos) <= 9f)
				{
					needsEvade = true;
					threatCenter = fires[fi].Position;
					evadeRadius = 5f;
					break;
				}
			}
		}
		if (!needsEvade)
		{
			List<Thing> projectiles = map.listerThings.ThingsInGroup(ThingRequestGroup.Projectile);
			for (int pi = 0; pi < projectiles.Count; pi++)
			{
				if (!(projectiles[pi] is Projectile proj) || (proj.Launcher?.Faction != null && !proj.Launcher.Faction.HostileTo(selPawn.Faction)))
				{
					continue;
				}
				ThingDef pd = proj.def;
				if (pd?.projectile == null || (!pd.projectile.flyOverhead && pd.projectile.explosionRadius <= 0f))
				{
					continue;
				}
				float dangerRadius = pd.projectile.explosionRadius + 4f;
				LocalTargetInfo lti = (proj.intendedTarget.IsValid ? proj.intendedTarget : proj.usedTarget);
				if (lti.IsValid)
				{
					IntVec3 lz = (lti.HasThing ? lti.Thing.Position : lti.Cell);
					if (lz.DistanceTo(selPos) < dangerRadius)
					{
						needsEvade = true;
						threatCenter = lz;
						evadeRadius = dangerRadius + 2f;
						break;
					}
				}
			}
		}
		if (!needsEvade)
		{
			return false;
		}
		progress = 95;
		CoverPositionRequest request = new CoverPositionRequest
		{
			caster = selPawn,
			verb = verb,
			target = (threatCenter.IsValid ? ((LocalTargetInfo)threatCenter) : LocalTargetInfo.Invalid),
			maxRangeFromCaster = Mathf.Clamp(evadeRadius + 2f, 5f, 10f),
			checkBlockChance = false
		};
		if (rangedEnemiesTargetingSelf.Count > 0)
		{
			request.majorThreats = new List<Thing>(rangedEnemiesTargetingSelf);
		}
		if (CoverPositionFinder.TryFindRetreatPosition(request, out var safeCell) && safeCell != selPos && IsMechanoidDestValid(safeCell))
		{
			_last = 90;
			Job job_goto = JobMaker.MakeJob(CombatAI_JobDefOf.CombatAI_Goto_Retreat, safeCell);
			job_goto.expiryInterval = -1;
			job_goto.checkOverrideOnExpire = false;
			job_goto.playerForced = forcedTarget.IsValid;
			job_goto.locomotionUrgency = (Finder.Settings.Enable_Sprinting ? LocomotionUrgency.Sprint : LocomotionUrgency.Jog);
			if (!IsPerformingMeleeAnimation(selPawn))
			{
				selPawn.jobs.ClearQueuedJobs();
				selPawn.jobs.StartJob(job_goto, JobCondition.InterruptForced);
				data.LastRetreated = GenTicks.TicksGame;
			}
			return true;
		}
		return false;
	}

	public override void Initialize(CompProperties props)
	{
		base.Initialize(props);
		selPawn = parent as Pawn;
		if (selPawn == null)
		{
			throw new Exception($"ThingComp_CombatAI initialized for a non pawn {parent}/def:{parent.def}");
		}
	}

	public override void PostDeSpawn(Map map, DestroyMode mode)
	{
		base.PostDeSpawn(map, mode);
		allAllies.Clear();
		allEnemies.Clear();
		escorts.Clear();
		rangedEnemiesTargetingSelf.Clear();
		sapperNodes.Clear();
		aggroTarget = LocalTargetInfo.Invalid;
		data?.PostDeSpawn();
	}

	public override void PostSpawnSetup(bool respawningAfterLoad)
	{
		base.PostSpawnSetup(respawningAfterLoad);
		armor = selPawn.GetArmorReport();
		if (duties == null)
		{
			duties = new Pawn_CustomDutyTracker(selPawn);
		}
		duties.pawn = selPawn;
		if (abilities == null)
		{
			abilities = new Pawn_AbilityCaster(selPawn);
		}
		abilities.pawn = selPawn;
		data.LastInterrupted = GenTicks.TicksGame;
	}

	public override void CompTickRare()
	{
		base.CompTickRare();
		if (!selPawn.Spawned)
		{
			return;
		}
		if (IsDeadOrDowned)
		{
			if (IsSapping || escorts.Count > 0)
			{
				ReleaseEscorts(success: false);
				sapperNodes.Clear();
				cellBefore = IntVec3.Invalid;
				sapperStartTick = -1;
			}
		}
		else
		{
			if (selPawn.IsBurning_Fast())
			{
				return;
			}
			if (!selPawn.Drafted)
			{
				aiSearchAndDestroy = false;
				aiSearchAndDestroyMelee = false;
			}
			if (aggroTicks > 0)
			{
				aggroTicks -= 250;
				if (aggroTicks <= 0)
				{
					if (aggroTarget.IsValid)
					{
						TryAggro(aggroTarget, 0.8f, Rand.Int);
					}
					aggroTarget = LocalTargetInfo.Invalid;
				}
			}
			if (duties != null)
			{
				duties.TickRare();
			}
			TryIssueMechanoidReturnToRange();
			_ = abilities;
			if (selPawn.IsApproachingMeleeTarget(out var target))
			{
				target.GetComp_Fast<ThingComp_CombatAI>()?.Notify_BeingTargeted(selPawn, selPawn.CurrentEffectiveVerb);
			}
			if (IsSapping)
			{
				if (sapperNodes[0].GetEdifice(parent.Map) == null)
				{
					cellBefore = sapperNodes[0];
					sapperNodes.RemoveAt(0);
					if (sapperNodes.Count > 0)
					{
						_sap++;
						TryStartSapperJob();
					}
					else
					{
						ReleaseEscorts(success: true);
						sapperNodes.Clear();
						cellBefore = IntVec3.Invalid;
						sapperStartTick = -1;
					}
				}
				else
				{
					TryStartSapperJob();
				}
			}
			if (!forcedTarget.IsValid || (Mod_CE.active && (selPawn.CurJobDef.Is(Mod_CE.ReloadWeapon) || selPawn.CurJobDef.Is(Mod_CE.HunkerDown))))
			{
				return;
			}
			if (!selPawn.Drafted || selPawn.Position.DistanceToSquared(forcedTarget.Cell) < 25)
			{
				forcedTarget = LocalTargetInfo.Invalid;
			}
			else
			{
				if (enemiesInRangeNum != 0)
				{
					return;
				}
				Job curJob = selPawn.jobs.curJob;
				if ((curJob != null && !curJob.def.Is(JobDefOf.Goto)) || selPawn.pather?.Destination != forcedTarget.Cell)
				{
					Job gotoJob = JobMaker.MakeJob(JobDefOf.Goto, forcedTarget);
					gotoJob.canUseRangedWeapon = true;
					gotoJob.checkOverrideOnExpire = false;
					gotoJob.locomotionUrgency = LocomotionUrgency.Jog;
					gotoJob.playerForced = true;
					if (!IsPerformingMeleeAnimation(selPawn))
					{
						selPawn.jobs.ClearQueuedJobs();
						selPawn.jobs.StartJob(gotoJob);
					}
				}
			}
		}
	}

	public override void CompTickLong()
	{
		base.CompTickLong();
		armor = selPawn.GetArmorReport();
	}

	public bool TookDamageRecently(int ticks)
	{
		return data.TookDamageRecently(ticks);
	}

	public bool ReactedRecently(int ticks)
	{
		return data.InterruptedRecently(ticks);
	}

	public void OnScanStarted()
	{
		if (allEnemies.Count != 0)
		{
			if (scanning)
			{
				Log.Warning($"ISMA: OnScanStarted called while scanning. ({allEnemies.Count}, {Thread.CurrentThread.ManagedThreadId})");
				return;
			}
			allEnemies.Clear();
		}
		if (allAllies.Count != 0)
		{
			allAllies.Clear();
		}
		scanning = true;
		data.LastScanned = (lastScanned = GenTicks.TicksGame);
	}

	public void OnScanFinished(ref int progress)
	{
		if (!scanning)
		{
			Log.Warning($"ISMA: OnScanFinished called while not scanning. ({allEnemies.Count}, {Thread.CurrentThread.ManagedThreadId})");
			return;
		}
		scanning = false;
		data.ReSetEnemies(allEnemies);
		data.ReSetAllies(allAllies);
		data.LastSawEnemies = ((data.NumEnemies > 0) ? GenTicks.TicksGame : (-1));
		Settings.DefKindAISettings settings = ((parent is Pawn) ? Finder.Settings.GetDefKindSettings(parent as Pawn) : Finder.Settings.GetDefKindSettings(parent.def, null));
		progress = 1;
		if (selPawn.mindState == null || selPawn.RaceProps.Animal || IsDeadOrDowned || (selPawn.Faction.IsPlayerSafe() && !forcedTarget.IsValid && !IsAIAutoControlled) || selPawn.IsBurning_Fast() || TryIssueMechanoidReturnToRange())
		{
			return;
		}
		ReactDebug_Internel(out progress);
		progress = 3;
		List<Thing> targetedBy = data.BeingTargetedBy;
		data.LastSawEnemies = ((data.NumEnemies > 0) ? GenTicks.TicksGame : data.LastSawEnemies);
		if (data.NumEnemies == 0 && targetedBy.Count == 0)
		{
			if (IsAIAutoControlled && (aiSearchAndDestroy || aiSearchAndDestroyMelee) && !TrySearchAndDestroy())
			{
				selPawn.jobs?.ClearQueuedJobs();
			}
			return;
		}
		progress = 4;
		if (!Finder.Performance.TpsCriticallyLow)
		{
			if (GenTicks.TicksGame - lastSawEnemies > 90)
			{
				lastInterupted = -1;
				if (Finder.Settings.Debug && Finder.Settings.Debug_ValidateSight)
				{
					parent.Map.debugDrawer.FlashCell(parent.Position, 1f, "X", 60);
				}
			}
			lastSawEnemies = GenTicks.TicksGame;
		}
		progress = 5;
		float bodySize = selPawn.RaceProps.baseBodySize;
		if (data.InterruptedRecently((int)(45f * bodySize)) || data.RetreatedRecently((int)(120f * bodySize)) || selPawn.CurJobDef.Is(JobDefOf.Kidnap) || selPawn.CurJobDef.Is(JobDefOf.Flee))
		{
			return;
		}
		if (selPawn.CurJobDef.Is(JobDefOf.Mine) && sightReader.GetVisibilityToEnemies(selPawn.Position) > 0f)
		{
			selPawn.jobs.StopAll();
		}
		progress = 6;
		PawnDuty duty = selPawn.mindState.duty;
		if (duty.Is(DutyDefOf.Build) || duty.Is(DutyDefOf.SleepForever) || duty.Is(DutyDefOf.TravelOrLeave))
		{
			data.LastInterrupted = GenTicks.TicksGame + Rand.Int % 240;
			return;
		}
		PersonalityTacker.PersonalityResult personality = parent.GetCombatPersonality();
		IntVec3 selPos = selPawn.Position;
		progress = 7;
		Verb verb = selPawn.CurrentEffectiveVerb;
		if (verb != null)
		{
			Stance_Warmup warmupStance = verb.WarmupStance;
			if (warmupStance != null && warmupStance.ticksLeft < 40)
			{
				return;
			}
		}
		progress = 8;
		rangedEnemiesTargetingSelf.Clear();
		ThreatUtility.CalculateThreat(selPawn, targetedBy, armor, rangedEnemiesTargetingSelf, null, out var possibleDmg, out var possibleDmgDistance, out var possibleDmgWarmup, out var _, out var _, out var nearestMeleeEnemy, out var nearestMeleeEnemyDist, ref progress);
		if (IsPlayerOverriding)
		{
			return;
		}
		if ((settings == null || settings.Retreat_Enabled) && (bodySize < 2f || selPawn.RaceProps.Humanlike))
		{
			progress = 9;
			if (TryStartRetreat(possibleDmg, possibleDmgWarmup, possibleDmgDistance, personality, nearestMeleeEnemy, nearestMeleeEnemyDist, ref progress) || TryEvadeAreaThreats(verb, ref progress))
			{
				return;
			}
		}
		progress = 100;
		if (duty.Is(DutyDefOf.ExitMapRandom))
		{
			return;
		}
		progress = 200;
		if (verb != null && (!IsAIAutoControlled || selPawn.equipment?.Primary != null))
		{
			if (verb.IsMeleeAttack)
			{
				TryMeleeReaction(possibleDmg, ref progress);
			}
			else
			{
				TryRangedReaction(verb, selPos, personality, bodySize, duty, ref progress);
			}
		}
	}

	private void TryRangedReaction(Verb verb, IntVec3 selPos, PersonalityTacker.PersonalityResult personality, float bodySize, PawnDuty duty, ref int progress)
	{
		Thing nearestEnemy = null;
		float nearestEnemyDist = 1000000f;
		Pawn nearestMeleeEnemy = null;
		float nearestMeleeEnemyDist = 1000000f;
		progress = 208;
		if ((selPawn.CurJob.Is(CombatAI_JobDefOf.CombatAI_Goto_Cover) && GenTicks.TicksGame - selPawn.CurJob.startTick < 60) || (Mod_CE.active && selPawn.CurJobDef.Is(Mod_CE.HunkerDown)))
		{
			return;
		}
		if (Mod_CE.active && selPawn.CurJobDef.Is(Mod_CE.ReloadWeapon))
		{
			if (rangedEnemiesTargetingSelf.Count > 0 && GenTicks.TicksGame - lastCEReloadCoverTick > 500)
			{
				CoverPositionRequest request = new CoverPositionRequest
				{
					caster = selPawn,
					target = rangedEnemiesTargetingSelf[0],
					verb = verb,
					majorThreats = new List<Thing>(rangedEnemiesTargetingSelf),
					checkBlockChance = true,
					maxRangeFromCaster = Mathf.Clamp(verb.EffectiveRange * 0.3f, 6f, 14f)
				};
				IntVec3 cell = default(IntVec3);
				bool found = false;
				try
				{
					found = CoverPositionFinder.TryFindCoverPosition(request, out cell);
				}
				catch (ArgumentOutOfRangeException)
				{
					cell = default(IntVec3);
					found = false;
				}
				if (found && cell != selPos && IsMechanoidDestValid(cell) && !IsPerformingMeleeAnimation(selPawn))
				{
					_bestEnemy = rangedEnemiesTargetingSelf[0];
					lastCEReloadCoverTick = GenTicks.TicksGame;
					Job job_goto = JobMaker.MakeJob(CombatAI_JobDefOf.CombatAI_Goto_Cover, cell);
					job_goto.expiryInterval = -1;
					job_goto.checkOverrideOnExpire = false;
					job_goto.playerForced = forcedTarget.IsValid;
					job_goto.locomotionUrgency = (Finder.Settings.Enable_Sprinting ? LocomotionUrgency.Sprint : LocomotionUrgency.Jog);
					Job job_wait = JobMaker.MakeJob(JobDefOf.Wait_Combat, Rand.Int % 150 + 200);
					job_wait.playerForced = forcedTarget.IsValid;
					job_wait.endIfCantShootTargetFromCurPos = true;
					job_wait.checkOverrideOnExpire = true;
					selPawn.jobs.ClearQueuedJobs();
					selPawn.jobs.StartJob(job_goto, JobCondition.InterruptForced);
					selPawn.jobs.jobQueue.EnqueueFirst(job_wait);
				}
			}
			return;
		}
		progress = 209;
		if (!verb.Available() || (Mod_CE.active && Mod_CE.IsAimingCE(verb) && !selPawn.Faction.IsPlayerSafe()))
		{
			return;
		}
		bool bestEnemyVisibleNow = false;
		bool bestEnemyVisibleSoon = false;
		ulong selFlags = selPawn.GetThingFlags();
		progress = 210;
		IEnumerator<AIEnvAgentInfo> enumerator = data.Enemies();
		while (enumerator.MoveNext())
		{
			progress = 301;
			AIEnvAgentInfo info = enumerator.Current;
			progress = 302;
			if (!info.thing.Spawned)
			{
				continue;
			}
			Pawn enemyPawn = info.thing as Pawn;
			if ((sightReader.GetDynamicFriendlyFlags(info.thing.Position) & selFlags) != 0L && verb.CanHitTarget(info.thing))
			{
				progress = 311;
				if (!bestEnemyVisibleNow)
				{
					nearestEnemy = null;
					nearestEnemyDist = 10000f;
					bestEnemyVisibleNow = true;
				}
				float dist = selPawn.DistanceTo_Fast(info.thing);
				if (dist < nearestEnemyDist)
				{
					nearestEnemyDist = dist;
					nearestEnemy = info.thing;
				}
			}
			else if (enemyPawn != null && !bestEnemyVisibleNow)
			{
				progress = 312;
				IntVec3 temp = PawnPathUtility.GetMovingShiftedPosition(enemyPawn, 120f);
				if ((sightReader.GetDynamicFriendlyFlags(temp) & selFlags) != 0L && verb.CanHitTarget(temp))
				{
					if (!bestEnemyVisibleSoon)
					{
						nearestEnemy = null;
						nearestEnemyDist = 10000f;
						bestEnemyVisibleSoon = true;
					}
					float dist2 = selPawn.DistanceTo_Fast(info.thing);
					if (dist2 < nearestEnemyDist)
					{
						nearestEnemyDist = dist2;
						nearestEnemy = info.thing;
					}
				}
				else if (!bestEnemyVisibleSoon)
				{
					float dist3 = selPawn.DistanceTo_Fast(info.thing);
					if (dist3 < nearestEnemyDist)
					{
						nearestEnemyDist = dist3;
						nearestEnemy = info.thing;
					}
				}
			}
			progress = 303;
			if (enemyPawn == null)
			{
				continue;
			}
			Verb currentEffectiveVerb = enemyPawn.CurrentEffectiveVerb;
			if (currentEffectiveVerb != null && currentEffectiveVerb.IsMeleeAttack)
			{
				float dist4 = selPos.DistanceTo_Fast(PawnPathUtility.GetMovingShiftedPosition(enemyPawn, 120f));
				if (dist4 < nearestMeleeEnemyDist)
				{
					nearestMeleeEnemyDist = dist4;
					nearestMeleeEnemy = enemyPawn;
				}
			}
		}
		progress = 400;
		if (nearestEnemy != null && rangedEnemiesTargetingSelf.Contains(nearestEnemy))
		{
			rangedEnemiesTargetingSelf.Remove(nearestEnemy);
		}
		if (IsAIAutoControlled && TryGetFocusFireTarget(selFlags, verb, out var focusTarget))
		{
			nearestEnemy = focusTarget;
			nearestEnemyDist = selPawn.DistanceTo_Fast(focusTarget);
			bestEnemyVisibleNow = true;
		}
		progress = 500;
		bool meleeThreatRetreating = IsAIAutoControlled && IsEnemyRetreating(nearestMeleeEnemy);
		bool rangedThreatRetreating = IsAIAutoControlled && IsEnemyRetreating(nearestEnemy as Pawn);
		bool retreatMeleeThreat = !meleeThreatRetreating && nearestMeleeEnemy != null && verb.EffectiveRange * personality.retreat > 16f && nearestMeleeEnemyDist < Maths.Max(verb.EffectiveRange * personality.retreat / 3f, 9f) && 0.25f * (float)data.NumAllies < (float)data.NumEnemies;
		bool retreatThreat = !rangedThreatRetreating && !retreatMeleeThreat && nearestEnemy != null && nearestEnemyDist < Maths.Max(verb.EffectiveRange * personality.retreat / 4f, 5f);
		_bestEnemy = (retreatMeleeThreat ? nearestMeleeEnemy : nearestEnemy);
		if (bodySize < 2f && (retreatThreat || retreatMeleeThreat))
		{
			progress = 501;
			_bestEnemy = (retreatThreat ? nearestEnemy : nearestMeleeEnemy);
			_last = 40;
			CoverPositionRequest request2 = new CoverPositionRequest
			{
				caster = selPawn,
				target = nearestMeleeEnemy,
				verb = verb,
				majorThreats = new List<Thing>(rangedEnemiesTargetingSelf),
				checkBlockChance = true,
				maxRangeFromCaster = Mathf.Clamp(verb.EffectiveRange * 0.3f, 8f, 12f)
			};
			IntVec3 cell2 = default(IntVec3);
			bool found2 = false;
			try
			{
				found2 = CoverPositionFinder.TryFindRetreatPosition(request2, out cell2);
			}
			catch (ArgumentOutOfRangeException ex2)
			{
				int rangedCount = -1;
				try
				{
					rangedCount = rangedEnemiesTargetingSelf?.Count ?? (-1);
				}
				catch
				{
				}
				Log.Error($"CoverPositionFinder.TryFindRetreatPosition threw IndexOutOfRange for {selPawn} progress:{progress} rangedEnemiesTargetingSelf.Count={rangedCount} \n{ex2}");
				found2 = false;
			}
			if (found2 && cell2 != selPos && IsMechanoidDestValid(cell2))
			{
				_last = 41;
				Job job_goto2 = JobMaker.MakeJob(CombatAI_JobDefOf.CombatAI_Goto_Retreat, cell2);
				job_goto2.expiryInterval = -1;
				job_goto2.checkOverrideOnExpire = false;
				job_goto2.playerForced = forcedTarget.IsValid;
				job_goto2.locomotionUrgency = (Finder.Settings.Enable_Sprinting ? LocomotionUrgency.Sprint : LocomotionUrgency.Jog);
				if (!IsPerformingMeleeAnimation(selPawn))
				{
					selPawn.jobs.ClearQueuedJobs();
					selPawn.jobs.StartJob(job_goto2, JobCondition.InterruptForced);
				}
				data.LastRetreated = GenTicks.TicksGame;
			}
		}
		else
		{
			if (nearestEnemy == null)
			{
				return;
			}
			progress = 502;
			_bestEnemy = nearestEnemy;
			if (!selPawn.RaceProps.Humanlike || bodySize > 2f)
			{
				progress = 511;
				if (bodySize > 2f)
				{
					if (bestEnemyVisibleNow)
					{
						if (selPawn.mindState.enemyTarget == null)
						{
							selPawn.mindState.enemyTarget = nearestEnemy;
						}
						if (ShouldShootNow())
						{
							StartWaitCombatJob(52);
						}
					}
					return;
				}
				if (bestEnemyVisibleNow)
				{
					if (selPawn.mindState.enemyTarget == null)
					{
						selPawn.mindState.enemyTarget = nearestEnemy;
					}
					if (nearestEnemyDist > 6f * personality.cover)
					{
						if (CastPositionFinder.TryFindCastPosition(new CastPositionRequest
						{
							caster = selPawn,
							target = nearestEnemy,
							maxRangeFromTarget = 9999f,
							verb = verb,
							maxRangeFromCaster = Maths.Max(Maths.Min(verb.EffectiveRange, nearestEnemyDist) / 2f, 10f) * personality.cover * Finder.P50,
							wantCoverFromTarget = true,
							preferredCastPosition = ((!IsAIAutoControlled && Finder.Settings.LateralSpread_Enabled) ? GetLateralSpreadPos(nearestEnemy) : ((IntVec3?)null))
						}, out var castCell) && castCell != selPos && ShouldMoveTo(castCell))
						{
							StartOrQueueCoverJob(castCell, 0);
						}
						else if (ShouldShootNow())
						{
							StartWaitCombatJob(52);
						}
					}
					else if (ShouldShootNow())
					{
						StartWaitCombatJob(52);
					}
					return;
				}
				if (bestEnemyVisibleSoon)
				{
					progress = 512;
					CoverPositionRequest request3 = new CoverPositionRequest
					{
						caster = selPawn,
						verb = verb,
						target = nearestEnemy,
						maxRangeFromCaster = Maths.Min(verb.EffectiveRange, 10f) * personality.cover,
						checkBlockChance = true
					};
					try
					{
						if (CoverPositionFinder.TryFindCoverPosition(request3, out var cell3) && ShouldMoveTo(cell3))
						{
							StartOrQueueCoverJob(cell3, 10);
						}
						return;
					}
					catch (ArgumentOutOfRangeException arg)
					{
						Log.Error($"CoverPositionFinder.TryFindCoverPosition threw IndexOutOfRange for {selPawn} progress:{progress} \n{arg}");
						return;
					}
				}
				progress = 513;
				TryFlankOrChase();
				return;
			}
			progress = 521;
			int shootingNum = 0;
			int rangedNum = 0;
			IEnumerator<AIEnvAgentInfo> enumeratorAllies = data.Allies();
			while (enumeratorAllies.MoveNext())
			{
				if (enumeratorAllies.Current.thing is Pawn ally && DamageUtility.GetDamageReport(ally).primaryIsRanged)
				{
					rangedNum++;
					if (ally.stances?.curStance is Stance_Warmup)
					{
						shootingNum++;
					}
				}
			}
			progress = 522;
			float distOffset = Mathf.Clamp(2f * (float)shootingNum - (float)rangedEnemiesTargetingSelf.Count, 0f, 25f);
			float moveBias = Mathf.Clamp01(2f * (float)shootingNum / ((float)rangedNum + 1f) * personality.group);
			if (Finder.Settings.Debug_LogJobs && distOffset > 0f)
			{
				selPawn.Map.debugDrawer.FlashCell(selPos, distOffset / 20f, $"{distOffset}");
			}
			if (moveBias <= 0.5f)
			{
				moveBias = 0f;
			}
			if (duty.Is(CombatAI_DutyDefOf.CombatAI_AssaultPoint) && Rand.Chance(1f - moveBias))
			{
				return;
			}
			if (bestEnemyVisibleNow)
			{
				progress = 523;
				if (nearestEnemyDist > 6f * personality.cover)
				{
					if (CastPositionFinder.TryFindCastPosition(new CastPositionRequest
					{
						caster = selPawn,
						target = nearestEnemy,
						maxRangeFromTarget = 9999f,
						verb = verb,
						maxRangeFromCaster = (Maths.Max(Maths.Min(verb.EffectiveRange, nearestEnemyDist) / 2f, 10f) * personality.cover + distOffset) * Finder.P50,
						wantCoverFromTarget = true,
						preferredCastPosition = ((!IsAIAutoControlled && Finder.Settings.LateralSpread_Enabled) ? GetLateralSpreadPos(nearestEnemy) : ((IntVec3?)null))
					}, out var cell4) && cell4 != selPos && (ShouldMoveTo(cell4) || Rand.Chance(moveBias)))
					{
						StartOrQueueCoverJob(cell4, 0);
					}
					else if (ShouldShootNow())
					{
						StartWaitCombatJob(52);
					}
				}
				else if (ShouldShootNow())
				{
					StartWaitCombatJob(53);
				}
				return;
			}
			if (bestEnemyVisibleSoon)
			{
				progress = 524;
				_last = 60;
				CoverPositionRequest request4 = new CoverPositionRequest
				{
					caster = selPawn,
					verb = verb,
					target = nearestEnemy
				};
				if (!Finder.Performance.TpsCriticallyLow)
				{
					request4.majorThreats = new List<Thing>();
					int threatCount = rangedEnemiesTargetingSelf.Count;
					if (threatCount > 0)
					{
						Thing[] snapshot = rangedEnemiesTargetingSelf.ToArray();
						for (int i = 0; i < threatCount; i++)
						{
							request4.majorThreats.Add(snapshot[Math.Abs(Rand.Int) % threatCount]);
						}
					}
					request4.maxRangeFromCaster = Maths.Min(verb.EffectiveRange, 10f) + distOffset;
				}
				else
				{
					request4.maxRangeFromCaster = Maths.Max(verb.EffectiveRange, 10f);
				}
				request4.maxRangeFromCaster *= personality.cover;
				request4.checkBlockChance = true;
				try
				{
					if (!CoverPositionFinder.TryFindCoverPosition(request4, out var cell5))
					{
						return;
					}
					if (ShouldMoveTo(cell5) || Rand.Chance(moveBias))
					{
						StartOrQueueCoverJob(cell5, 10);
					}
					else
					{
						if (!(nearestEnemy is Pawn enemyPawn2))
						{
							return;
						}
						_last = 71;
						request4.target = PawnPathUtility.GetMovingShiftedPosition(enemyPawn2, 90f);
						request4.maxRangeFromCaster = Mathf.Min(request4.maxRangeFromCaster, 5f) + distOffset;
						if (!VerbCompat.CanHitFromCellIgnoringRange(verb, selPos, request4.target, out var _))
						{
							return;
						}
						bool found3 = false;
						try
						{
							found3 = CoverPositionFinder.TryFindCoverPosition(request4, out cell5);
						}
						catch (ArgumentOutOfRangeException ex3)
						{
							int rangedCount2 = -1;
							try
							{
								rangedCount2 = rangedEnemiesTargetingSelf?.Count ?? (-1);
							}
							catch
							{
							}
							Log.Error($"CoverPositionFinder.TryFindCoverPosition threw IndexOutOfRange for {selPawn} progress:{progress} rangedEnemiesTargetingSelf.Count={rangedCount2} \n{ex3}");
							found3 = false;
						}
						if (found3 && (ShouldMoveTo(cell5) || Rand.Chance(moveBias)))
						{
							StartOrQueueCoverJob(cell5, 20);
						}
					}
					return;
				}
				catch (ArgumentOutOfRangeException ex4)
				{
					int rangedCount3 = -1;
					try
					{
						rangedCount3 = rangedEnemiesTargetingSelf?.Count ?? (-1);
					}
					catch
					{
					}
					Log.Error($"CoverPositionFinder.TryFindCoverPosition threw IndexOutOfRange for {selPawn} progress:{progress} rangedEnemiesTargetingSelf.Count={rangedCount3} \n{ex4}");
					return;
				}
				catch (Exception arg2)
				{
					Log.Error($"CoverPositionFinder.TryFindCoverPosition threw exception for {selPawn} progress:{progress} \n{arg2}");
					return;
				}
			}
			progress = 525;
			TryFlankOrChase();
		}
		void StartOrQueueCoverJob(IntVec3 ıntVec, int codeOffset)
		{
			if (IsMechanoidDestValid(ıntVec))
			{
				Job curJob = selPawn.CurJob;
				if (curJob != null && curJob.Is(JobDefOf.AttackMelee))
				{
					Job job_goto_delayed = JobMaker.MakeJob(CombatAI_JobDefOf.CombatAI_Goto_Cover, ıntVec);
					job_goto_delayed.playerForced = forcedTarget.IsValid;
					job_goto_delayed.expiryInterval = -1;
					job_goto_delayed.checkOverrideOnExpire = false;
					selPawn.jobs.jobQueue.EnqueueFirst(job_goto_delayed);
				}
				else
				{
					if (curJob != null && (curJob.Is(CombatAI_JobDefOf.CombatAI_Goto_Cover) || curJob.Is(JobDefOf.Goto)) && ıntVec == curJob.targetA.Cell)
					{
						if (selPawn.jobs.jobQueue.Count == 0 || !selPawn.jobs.jobQueue[0].job.Is(JobDefOf.Wait_Combat))
						{
							Job job_waitCombat = JobMaker.MakeJob(JobDefOf.Wait_Combat, Rand.Int % 150 + 200);
							job_waitCombat.targetA = nearestEnemy;
							job_waitCombat.playerForced = forcedTarget.IsValid;
							job_waitCombat.endIfCantShootTargetFromCurPos = true;
							job_waitCombat.checkOverrideOnExpire = true;
							selPawn.jobs.ClearQueuedJobs();
							selPawn.jobs.jobQueue.EnqueueFirst(job_waitCombat);
						}
					}
					else if (ıntVec == selPawn.Position)
					{
						if (!selPawn.CurJob.Is(JobDefOf.Wait_Combat))
						{
							Job job_waitCombat2 = JobMaker.MakeJob(JobDefOf.Wait_Combat, Rand.Int % 150 + 200);
							job_waitCombat2.targetA = nearestEnemy;
							job_waitCombat2.playerForced = forcedTarget.IsValid;
							job_waitCombat2.endIfCantShootTargetFromCurPos = true;
							job_waitCombat2.checkOverrideOnExpire = true;
							if (!IsPerformingMeleeAnimation(selPawn))
							{
								selPawn.jobs.StartJob(job_waitCombat2, JobCondition.InterruptForced);
							}
						}
					}
					else if (selPawn.CurJob.Is(JobDefOf.Wait_Combat))
					{
						_last = 50 + codeOffset;
						Job job_goto3 = JobMaker.MakeJob(CombatAI_JobDefOf.CombatAI_Goto_Cover, ıntVec);
						job_goto3.playerForced = forcedTarget.IsValid;
						job_goto3.expiryInterval = -1;
						job_goto3.checkOverrideOnExpire = false;
						job_goto3.locomotionUrgency = (Finder.Settings.Enable_Sprinting ? LocomotionUrgency.Sprint : LocomotionUrgency.Jog);
						Job job_waitCombat3 = JobMaker.MakeJob(JobDefOf.Wait_Combat, Rand.Int % 150 + 200);
						job_waitCombat3.targetA = nearestEnemy;
						job_waitCombat3.playerForced = forcedTarget.IsValid;
						job_waitCombat3.endIfCantShootTargetFromCurPos = true;
						job_waitCombat3.checkOverrideOnExpire = true;
						selPawn.jobs.ClearQueuedJobs();
						selPawn.jobs.jobQueue.EnqueueFirst(job_waitCombat3);
						selPawn.jobs.jobQueue.EnqueueFirst(job_goto3);
					}
					else
					{
						_last = 51 + codeOffset;
						selPawn.mindState.enemyTarget = nearestEnemy;
						Job job_goto4 = JobMaker.MakeJob(CombatAI_JobDefOf.CombatAI_Goto_Cover, ıntVec);
						job_goto4.expiryInterval = -1;
						job_goto4.checkOverrideOnExpire = false;
						job_goto4.playerForced = forcedTarget.IsValid;
						job_goto4.locomotionUrgency = (Finder.Settings.Enable_Sprinting ? LocomotionUrgency.Sprint : LocomotionUrgency.Jog);
						Job job_waitCombat4 = JobMaker.MakeJob(JobDefOf.Wait_Combat, Rand.Int % 150 + 200);
						job_waitCombat4.playerForced = forcedTarget.IsValid;
						job_waitCombat4.endIfCantShootTargetFromCurPos = true;
						job_waitCombat4.checkOverrideOnExpire = true;
						selPawn.jobs.ClearQueuedJobs();
						if (!IsPerformingMeleeAnimation(selPawn))
						{
							selPawn.jobs.StartJob(job_goto4, JobCondition.InterruptForced);
						}
						selPawn.jobs.jobQueue.EnqueueFirst(job_waitCombat4);
					}
					data.LastInterrupted = GenTicks.TicksGame;
				}
			}
		}
		void StartWaitCombatJob(int lastCode)
		{
			_last = lastCode;
			Job job_waitCombat = JobMaker.MakeJob(JobDefOf.Wait_Combat, Rand.Int % 100 + 100);
			job_waitCombat.playerForced = forcedTarget.IsValid;
			job_waitCombat.endIfCantShootTargetFromCurPos = true;
			if (!IsPerformingMeleeAnimation(selPawn))
			{
				selPawn.jobs.ClearQueuedJobs();
				selPawn.jobs.StartJob(job_waitCombat, JobCondition.InterruptForced);
				data.LastInterrupted = GenTicks.TicksGame;
			}
		}
		void TryFlankOrChase()
		{
			if (Finder.Settings.Flank_Enabled)
			{
				if (TryGetFlankTarget(verb, selFlags, out var flankTarget, out var flankCell))
				{
					_bestEnemy = flankTarget;
					_last = 81;
					StartOrQueueCoverJob(flankCell, 40);
				}
				else if (nearestEnemy != null)
				{
					_bestEnemy = nearestEnemy;
					bool enemyRetreating = IsEnemyRetreating(nearestEnemy as Pawn);
					if ((rangedEnemiesTargetingSelf.Count == 0 || enemyRetreating) && (sightReader.GetDynamicFriendlyFlags(nearestEnemy.Position) & selFlags) != 0L)
					{
						float maxRange = (enemyRetreating ? Mathf.Min(nearestEnemyDist * 0.8f, verb.EffectiveRange * personality.cover) : Mathf.Min(nearestEnemyDist, verb.EffectiveRange * personality.cover));
						if (CastPositionFinder.TryFindCastPosition(new CastPositionRequest
						{
							caster = selPawn,
							target = nearestEnemy,
							maxRangeFromTarget = verb.EffectiveRange * 0.9f,
							verb = verb,
							maxRangeFromCaster = maxRange,
							wantCoverFromTarget = true
						}, out var cell6) && cell6 != selPos)
						{
							_last = 80;
							StartOrQueueCoverJob(cell6, 30);
						}
					}
				}
			}
		}
	}

	private void TryMeleeReaction(float possibleDmg, ref int progress)
	{
		float nearestEnemyDist = 1000000f;
		Thing nearestEnemy = null;
		progress = 201;
		if ((selPawn.CurJob.Is(CombatAI_JobDefOf.CombatAI_Goto_Retreat) || selPawn.CurJob.Is(CombatAI_JobDefOf.CombatAI_Goto_Cover)) && (rangedEnemiesTargetingSelf.Count == 0 || possibleDmg < 2.5f))
		{
			_last = 30;
			selPawn.jobs.StopAll();
		}
		bool bestEnemyIsRanged = false;
		bool bestEnemyIsMeleeAttackingAlly = false;
		IEnumerator<AIEnvAgentInfo> enumeratorEnemies = data.EnemiesWhere(AIEnvAgentState.nearby);
		for (progress = 202; enumeratorEnemies.MoveNext(); progress = 204)
		{
			AIEnvAgentInfo info = enumeratorEnemies.Current;
			progress = 203;
			if (!info.thing.Spawned || !selPawn.CanReach(info.thing, PathEndMode.Touch, Danger.Deadly))
			{
				continue;
			}
			Verb enemyVerb = info.thing.TryGetAttackVerb();
			if (enemyVerb != null && enemyVerb.IsMeleeAttack && info.thing is Pawn enemyPawn && enemyPawn.CurJob.Is(JobDefOf.AttackMelee))
			{
				Thing thing = enemyPawn.CurJob.targetA.Thing;
				if (thing != null && thing.TryGetAttackVerb()?.IsMeleeAttack == false)
				{
					if (!bestEnemyIsMeleeAttackingAlly)
					{
						bestEnemyIsMeleeAttackingAlly = true;
						nearestEnemyDist = 100000f;
						nearestEnemy = null;
					}
					float dist = selPawn.DistanceTo_Fast(info.thing);
					if (dist < nearestEnemyDist)
					{
						nearestEnemyDist = dist;
						nearestEnemy = info.thing;
					}
					continue;
				}
			}
			if (bestEnemyIsMeleeAttackingAlly)
			{
				continue;
			}
			if (enemyVerb != null && !enemyVerb.IsMeleeAttack)
			{
				if (!bestEnemyIsRanged)
				{
					bestEnemyIsRanged = true;
					nearestEnemyDist = 100000f;
					nearestEnemy = null;
				}
				float dist2 = selPawn.DistanceTo_Fast(info.thing);
				if (dist2 < nearestEnemyDist)
				{
					nearestEnemyDist = dist2;
					nearestEnemy = info.thing;
				}
			}
			else if (!bestEnemyIsRanged)
			{
				float dist3 = selPawn.DistanceTo_Fast(info.thing);
				if (dist3 < nearestEnemyDist)
				{
					nearestEnemyDist = dist3;
					nearestEnemy = info.thing;
				}
			}
		}
		progress = 205;
		if (nearestEnemy == null)
		{
			nearestEnemy = selPawn.mindState.enemyTarget;
		}
		if (nearestEnemy == null || (selPawn.CurJob.Is(JobDefOf.AttackMelee) && selPawn.CurJob.targetA.Thing == nearestEnemy))
		{
			return;
		}
		progress = 206;
		_bestEnemy = nearestEnemy;
		float distToEnemy = selPawn.DistanceTo_Fast(nearestEnemy);
		if (bestEnemyIsMeleeAttackingAlly)
		{
			IssueMeleeJob();
			progress = 207;
			return;
		}
		IntVec3 meleePos = selPawn.Position;
		IntVec3 meleeTarget = nearestEnemy.Position;
		int nearbyEnemyCount = 0;
		IEnumerator<AIEnvAgentInfo> densityEnum = data.EnemiesWhere(AIEnvAgentState.nearby);
		while (densityEnum.MoveNext())
		{
			AIEnvAgentInfo di = densityEnum.Current;
			Thing thing2 = di.thing;
			if (thing2 != null && thing2.Spawned && selPawn.DistanceTo_Fast(di.thing) < 5f)
			{
				nearbyEnemyCount++;
			}
		}
		bool crowded = nearbyEnemyCount >= 3;
		progress = 211;
		if (crowded || rangedEnemiesTargetingSelf.Count >= 2)
		{
			float dx = meleeTarget.x - meleePos.x;
			float dz = meleeTarget.z - meleePos.z;
			float len = Mathf.Sqrt(dx * dx + dz * dz);
			if (len > 2f)
			{
				float perpX = (0f - dz) / len;
				float perpZ = dx / len;
				float sideOffset = Mathf.Clamp(distToEnemy * 0.4f, 3f, 8f);
				for (int side = -1; side <= 1; side += 2)
				{
					IntVec3 flankCell = new IntVec3(meleeTarget.x + Mathf.RoundToInt(perpX * (float)side * sideOffset), meleeTarget.y, meleeTarget.z + Mathf.RoundToInt(perpZ * (float)side * sideOffset));
					if (flankCell.InBounds(selPawn.Map) && flankCell != meleePos && selPawn.CanReach(flankCell, PathEndMode.OnCell, Danger.Deadly) && IssueMoveJob(flankCell, 33))
					{
						progress = 207;
						return;
					}
				}
			}
		}
		progress = 210;
		if (distToEnemy > 12f && rangedEnemiesTargetingSelf.Count > 0 && !selPawn.CurJob.Is(CombatAI_JobDefOf.CombatAI_Goto_Cover))
		{
			IntVec3 advanceCell = new IntVec3(Mathf.RoundToInt((float)meleePos.x + (float)(meleeTarget.x - meleePos.x) * 0.5f), meleePos.y, Mathf.RoundToInt((float)meleePos.z + (float)(meleeTarget.z - meleePos.z) * 0.5f));
			if (advanceCell.InBounds(selPawn.Map) && IssueMoveJob(advanceCell, 32))
			{
				progress = 207;
				return;
			}
		}
		IssueMeleeJob();
		progress = 207;
		void IssueMeleeJob()
		{
			if (selPawn.mindState.MeleeThreatStillThreat)
			{
				Pawn_StanceTracker stances = selPawn.stances;
				if (stances == null || stances.stagger?.Staggered != false)
				{
					return;
				}
			}
			_last = 31;
			Job job_melee = JobMaker.MakeJob(JobDefOf.AttackMelee, nearestEnemy);
			job_melee.playerForced = forcedTarget.IsValid;
			job_melee.locomotionUrgency = LocomotionUrgency.Jog;
			if (!IsPerformingMeleeAnimation(selPawn))
			{
				selPawn.jobs.ClearQueuedJobs();
				selPawn.jobs.StartJob(job_melee, JobCondition.InterruptForced);
				data.LastInterrupted = GenTicks.TicksGame;
			}
		}
		bool IssueMoveJob(IntVec3 cell, int lastCode)
		{
			if (cell == selPawn.Position || !IsMechanoidDestValid(cell))
			{
				return false;
			}
			_last = lastCode;
			selPawn.mindState.enemyTarget = nearestEnemy;
			Job job_goto = JobMaker.MakeJob(CombatAI_JobDefOf.CombatAI_Goto_Cover, cell);
			job_goto.expiryInterval = -1;
			job_goto.checkOverrideOnExpire = false;
			job_goto.playerForced = forcedTarget.IsValid;
			job_goto.locomotionUrgency = (Finder.Settings.Enable_Sprinting ? LocomotionUrgency.Sprint : LocomotionUrgency.Jog);
			if (!IsPerformingMeleeAnimation(selPawn))
			{
				selPawn.jobs.ClearQueuedJobs();
				selPawn.jobs.StartJob(job_goto, JobCondition.InterruptForced);
				data.LastInterrupted = GenTicks.TicksGame;
			}
			return true;
		}
	}

	private void ReactDebug_Internel(out int progress)
	{
		progress = 2;
	}

	private bool TryStartRetreat(float possibleDmg, float possibleDmgWarmup, float possibleDmgDistance, PersonalityTacker.PersonalityResult personality, Pawn nearestMeleeEnemy, float nearestMeleeEnemyDist, ref int progress)
	{
		IntVec3 selPos = selPawn.Position;
		if (IsAIAutoControlled && rangedEnemiesTargetingSelf.Count > 0)
		{
			rangedEnemiesTargetingSelf.RemoveAll((Thing e) => IsEnemyRetreating(e as Pawn));
		}
		if (IsAIAutoControlled)
		{
			Pawn_HealthTracker health = selPawn.health;
			if (health != null && health.summaryHealth?.SummaryHealthPercent < 0.35f)
			{
				possibleDmg *= 1.6f;
			}
		}
		if (rangedEnemiesTargetingSelf.Count > 0 && nearestMeleeEnemyDist > 2f)
		{
			float retreatRoll = 15 + Rand.Range(0, 15 * rangedEnemiesTargetingSelf.Count) + data.NumAllies * 15;
			if (Finder.Settings.Debug_LogJobs)
			{
				MoteMaker.ThrowText(selPawn.DrawPos, selPawn.Map, $"r:{Math.Round(retreatRoll)},d:{possibleDmg}", Color.white);
			}
			progress = 91;
			if (possibleDmg * personality.retreat - retreatRoll > 0.001f && possibleDmg * personality.retreat >= 50f)
			{
				_last = 10;
				_bestEnemy = nearestMeleeEnemy;
				CoverPositionRequest request = new CoverPositionRequest
				{
					caster = selPawn,
					target = nearestMeleeEnemy,
					majorThreats = new List<Thing>(rangedEnemiesTargetingSelf),
					maxRangeFromCaster = 12f,
					checkBlockChance = true
				};
				IntVec3 cell = default(IntVec3);
				bool found = false;
				try
				{
					found = CoverPositionFinder.TryFindRetreatPosition(request, out cell);
				}
				catch (ArgumentOutOfRangeException ex)
				{
					int rangedCount = -1;
					try
					{
						rangedCount = rangedEnemiesTargetingSelf?.Count ?? (-1);
					}
					catch
					{
					}
					Log.Error($"CoverPositionFinder.TryFindRetreatPosition threw IndexOutOfRange for {selPawn} progress:{progress} rangedEnemiesTargetingSelf.Count={rangedCount} \n{ex}");
					found = false;
				}
				if (found)
				{
					progress = 911;
					if (ShouldMoveTo(cell) && IsMechanoidDestValid(cell))
					{
						if (cell != selPos)
						{
							_last = 11;
							Job job_goto = JobMaker.MakeJob(CombatAI_JobDefOf.CombatAI_Goto_Retreat, cell);
							job_goto.playerForced = forcedTarget.IsValid;
							job_goto.checkOverrideOnExpire = false;
							job_goto.expiryInterval = -1;
							job_goto.locomotionUrgency = (Finder.Settings.Enable_Sprinting ? LocomotionUrgency.Sprint : LocomotionUrgency.Jog);
							if (!IsPerformingMeleeAnimation(selPawn))
							{
								selPawn.jobs.ClearQueuedJobs();
								selPawn.jobs.StartJob(job_goto, JobCondition.InterruptForced);
							}
							data.LastRetreated = GenTicks.TicksGame;
							if (Rand.Chance(0.5f) && !Finder.Settings.Debug_LogJobs)
							{
								MoteMaker.ThrowText(selPawn.DrawPos, selPawn.Map, "Cover me!", Color.white);
							}
						}
						return true;
					}
					if (Finder.Settings.Debug_LogJobs)
					{
						MoteMaker.ThrowText(selPawn.DrawPos, selPawn.Map, "retreat skipped", Color.white);
					}
				}
			}
			progress = 92;
			if (possibleDmg * personality.duck - retreatRoll * 0.5f > 0.001f && possibleDmg * personality.duck >= 30f)
			{
				CoverPositionRequest request2 = new CoverPositionRequest
				{
					caster = selPawn,
					majorThreats = new List<Thing>(rangedEnemiesTargetingSelf),
					checkBlockChance = true,
					maxRangeFromCaster = Mathf.Clamp(possibleDmgWarmup * 5f - (float)rangedEnemiesTargetingSelf.Count, 4f, 8f)
				};
				IntVec3 cell2 = default(IntVec3);
				bool foundDuck = false;
				try
				{
					foundDuck = CoverPositionFinder.TryFindDuckPosition(request2, out cell2);
				}
				catch (ArgumentOutOfRangeException ex2)
				{
					int rangedCount2 = -1;
					try
					{
						rangedCount2 = rangedEnemiesTargetingSelf?.Count ?? (-1);
					}
					catch
					{
					}
					Log.Error($"CoverPositionFinder.TryFindDuckPosition threw IndexOutOfRange for {selPawn} progress:{progress} rangedEnemiesTargetingSelf.Count={rangedCount2} \n{ex2}");
					foundDuck = false;
				}
				if (foundDuck)
				{
					bool diff = cell2 != selPos && IsMechanoidDestValid(cell2);
					if (diff)
					{
						_last = 12;
						Job job_goto2 = JobMaker.MakeJob(CombatAI_JobDefOf.CombatAI_Goto_Duck, cell2);
						job_goto2.playerForced = forcedTarget.IsValid;
						job_goto2.checkOverrideOnExpire = false;
						job_goto2.expiryInterval = -1;
						job_goto2.locomotionUrgency = (Finder.Settings.Enable_Sprinting ? LocomotionUrgency.Sprint : LocomotionUrgency.Jog);
						if (!IsPerformingMeleeAnimation(selPawn))
						{
							selPawn.jobs.ClearQueuedJobs();
							selPawn.jobs.StartJob(job_goto2, JobCondition.InterruptForced);
							data.LastRetreated = (lastRetreated = GenTicks.TicksGame);
						}
					}
					if (data.TookDamageRecently(45) || !diff)
					{
						_last = 13;
						Job job_waitCombat = JobMaker.MakeJob(JobDefOf.Wait_Combat, Rand.Int % 50 + 50);
						job_waitCombat.playerForced = forcedTarget.IsValid;
						job_waitCombat.checkOverrideOnExpire = true;
						selPawn.jobs.jobQueue.EnqueueFirst(job_waitCombat);
						data.LastRetreated = (lastRetreated = GenTicks.TicksGame);
					}
					if (Rand.Chance(0.5f) && !Finder.Settings.Debug_LogJobs)
					{
						MoteMaker.ThrowText(selPawn.DrawPos, selPawn.Map, "Finding cover!", Color.white);
					}
					return true;
				}
			}
		}
		return false;
	}

	private bool ShouldMoveTo(IntVec3 newPos)
	{
		IntVec3 pos = selPawn.Position;
		if (pos == newPos)
		{
			return true;
		}
		float curVisibility = sightReader.GetVisibilityToEnemies(pos);
		float curThreat = sightReader.GetVisibilityToEnemies(pos);
		Job job = selPawn.CurJob;
		if (curThreat == 0f && curVisibility == 0f && !job.Is(JobDefOf.Wait_Combat) && !job.Is(CombatAI_JobDefOf.CombatAI_Goto_Cover) && !job.Is(CombatAI_JobDefOf.CombatAI_Goto_Duck) && !job.Is(CombatAI_JobDefOf.CombatAI_Goto_Retreat))
		{
			if (sightReader.GetVisibilityToEnemies(newPos) <= 2f)
			{
				return sightReader.GetThreat(newPos) < 1f;
			}
			return false;
		}
		float visDiff = curVisibility - sightReader.GetVisibilityToEnemies(newPos);
		float magDiff = Maths.Sqrt_Fast(sightReader.GetEnemyDirection(pos).sqrMagnitude, 4) - Maths.Sqrt_Fast(sightReader.GetEnemyDirection(newPos).sqrMagnitude, 4);
		float threatDiff = curThreat - sightReader.GetThreat(newPos);
		if (Rand.Chance(visDiff) && Rand.Chance(threatDiff))
		{
			return Rand.Chance(magDiff);
		}
		return false;
	}

	private bool ShouldShootNow()
	{
		if (!selPawn.CurJob.Is(JobDefOf.Wait_Combat))
		{
			if (selPawn.CurJob.Is(CombatAI_JobDefOf.CombatAI_Goto_Cover) || selPawn.CurJob.Is(CombatAI_JobDefOf.CombatAI_Goto_Duck))
			{
				return !ShouldMoveTo(selPawn.CurJob.targetA.Cell);
			}
			return true;
		}
		return false;
	}

	public void Notify_TookDamage(DamageInfo dInfo)
	{
		if (duties != null)
		{
			duties.Notify_TookDamage();
		}
		data.LastTookDamage = (lastTookDamage = GenTicks.TicksGame);
		if (dInfo.Instigator != null && data.NumAllies != 0 && dInfo.Instigator.HostileTo(selPawn))
		{
			StartAggroCountdown(dInfo.Instigator);
		}
	}

	public void Notify_BulletImpact(Thing instigator, IntVec3 cell)
	{
		if (instigator == null)
		{
			StartAggroCountdown(new LocalTargetInfo(cell));
		}
		else
		{
			StartAggroCountdown(new LocalTargetInfo(instigator));
		}
	}

	public void StartAggroCountdown(LocalTargetInfo enemy)
	{
		aggroTarget = enemy;
		aggroTicks = Rand.Range(30, 90);
	}

	private void TryAggro(LocalTargetInfo enemy, float aggroAllyChance, int sig)
	{
		if (!selPawn.mindState.duty.Is(DutyDefOf.Defend) || data.AgroSig == sig)
		{
			return;
		}
		Pawn_CustomDutyTracker.CustomPawnDuty custom = CustomDutyUtility.HuntDownEnemies(enemy.Cell, Rand.Int % 1200 + 2400);
		if (!selPawn.TryStartCustomDuty(custom))
		{
			return;
		}
		data.AgroSig = sig;
		IEnumerator<AIEnvAgentInfo> allies = data.AlliesNearBy();
		while (allies.MoveNext())
		{
			AIEnvAgentInfo ally = allies.Current;
			if (!Rand.Chance(aggroAllyChance))
			{
				continue;
			}
			Thing thing = ally.thing;
			if (!(thing is Pawn other) || thing.Destroyed || !thing.Spawned || other.Downed || !other.mindState.duty.Is(DutyDefOf.Defend))
			{
				continue;
			}
			ThingComp_CombatAI comp = other.AI();
			if (comp == null || comp.data.AgroSig == sig)
			{
				continue;
			}
			if (enemy.HasThing)
			{
				Pawn_MindState mindState = other.mindState;
				if (mindState.enemyTarget == null)
				{
					mindState.enemyTarget = enemy.Thing;
				}
			}
			comp.TryAggro(enemy, aggroAllyChance / 2f, sig);
		}
	}

	public void StartSapper(List<IntVec3> blocked, IntVec3 cellBefore, IntVec3 cellAhead, bool findEscorts)
	{
		if (cellBefore.IsValid && sapperNodes.Count > 0 && GenTicks.TicksGame - sapperStartTick < 4800)
		{
			ReleaseEscorts(success: false);
		}
		this.cellBefore = cellBefore;
		this.cellAhead = cellAhead;
		this.findEscorts = findEscorts;
		sapperStartTick = GenTicks.TicksGame;
		sapperNodes.Clear();
		sapperNodes.AddRange(blocked);
		_sap = 0;
	}

	public override IEnumerable<Gizmo> CompGetGizmosExtra()
	{
		if (Finder.Settings.Debug && Finder.Settings.Debug_LogJobs)
		{
			Command_Action jobs = new Command_Action();
			jobs.defaultLabel = "DEV: View job logs";
			jobs.action = delegate
			{
				if (!WindowStackCompat.Windows(Find.WindowStack).Any((Window w) => w is Window_JobLogs window_JobLogs && window_JobLogs.comp == this))
				{
					if (jobLogs == null)
					{
						jobLogs = new List<JobLog>();
					}
					Window_JobLogs window = new Window_JobLogs(this);
					Find.WindowStack.Add(window);
				}
			};
			yield return jobs;
		}
		if (Prefs.DevMode && DebugSettings.godMode)
		{
			if ((selPawn.mindState.duty.Is(DutyDefOf.Escort) || selPawn.mindState.duty.Is(CombatAI_DutyDefOf.CombatAI_Escort)) && selPawn.mindState.duty.focus.IsValid)
			{
				Command_Action escort = new Command_Action();
				escort.defaultLabel = "DEV: Flash escort area";
				escort.action = delegate
				{
					Pawn pawn = selPawn.mindState.duty.focus.Thing as Pawn;
					Map map2 = pawn.Map;
					float radius = selPawn.mindState.duty.radius;
					map2.debugDrawer.FlashCell(pawn.Position, 1f, "XXXXXXX");
					foreach (IntVec3 current in GenRadial.RadialCellsAround(pawn.Position, 0f, 20f))
					{
						if (JobGiver_CAIFollowEscortee.NearFollowee(selPawn, pawn, current, radius, out var _))
						{
							map2.debugDrawer.FlashCell(current, 0.9f, $"{current.HeuristicDistanceTo(pawn.Position, map2)}");
						}
						else
						{
							map2.debugDrawer.FlashCell(current, 0.01f, $"{current.HeuristicDistanceTo(pawn.Position, map2)}");
						}
					}
				};
				yield return escort;
			}
			Verb verb = selPawn.TryGetAttackVerb();
			float retreatDistSqr = Maths.Max(verb.EffectiveRange * verb.EffectiveRange / 9f, 36f);
			Map map = selPawn.Map;
			Command_Action retreat = new Command_Action();
			retreat.defaultLabel = "DEV: Retreat position search";
			retreat.action = delegate
			{
				CoverPositionRequest request = default(CoverPositionRequest);
				if (_bestEnemy != null)
				{
					request.target = new LocalTargetInfo(_bestEnemy.Position);
				}
				request.caster = selPawn;
				request.verb = verb;
				request.maxRangeFromCaster = Maths.Min(Mathf.Max(retreatDistSqr * 2f / (selPawn.BodySize + 0.01f), 5f), 15f);
				request.checkBlockChance = true;
				CoverPositionFinder.TryFindRetreatPosition(request, out var coverCell, delegate(IntVec3 cell, float val)
				{
					map.debugDrawer.FlashCell(cell, Mathf.Clamp((val + 15f) / 30f, 0.01f, 0.99f), $"{Math.Round(val, 3)}");
				});
				if (coverCell.IsValid)
				{
					map.debugDrawer.FlashCell(coverCell, 1f, "XXXXXXX", 150);
				}
			};
			Command_Action duck = new Command_Action
			{
				defaultLabel = "DEV: Duck position search",
				action = delegate
				{
					CoverPositionFinder.TryFindDuckPosition(new CoverPositionRequest
					{
						majorThreats = data.BeingTargetedBy,
						caster = selPawn,
						verb = verb,
						maxRangeFromCaster = 5f,
						checkBlockChance = true
					}, out var coverCell, delegate(IntVec3 cell, float val)
					{
						map.debugDrawer.FlashCell(cell, Mathf.Clamp((val + 15f) / 30f, 0.01f, 0.99f), $"{Math.Round(val, 3)}");
					});
					if (coverCell.IsValid)
					{
						map.debugDrawer.FlashCell(coverCell, 1f, "XXXXXXX", 150);
					}
				}
			};
			Command_Action cover = new Command_Action
			{
				defaultLabel = "DEV: Cover position search",
				action = delegate
				{
					CoverPositionRequest request = default(CoverPositionRequest);
					if (_bestEnemy != null)
					{
						request.target = new LocalTargetInfo(_bestEnemy.Position);
					}
					request.caster = selPawn;
					request.verb = verb;
					request.maxRangeFromCaster = Mathf.Clamp(selPawn.GetStatValue_Fast(StatDefOf.MoveSpeed, 60) * 3f / (selPawn.BodySize + 0.01f), 4f, 15f);
					request.checkBlockChance = true;
					CoverPositionFinder.TryFindCoverPosition(request, out var coverCell, delegate(IntVec3 cell, float val)
					{
						map.debugDrawer.FlashCell(cell, Mathf.Clamp((val + 15f) / 30f, 0.01f, 0.99f), $"{Math.Round(val, 3)}");
					});
					if (coverCell.IsValid)
					{
						map.debugDrawer.FlashCell(coverCell, 1f, "XXXXXXX", 150);
					}
				}
			};
			Command_Action cast = new Command_Action
			{
				defaultLabel = "DEV: Cast position search",
				action = delegate
				{
					if (_bestEnemy == null)
					{
						return;
					}
					CastPositionRequest newReq = new CastPositionRequest
					{
						caster = selPawn,
						target = _bestEnemy,
						verb = verb,
						maxRangeFromTarget = 9999f,
						maxRangeFromCaster = Mathf.Clamp(selPawn.GetStatValue_Fast(StatDefOf.MoveSpeed, 60) * 3f / (selPawn.BodySize + 0.01f), 4f, 15f),
						wantCoverFromTarget = true
					};
					try
					{
						DebugViewSettings.drawCastPositionSearch = true;
						CastPositionFinder.TryFindCastPosition(newReq, out var dest);
						if (dest.IsValid)
						{
							map.debugDrawer.FlashCell(dest, 1f, "XXXXXXX", 150);
						}
					}
					catch (Exception ex)
					{
						Log.Error(ex.ToString());
					}
					finally
					{
						DebugViewSettings.drawCastPositionSearch = false;
					}
				}
			};
			yield return retreat;
			yield return duck;
			yield return cover;
			yield return cast;
		}
		if ((!selPawn.IsColonist && (!selPawn.RaceProps.IsMechanoid || selPawn.Faction == null || !selPawn.Faction.IsPlayerSafe())) || !selPawn.Drafted)
		{
			yield break;
		}
		bool isGroupLeader = true;
		List<Pawn> selectedPawns = Find.Selector.SelectedPawns;
		for (int si = 0; si < selectedPawns.Count; si++)
		{
			Pawn p = selectedPawns[si];
			if (p == selPawn)
			{
				break;
			}
			if ((p.IsColonist || (p.RaceProps.IsMechanoid && p.Faction != null && p.Faction.IsPlayerSafe())) && p.Drafted && p.AI() != null)
			{
				isGroupLeader = false;
				break;
			}
		}
		if (!isGroupLeader)
		{
			yield break;
		}
		Command_Toggle autoControlToggle = new Command_Toggle();
		autoControlToggle.defaultLabel = "CombatAI.Gizmos.AutoControl".Translate();
		autoControlToggle.defaultDesc = "CombatAI.Gizmos.AutoControl.Desc".Translate();
		autoControlToggle.icon = Tex.Isma_Gizmos_move_attack;
		autoControlToggle.groupable = false;
		autoControlToggle.isActive = delegate
		{
			foreach (Pawn current in Find.Selector.SelectedPawns)
			{
				if ((current.IsColonist || (current.RaceProps.IsMechanoid && current.Faction != null && current.Faction.IsPlayerSafe())) && current.Drafted)
				{
					ThingComp_CombatAI thingComp_CombatAI = current.AI();
					if (thingComp_CombatAI != null && thingComp_CombatAI.aiAutoControl)
					{
						return true;
					}
				}
			}
			return false;
		};
		autoControlToggle.toggleAction = delegate
		{
			bool flag = false;
			foreach (Pawn current in Find.Selector.SelectedPawns)
			{
				if ((current.IsColonist || (current.RaceProps.IsMechanoid && current.Faction != null && current.Faction.IsPlayerSafe())) && current.Drafted)
				{
					ThingComp_CombatAI thingComp_CombatAI = current.AI();
					if (thingComp_CombatAI != null && thingComp_CombatAI.aiAutoControl)
					{
						flag = true;
						break;
					}
				}
			}
			bool flag2 = !flag;
			foreach (Pawn current2 in Find.Selector.SelectedPawns)
			{
				if (current2.IsColonist || (current2.RaceProps.IsMechanoid && current2.Faction != null && current2.Faction.IsPlayerSafe()))
				{
					ThingComp_CombatAI thingComp_CombatAI2 = current2.AI();
					if (thingComp_CombatAI2 != null)
					{
						thingComp_CombatAI2.aiAutoControl = flag2;
						if (!flag2)
						{
							thingComp_CombatAI2.aiSearchAndDestroy = false;
							thingComp_CombatAI2.aiSearchAndDestroyMelee = false;
						}
					}
				}
			}
		};
		yield return autoControlToggle;
		if (!IsAIAutoControlled || Find.Selector.SelectedPawns.FirstOrDefault((Pawn pawn) => (pawn.IsColonist || (pawn.RaceProps.IsMechanoid && pawn.Faction != null && pawn.Faction.IsPlayerSafe())) && pawn.Drafted && (pawn.AI()?.IsAIAutoControlled ?? false)) != selPawn)
		{
			yield break;
		}
		bool anyRangedAC = false;
		bool anyMeleeAC = false;
		foreach (Pawn p2 in Find.Selector.SelectedPawns)
		{
			if ((!p2.IsColonist && (!p2.RaceProps.IsMechanoid || p2.Faction == null || !p2.Faction.IsPlayerSafe())) || !p2.Drafted)
			{
				continue;
			}
			ThingComp_CombatAI c = p2.AI();
			if (c != null && c.IsAIAutoControlled)
			{
				if (p2.equipment?.Primary == null || p2.equipment.Primary.def.IsMeleeWeapon)
				{
					anyMeleeAC = true;
				}
				else
				{
					anyRangedAC = true;
				}
			}
		}
		if (anyRangedAC)
		{
			Command_Toggle sdRanged = new Command_Toggle();
			sdRanged.defaultLabel = "CombatAI.Gizmos.SearchDestroy.Ranged".Translate();
			sdRanged.defaultDesc = "CombatAI.Gizmos.SearchDestroy.Ranged.Desc".Translate();
			sdRanged.icon = TexCommand.Attack;
			sdRanged.groupable = false;
			sdRanged.isActive = delegate
			{
				foreach (Pawn current in Find.Selector.SelectedPawns)
				{
					if ((current.IsColonist || (current.RaceProps.IsMechanoid && current.Faction != null && current.Faction.IsPlayerSafe())) && current.Drafted && current.equipment?.Primary != null && !current.equipment.Primary.def.IsMeleeWeapon)
					{
						ThingComp_CombatAI thingComp_CombatAI = current.AI();
						if (thingComp_CombatAI != null && thingComp_CombatAI.aiSearchAndDestroy)
						{
							return true;
						}
					}
				}
				return false;
			};
			sdRanged.toggleAction = delegate
			{
				bool flag = false;
				foreach (Pawn current in Find.Selector.SelectedPawns)
				{
					if ((current.IsColonist || (current.RaceProps.IsMechanoid && current.Faction != null && current.Faction.IsPlayerSafe())) && current.Drafted && current.equipment?.Primary != null && !current.equipment.Primary.def.IsMeleeWeapon)
					{
						ThingComp_CombatAI thingComp_CombatAI = current.AI();
						if (thingComp_CombatAI != null && thingComp_CombatAI.aiSearchAndDestroy)
						{
							flag = true;
							break;
						}
					}
				}
				bool flag2 = !flag;
				foreach (Pawn current2 in Find.Selector.SelectedPawns)
				{
					if ((current2.IsColonist || (current2.RaceProps.IsMechanoid && current2.Faction != null && current2.Faction.IsPlayerSafe())) && current2.equipment?.Primary != null && !current2.equipment.Primary.def.IsMeleeWeapon)
					{
						ThingComp_CombatAI thingComp_CombatAI2 = current2.AI();
						if (thingComp_CombatAI2 != null && thingComp_CombatAI2.IsAIAutoControlled)
						{
							thingComp_CombatAI2.aiSearchAndDestroy = flag2;
						}
					}
				}
			};
			yield return sdRanged;
		}
		if (!anyMeleeAC)
		{
			yield break;
		}
		Command_Toggle sdMelee = new Command_Toggle();
		sdMelee.defaultLabel = "CombatAI.Gizmos.SearchDestroy.Melee".Translate();
		sdMelee.defaultDesc = "CombatAI.Gizmos.SearchDestroy.Melee.Desc".Translate();
		sdMelee.icon = TexCommand.AttackMelee;
		sdMelee.groupable = false;
		sdMelee.isActive = delegate
		{
			foreach (Pawn current in Find.Selector.SelectedPawns)
			{
				if ((current.IsColonist || (current.RaceProps.IsMechanoid && current.Faction != null && current.Faction.IsPlayerSafe())) && current.Drafted && (current.equipment?.Primary == null || current.equipment.Primary.def.IsMeleeWeapon))
				{
					ThingComp_CombatAI thingComp_CombatAI = current.AI();
					if (thingComp_CombatAI != null && thingComp_CombatAI.aiSearchAndDestroyMelee)
					{
						return true;
					}
				}
			}
			return false;
		};
		sdMelee.toggleAction = delegate
		{
			bool flag = false;
			foreach (Pawn current in Find.Selector.SelectedPawns)
			{
				if ((current.IsColonist || (current.RaceProps.IsMechanoid && current.Faction != null && current.Faction.IsPlayerSafe())) && current.Drafted && (current.equipment?.Primary == null || current.equipment.Primary.def.IsMeleeWeapon))
				{
					ThingComp_CombatAI thingComp_CombatAI = current.AI();
					if (thingComp_CombatAI != null && thingComp_CombatAI.aiSearchAndDestroyMelee)
					{
						flag = true;
						break;
					}
				}
			}
			bool flag2 = !flag;
			foreach (Pawn current2 in Find.Selector.SelectedPawns)
			{
				if ((current2.IsColonist || (current2.RaceProps.IsMechanoid && current2.Faction != null && current2.Faction.IsPlayerSafe())) && (current2.equipment?.Primary == null || current2.equipment.Primary.def.IsMeleeWeapon))
				{
					ThingComp_CombatAI thingComp_CombatAI2 = current2.AI();
					if (thingComp_CombatAI2 != null && thingComp_CombatAI2.IsAIAutoControlled)
					{
						thingComp_CombatAI2.aiSearchAndDestroyMelee = flag2;
					}
				}
			}
		};
		yield return sdMelee;
	}

	public void ReleaseEscorts(bool success)
	{
		for (int i = 0; i < escorts.Count; i++)
		{
			Pawn escort = escorts[i];
			if (escort != null && !escort.Destroyed && !escort.Dead && !escort.Downed && escort.mindState.duty != null && escort.mindState.duty.focus == parent)
			{
				if (success)
				{
					escort.AI().releasedTick = GenTicks.TicksGame;
				}
				escort.AI().duties.FinishAllDuties(CombatAI_DutyDefOf.CombatAI_Escort, parent);
			}
		}
		if (success)
		{
			Predicate<Thing> validator = delegate(Thing t)
			{
				if (!t.HostileTo(selPawn))
				{
					ThingComp_CombatAI comp_Fast = t.GetComp_Fast<ThingComp_CombatAI>();
					if (comp_Fast != null && comp_Fast.IsSapping && comp_Fast.sapperNodes.Count > 3)
					{
						ReleaseEscorts(success: false);
						comp_Fast.cellBefore = IntVec3.Invalid;
						comp_Fast.sapperStartTick = GenTicks.TicksGame + 800;
						comp_Fast.sapperNodes.Clear();
					}
				}
				return false;
			};
			CompatHelpers.RegionwiseBFSWorker_NoOut(selPawn.Position, selPawn.Map, ThingRequest.ForGroup(ThingRequestGroup.Pawn), PathEndMode.InteractionCell, TraverseParms.For(selPawn), validator, null, 1, 4, 15);
		}
		escorts.Clear();
	}

	public void Notify_BeingTargeted(Thing enemy, Verb verb)
	{
		if (enemy != null && !enemy.Destroyed)
		{
			data.BeingTargeted(enemy);
			if (Rand.Chance(0.15f) && (selPawn.mindState.duty.Is(DutyDefOf.Defend) || selPawn.mindState.duty.Is(DutyDefOf.Escort)))
			{
				StartAggroCountdown(enemy);
			}
		}
		else
		{
			Log.Error($"{selPawn} received a null thing in Notify_BeingTargeted");
		}
	}

	public void Notify_Enemy(AIEnvAgentInfo info)
	{
		if (!scanning)
		{
			Log.Warning($"ISMA: Notify_EnemiesVisible called while not scanning. ({allEnemies.Count}, {Thread.CurrentThread.ManagedThreadId})");
			return;
		}
		if (info.thing is Pawn enemy)
		{
			if (enemy.Downed)
			{
				return;
			}
			DevelopmentalStage stage = enemy.DevelopmentalStage;
			if (stage <= DevelopmentalStage.Child && stage != DevelopmentalStage.None)
			{
				return;
			}
		}
		if (allEnemies.TryGetValue(info.thing, out var store))
		{
			info = store.Combine(info);
		}
		allEnemies[info.thing] = info;
	}

	public void Notify_Ally(AIEnvAgentInfo info)
	{
		if (!scanning)
		{
			Log.Warning($"ISMA: Notify_EnemiesVisible called while not scanning. ({allEnemies.Count}, {Thread.CurrentThread.ManagedThreadId})");
			return;
		}
		if (info.thing is Pawn ally)
		{
			if (ally.Downed)
			{
				return;
			}
			DevelopmentalStage stage = ally.DevelopmentalStage;
			if (stage <= DevelopmentalStage.Child && stage != DevelopmentalStage.None)
			{
				return;
			}
		}
		if (allAllies.TryGetValue(info.thing, out var store))
		{
			info = store.Combine(info);
		}
		allAllies[info.thing] = info;
	}

	public void Notify_WaitJobEnded()
	{
		lastInterupted -= 30;
	}

	public void Notify_SightReaderChanged(SightTracker.SightReader reader)
	{
		sightReader = reader;
	}

	public override void PostExposeData()
	{
		base.PostExposeData();
		if (Finder.Settings.Debug)
		{
			try
			{
				PersonalityTacker.PersonalityResult personality = parent.GetCombatPersonality();
				Scribe_Deep.Look(ref personality, "personality");
			}
			catch (Exception ex)
			{
				Log.Warning($"[CAI-5000] Failed to serialize combat personality for {parent}: {ex.Message}");
			}
		}
		Scribe_Deep.Look(ref data, "AIAgentData.0");
		if (data == null)
		{
			data = new AIAgentData();
		}
		Scribe_Deep.Look(ref duties, "duties2");
		Scribe_Deep.Look(ref abilities, "abilities2");
		Scribe_TargetInfo.Look(ref forcedTarget, "forcedTarget");
		Scribe_Values.Look(ref aiAutoControl, "aiAutoControl", defaultValue: false);
		Scribe_Values.Look(ref aiSearchAndDestroy, "aiSearchAndDestroy", defaultValue: false);
		Scribe_Values.Look(ref aiSearchAndDestroyMelee, "aiSearchAndDestroyMelee", defaultValue: false);
		if (duties == null)
		{
			duties = new Pawn_CustomDutyTracker(selPawn);
		}
		if (abilities == null)
		{
			abilities = new Pawn_AbilityCaster(selPawn);
		}
		duties.pawn = selPawn;
		abilities.pawn = selPawn;
	}

	private void TryStartSapperJob()
	{
		if (sapperNodes.Count == 0 || (sightReader.GetVisibilityToFriendlies(cellAhead) > 0f && GenTicks.TicksGame - sapperStartTick > 1000))
		{
			ReleaseEscorts(success: false);
			cellBefore = IntVec3.Invalid;
			sapperStartTick = -1;
			sapperNodes.Clear();
			return;
		}
		if (IsDeadOrDowned || (!selPawn.mindState.duty.Is(DutyDefOf.AssaultColony) && !selPawn.mindState.duty.Is(CombatAI_DutyDefOf.CombatAI_AssaultPoint) && !selPawn.mindState.duty.Is(DutyDefOf.AssaultThing)) || selPawn.CurJob.Is(JobDefOf.Wait_Combat) || selPawn.CurJob.Is(CombatAI_JobDefOf.CombatAI_Goto_Cover) || selPawn.CurJob.Is(CombatAI_JobDefOf.CombatAI_Goto_Retreat) || selPawn.CurJob.Is(CombatAI_JobDefOf.CombatAI_Goto_Duck))
		{
			ReleaseEscorts(success: false);
			cellBefore = IntVec3.Invalid;
			sapperStartTick = -1;
			sapperNodes.Clear();
			return;
		}
		Map map = selPawn.Map;
		Thing blocker = sapperNodes[0].GetEdifice(map);
		if (blocker == null)
		{
			return;
		}
		Job job = null;
		float miningSkill = selPawn.GetSkillLevelSafe(SkillDefOf.Mining, 0);
		PersonalityTacker.PersonalityResult personality = parent.GetCombatPersonality();
		if (findEscorts && Rand.Chance(1f - Maths.Min((float)escorts.Count / (Maths.Max(miningSkill, 7f) * personality.sapping), 0.85f)))
		{
			int count = escorts.Count;
			int countTarget = 7 + Mathf.FloorToInt(Maths.Max(miningSkill, 7f) * personality.sapping) + Maths.Min(sapperNodes.Count, 10);
			Faction faction = selPawn.Faction;
			Predicate<Thing> validator = delegate(Thing t)
			{
				if (count < countTarget && t.Faction == faction && t is Pawn { Destroyed: false } pawn && !pawn.CurJobDef.Is(JobDefOf.Mine) && !pawn.IsColonist && pawn.def != CombatAI_ThingDefOf.Mech_Tunneler && pawn.mindState?.duty?.def != CombatAI_DutyDefOf.CombatAI_Escort && (sightReader == null || sightReader.GetAbsVisibilityToEnemies(pawn.Position) == 0f) && (float)pawn.GetSkillLevelSafe(SkillDefOf.Mining, 0) < miningSkill)
				{
					ThingComp_CombatAI thingComp_CombatAI = pawn.AI();
					if (thingComp_CombatAI?.duties != null)
					{
						Pawn_CustomDutyTracker pawn_CustomDutyTracker = thingComp_CombatAI.duties;
						if (pawn_CustomDutyTracker != null && !pawn_CustomDutyTracker.Any(CombatAI_DutyDefOf.CombatAI_Escort) && !thingComp_CombatAI.IsSapping && GenTicks.TicksGame - thingComp_CombatAI.releasedTick > 600)
						{
							Pawn_CustomDutyTracker.CustomPawnDuty duty = CustomDutyUtility.Escort(selPawn, 20, 100, 600 + Mathf.CeilToInt(12f * selPawn.Position.DistanceTo(cellBefore)) + 540 * sapperNodes.Count + Rand.Int % 600);
							if (pawn.TryStartCustomDuty(duty))
							{
								escorts.Add(pawn);
							}
							if (thingComp_CombatAI.duties.curCustomDuty?.duty != duties.curCustomDuty?.duty)
							{
								count += 4;
							}
							else
							{
								count++;
							}
						}
					}
					return count == countTarget;
				}
				return false;
			};
			CompatHelpers.RegionwiseBFSWorker_NoOut(selPawn.Position, map, ThingRequest.ForGroup(ThingRequestGroup.Pawn), PathEndMode.InteractionCell, TraverseParms.For(selPawn), validator, null, 1, 10, 40);
		}
		float visibility = sightReader.GetAbsVisibilityToEnemies(cellBefore);
		if (!Mod_CE.active && (visibility > 0f || miningSkill < 9f) && (escorts.Count >= 2 || miningSkill == 0f))
		{
			job = TryStartRemoteSapper(selPawn, blocker, sapperNodes[0], cellBefore);
		}
		if (job == null)
		{
			if (visibility <= 0.01f && miningSkill > 0f)
			{
				job = DigUtility.PassBlockerJob(selPawn, blocker, cellBefore, canMineMineables: true, canMineNonMineables: true);
				job.playerForced = true;
				job.expiryInterval = 3600;
				job.maxNumMeleeAttacks = 300;
				if (!IsPerformingMeleeAnimation(selPawn))
				{
					selPawn.jobs.StartJob(job, JobCondition.InterruptForced);
				}
			}
			else
			{
				ReleaseEscorts(success: false);
				cellBefore = IntVec3.Invalid;
				sapperStartTick = -1;
				sapperNodes.Clear();
			}
		}
		if (!Mod_CE.active && job != null && job.def == JobDefOf.UseVerbOnThing)
		{
			TryStartSapperJobForEscort(blocker);
		}
	}

	private void TryStartSapperJobForEscort(Thing blocker)
	{
		foreach (Pawn ally in escorts)
		{
			if (!ally.Destroyed && ally.Spawned && !ally.Downed && !ally.Dead && !ally.IsUsingVerb() && sightReader.GetAbsVisibilityToEnemies(ally.Position) == 0f)
			{
				TryStartRemoteSapper(ally, blocker, sapperNodes[0], cellBefore);
			}
		}
	}

	private static Job TryStartRemoteSapper(Pawn pawn, Thing blocker, IntVec3 cellBlocker, IntVec3 cellBefore)
	{
		Verb verb = pawn.TryGetAttackVerb();
		if (verb.IsRangedSappingCompatible() && (verb.verbProps.burstShotCount > 1 || !pawn.RaceProps.IsMechanoid))
		{
			CastPositionRequest request = new CastPositionRequest
			{
				verb = verb,
				caster = pawn,
				target = blocker,
				maxRangeFromTarget = 10f
			};
			Vector3 dir = (cellBefore - cellBlocker).ToVector3();
			request.validator = (IntVec3 cell) => Mathf.Abs(Vector3.Angle((cell - cellBlocker).ToVector3(), dir)) <= 45f && cellBefore.DistanceToSquared(cell) >= 9;
			try
			{
				if (CastPositionFinder.TryFindCastPosition(request, out var loc))
				{
					if (IsPerformingMeleeAnimation(pawn))
					{
						return null;
					}
					Job job = JobMaker.MakeJob(JobDefOf.UseVerbOnThing);
					job.targetA = blocker;
					job.targetB = loc;
					job.verbToUse = verb;
					job.preventFriendlyFire = true;
					job.expiryInterval = JobGiver_AIFightEnemy.ExpiryInterval_ShooterSucceeded.RandomInRange;
					pawn.jobs.StartJob(job, JobCondition.InterruptForced);
					for (int i = 0; i < 4; i++)
					{
						job = JobMaker.MakeJob(JobDefOf.UseVerbOnThing);
						job.targetA = blocker;
						job.targetB = loc;
						job.verbToUse = verb;
						job.preventFriendlyFire = true;
						job.expiryInterval = JobGiver_AIFightEnemy.ExpiryInterval_ShooterSucceeded.RandomInRange;
						pawn.jobs.jobQueue.EnqueueFirst(job);
					}
					return job;
				}
			}
			catch (Exception arg)
			{
				Log.Error($"1. {arg}");
			}
		}
		return null;
	}
}
