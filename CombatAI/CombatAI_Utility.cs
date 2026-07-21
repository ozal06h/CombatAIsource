using System.Runtime.CompilerServices;
using CombatAI.Compatibility;
using CombatAI.Squads;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace CombatAI;

public static class CombatAI_Utility
{
	private class IsApproachingMeleeTargetCache
	{
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsBurning_Fast(this Pawn pawn)
	{
		return pawn.CompAttachBase()?.HasAttachment(ThingDefOf.Fire) ?? false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool Is<T>(this T def, T other) where T : Def
	{
		if (def != null && other != null)
		{
			return def == other;
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool Is<T>(this Job job, T other) where T : Def
	{
		if (job != null && other != null)
		{
			return (object)job.def == other;
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool Is<T>(this PawnDuty duty, T other) where T : Def
	{
		if (duty != null && other != null)
		{
			return (object)duty.def == other;
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool Is<T>(this Thing thing, T other) where T : Def
	{
		if (thing != null && other != null)
		{
			return (object)thing.def == other;
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool Is<T>(this Thing thing, Thing other) where T : Def
	{
		if (thing != null && other != null)
		{
			return thing == other;
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsDormant(this Thing thing)
	{
		if (!TKVCache<Thing, CompCanBeDormant, bool>.TryGet(thing, out var value, 240))
		{
			CompCanBeDormant dormant = thing.GetComp_Fast<CompCanBeDormant>();
			TKVCache<Thing, CompCanBeDormant, bool>.Put(thing, dormant != null && !dormant.Awake);
		}
		return value;
	}

	public static IntVec3 TryGetNextDutyDest(this Pawn pawn, float maxDistFromPawn = -1f)
	{
		if (pawn.mindState?.duty == null || !pawn.mindState.duty.focus.IsValid)
		{
			return IntVec3.Invalid;
		}
		Tuple<int, int, IntVec3> key = new Tuple<int, int, IntVec3>
		{
			val1 = pawn.thingIDNumber,
			val2 = pawn.mindState.duty.def.index,
			val3 = pawn.mindState.duty.focus.Cell
		};
		if (!TKVCache<Tuple<int, int, IntVec3>, PawnDuty, IntVec3>.TryGet(key, out var dutyDest, 600))
		{
			dutyDest = IntVec3.Invalid;
			if ((float)pawn.mindState.duty.focus.Cell.DistanceToSquared(pawn.Position) > Maths.Sqr(Maths.Max(pawn.mindState.duty.radius, 10f)))
			{
				PawnPath path = PathFinderCompat.FindPath(pawn.Map, pawn.Position, pawn.mindState.duty.focus.Cell, pawn);
				if (path != null && (path.GetNodes()?.Count ?? 0) > 0)
				{
					maxDistFromPawn = Mathf.Clamp(maxDistFromPawn, 5f, 64f);
					int i = path.GetNodes().Count - 1;
					float maxDistSqr = Maths.Sqr(maxDistFromPawn);
					IntVec3 pawnPos = pawn.Position;
					while (i >= 0 && (float)path.GetNodes()[i].DistanceToSquared(pawnPos) < maxDistSqr)
					{
						i--;
					}
					dutyDest = path.GetNodes()[Maths.Max(i, 0)];
					path.ReleaseToPool();
				}
			}
			TKVCache<Tuple<int, int, IntVec3>, PawnDuty, IntVec3>.Put(key, dutyDest);
		}
		return dutyDest;
	}

	public static bool IsApproachingMeleeTarget(this Pawn pawn, float distLimit = 5f, bool allowCached = true)
	{
		if (!allowCached || !TKVCache<Pawn, IsApproachingMeleeTargetCache, bool>.TryGet(pawn, out var result, 5))
		{
			result = pawn.IsApproachingMeleeTarget(out var _, distLimit);
			if (allowCached)
			{
				TKVCache<Pawn, IsApproachingMeleeTargetCache, bool>.Put(pawn, result);
			}
		}
		return result;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsApproachingMeleeTarget(this Pawn pawn, out Thing target, float distLimit = 5f)
	{
		target = null;
		Job attackJob;
		if ((attackJob = pawn.CurJob).Is(JobDefOf.AttackMelee) && attackJob.targetA.IsValid && (float)attackJob.targetA.Cell.DistanceToSquared(pawn.Position) <= distLimit * distLimit)
		{
			return (target = attackJob.targetA.Thing) != null;
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Verb TryGetAttackVerb(this Thing thing)
	{
		if (thing is Pawn { equipment: var equipment } pawn)
		{
			if (equipment != null && equipment.Primary != null && equipment.PrimaryEq.PrimaryVerb.Available() && (!equipment.PrimaryEq.PrimaryVerb.verbProps.onlyManualCast || (pawn.CurJob != null && pawn.CurJob.def != JobDefOf.Wait_Combat)))
			{
				return equipment.PrimaryEq.PrimaryVerb;
			}
			Pawn_MeleeVerbs meleeVerbs = pawn.meleeVerbs;
			if (meleeVerbs != null)
			{
				Verb cur = PawnMeleeVerbsCompat.GetCurMeleeVerb(meleeVerbs);
				if (cur != null)
				{
					return cur;
				}
				if (!TKVCache<Thing, Pawn_MeleeVerbs, Verb>.TryGet(thing, out var verb, 600) || verb == null || verb.DirectOwner != thing)
				{
					TKVCache<Thing, Pawn_MeleeVerbs, Verb>.Put(thing, verb = meleeVerbs.TryGetMeleeVerb(null));
					return verb;
				}
			}
			return null;
		}
		if (thing is Building_Turret turret)
		{
			return turret.AttackVerb;
		}
		return null;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool HasWeaponVisible(this Pawn pawn)
	{
		Job curJob = pawn.CurJob;
		if (curJob == null || !curJob.def.alwaysShowWeapon)
		{
			return pawn.mindState?.duty?.def.alwaysShowWeapon == true;
		}
		return true;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool TryGetAvoidanceReader(this Pawn pawn, out AvoidanceTracker.AvoidanceReader reader)
	{
		return pawn.Map.GetComp_Fast<AvoidanceTracker>().TryGetReader(pawn, out reader);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int GetSkillLevelSafe(this Pawn pawn, SkillDef def, int fallback)
	{
		return pawn?.skills?.GetSkill(def).Level ?? fallback;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool TryGetSightReader(this Pawn pawn, out SightTracker.SightReader reader)
	{
		if (pawn.Map.GetComp_Fast<SightTracker>().TryGetReader(pawn, out reader) && reader != null)
		{
			reader.armor = pawn.GetArmorReport();
			return true;
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ISGrid<float> GetFloatGrid(this Map map)
	{
		ISGrid<float> grid = map.GetComp_Fast<MapComponent_CombatAI>().f_grid;
		grid.Reset();
		return grid;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static CellFlooder GetCellFlooder(this Map map)
	{
		return map.GetComp_Fast<MapComponent_CombatAI>().flooder;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong GetThingFlags(this Thing thing)
	{
		return (ulong)(1L << thing.GetThingFlagsIndex());
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int GetThingFlagsIndex(this Thing thing)
	{
		return thing.thingIDNumber % 64;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong GetSquadFlags(this Squad squad)
	{
		if (squad == null)
		{
			return 0uL;
		}
		return (ulong)(1L << squad.squadIDNumber % 64);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong GetSquadFlags(this Pawn pawn)
	{
		return (ulong)(1L << pawn.GetSquadFlagsIndex());
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int GetSquadFlagsIndex(this Pawn pawn)
	{
		return (pawn.AI()?.squad?.squadIDNumber).GetValueOrDefault();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsRangedSappingCompatible(this Verb verb)
	{
		if (verb != null && !verb.IsMeleeAttack && verb != null && !(verb is Verb_SpewFire) && !(verb is Verb_ShootBeam) && !verb.IsEMP())
		{
			return !verb.verbProps.CausesExplosion;
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsUsingVerb(this Pawn pawn)
	{
		return pawn.CurJobDef?.Is(JobDefOf.UseVerbOnThing) ?? false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static PersonalityTacker.PersonalityResult GetCombatPersonality(this Thing thing, int expiry = 240)
	{
		if (!TKCache<Thing, PersonalityTacker.PersonalityResult>.TryGet(thing, out var result, expiry))
		{
			TKCache<Thing, PersonalityTacker.PersonalityResult>.Put(thing, result = Current.Game.GetComponent<PersonalityTacker>().GetPersonality(thing));
		}
		return result;
	}
}
