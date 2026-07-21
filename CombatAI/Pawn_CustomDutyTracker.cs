using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace CombatAI;

public class Pawn_CustomDutyTracker : IExposable
{
	public class CustomPawnDuty : IExposable
	{
		public bool canExitMap = true;

		public bool canFlee = true;

		public PawnDuty duty;

		public int endOnDistToFocusLarger;

		public int endOnDistToFocusLess;

		public bool endOnFocusDeath;

		public bool endOnFocusDestroyed;

		public bool endOnFocusDowned;

		public DutyDef endOnFocusDutyNot;

		public bool endOnTookDamage;

		public int expireAfter;

		public int expiresAt = -1;

		public bool finished;

		public int startAfter;

		public int startsAt = -1;

		public void ExposeData()
		{
			Scribe_Deep.Look(ref duty, "duty");
			Scribe_Values.Look(ref finished, "finished", defaultValue: false);
			Scribe_Values.Look(ref expireAfter, "expireAfter", 0);
			Scribe_Values.Look(ref startAfter, "startAfter", 0);
			Scribe_Values.Look(ref startsAt, "startsAt", -1);
			Scribe_Values.Look(ref expiresAt, "expiresAt", -1);
			Scribe_Values.Look(ref endOnDistToFocusLarger, "failOnDistanceToFocus", 0);
			Scribe_Values.Look(ref endOnDistToFocusLess, "endOnDistanceToFocus", 0);
			Scribe_Values.Look(ref endOnFocusDeath, "failOnFocusDeath", defaultValue: false);
			Scribe_Values.Look(ref endOnFocusDowned, "failOnFocusDowned", defaultValue: false);
			Scribe_Values.Look(ref endOnFocusDestroyed, "failOnFocusDestroyed", defaultValue: false);
			Scribe_Values.Look(ref canFlee, "canFlee", defaultValue: true);
			Scribe_Values.Look(ref endOnTookDamage, "endOnTookDamage", defaultValue: false);
			Scribe_Values.Look(ref canExitMap, "canExitMap", defaultValue: true);
			Scribe_Defs.Look(ref endOnFocusDutyNot, "failOnFocusDutyNot");
		}
	}

	public CustomPawnDuty curCustomDuty;

	public Pawn pawn;

	public List<CustomPawnDuty> queue = new List<CustomPawnDuty>();

	public DutyDef CurDutyDef => curCustomDuty?.duty?.def ?? pawn.mindState?.duty?.def ?? null;

	public Pawn_CustomDutyTracker()
	{
	}

	public Pawn_CustomDutyTracker(Pawn pawn)
	{
		this.pawn = pawn;
	}

	public void ExposeData()
	{
		Scribe_References.Look(ref pawn, "pawn");
		Scribe_Deep.Look(ref curCustomDuty, "curCustomDuty3");
		Scribe_Collections.Look(ref queue, "queue4", LookMode.Deep);
		if (queue == null)
		{
			queue = new List<CustomPawnDuty>();
		}
	}

	public void TickRare()
	{
		if (curCustomDuty != null)
		{
			if (curCustomDuty.finished)
			{
				curCustomDuty = null;
				pawn.mindState.duty = null;
			}
			else if (curCustomDuty.expiresAt > 0 && curCustomDuty.expiresAt <= GenTicks.TicksGame)
			{
				curCustomDuty = null;
				pawn.mindState.duty = null;
			}
			else if (curCustomDuty.endOnDistToFocusLarger > 0 && curCustomDuty.duty.focus.Cell.IsValid && curCustomDuty.duty.focus.Cell.DistanceToSquared(pawn.Position) > Maths.Sqr(curCustomDuty.endOnDistToFocusLarger))
			{
				curCustomDuty = null;
				pawn.mindState.duty = null;
			}
			else if (curCustomDuty.endOnDistToFocusLess > 0 && curCustomDuty.duty.focus.Cell.IsValid && curCustomDuty.duty.focus.Cell.DistanceToSquared(pawn.Position) < Maths.Sqr(curCustomDuty.endOnDistToFocusLess))
			{
				curCustomDuty = null;
				pawn.mindState.duty = null;
			}
			else if (curCustomDuty.duty.focus.Thing != null)
			{
				Thing focus = curCustomDuty.duty.focus.Thing;
				if (curCustomDuty.endOnFocusDestroyed && (focus.Destroyed || !focus.Spawned))
				{
					curCustomDuty = null;
					pawn.mindState.duty = null;
				}
				else if (!pawn.CanReach(focus, PathEndMode.InteractionCell, Danger.Deadly, canBashDoors: true, canBashFences: true))
				{
					curCustomDuty = null;
					pawn.mindState.duty = null;
				}
				else if (curCustomDuty.endOnFocusDeath || curCustomDuty.endOnFocusDowned)
				{
					if (!(focus is Pawn fpawn))
					{
						curCustomDuty = null;
						pawn.mindState.duty = null;
					}
					else if ((curCustomDuty.endOnFocusDowned || curCustomDuty.endOnFocusDeath) && fpawn.Dead)
					{
						curCustomDuty = null;
						pawn.mindState.duty = null;
					}
					else if (curCustomDuty.endOnFocusDowned && fpawn.Downed)
					{
						curCustomDuty = null;
						pawn.mindState.duty = null;
					}
					else if (curCustomDuty.endOnFocusDutyNot != null && fpawn.mindState?.duty?.def != curCustomDuty.endOnFocusDutyNot)
					{
						curCustomDuty = null;
						pawn.mindState.duty = null;
					}
				}
			}
		}
		if (curCustomDuty == null && queue.Count > 0)
		{
			while (queue.Count > 0)
			{
				CustomPawnDuty next = queue[0];
				if (!next.finished)
				{
					if (next.startsAt > GenTicks.TicksGame)
					{
						break;
					}
					if (next.expiresAt < 0 || next.expiresAt > GenTicks.TicksGame)
					{
						curCustomDuty = next;
						break;
					}
				}
				queue.RemoveAt(0);
			}
		}
		if (curCustomDuty != null && pawn.mindState.duty != curCustomDuty.duty && !IsForcedDuty(pawn.mindState.duty?.def ?? null))
		{
			pawn.mindState.duty = curCustomDuty.duty;
		}
	}

	public void FinishAllDuties(DutyDef def, Thing focus = null)
	{
		for (int i = 0; i < queue.Count; i++)
		{
			CustomPawnDuty custom = queue[i];
			if (custom.duty?.def == def && (focus == null || custom.duty.focus == focus || custom.duty.focusSecond == focus))
			{
				custom.finished = true;
			}
		}
		if (curCustomDuty != null && curCustomDuty.duty?.def == def && (focus == null || curCustomDuty.duty.focus == focus || curCustomDuty.duty.focusSecond == focus))
		{
			curCustomDuty.finished = true;
		}
	}

	public void StartDuty(CustomPawnDuty duty, bool returnCurDutyToQueue = true)
	{
		if (IsForcedDuty(pawn.mindState.duty?.def ?? null) || (curCustomDuty != null && IsForcedDuty(curCustomDuty.duty.def)))
		{
			return;
		}
		if (returnCurDutyToQueue)
		{
			if (curCustomDuty != null)
			{
				EnqueueFirst(curCustomDuty);
			}
			else if (pawn.mindState.duty != null)
			{
				CustomPawnDuty custom = new CustomPawnDuty();
				custom.duty = pawn.mindState.duty;
				EnqueueFirst(custom);
			}
		}
		if (duty.startAfter > 0)
		{
			duty.startsAt = GenTicks.TicksGame + duty.startAfter;
		}
		if (duty.expireAfter > 0)
		{
			duty.expiresAt = GenTicks.TicksGame + duty.expireAfter;
		}
		curCustomDuty = duty;
		if (pawn.mindState != null)
		{
			pawn.mindState.duty = duty.duty;
		}
	}

	public void Enqueue(CustomPawnDuty duty)
	{
		if (duty.startAfter > 0)
		{
			duty.startsAt = GenTicks.TicksGame + duty.startAfter;
		}
		if (duty.expireAfter > 0)
		{
			duty.expiresAt = GenTicks.TicksGame + duty.expireAfter;
		}
		queue.Add(duty);
	}

	public void EnqueueFirst(CustomPawnDuty duty)
	{
		if (duty.startAfter > 0)
		{
			duty.startsAt = GenTicks.TicksGame + duty.startAfter;
		}
		if (duty.expireAfter > 0)
		{
			duty.expiresAt = GenTicks.TicksGame + duty.expireAfter;
		}
		queue.Insert(0, duty);
	}

	public bool Any(DutyDef def)
	{
		if (curCustomDuty?.duty.def != def)
		{
			return queue.Any((CustomPawnDuty d) => d.duty.def == def);
		}
		return true;
	}

	private bool IsExitDuty(DutyDef def)
	{
		if (def != null)
		{
			if (def != DutyDefOf.ExitMapBest && def != DutyDefOf.ExitMapRandom && def != DutyDefOf.ExitMapNearDutyTarget && def != DutyDefOf.ExitMapBestAndDefendSelf && def != DutyDefOf.TravelOrLeave)
			{
				return def == DutyDefOf.TravelOrWait;
			}
			return true;
		}
		return false;
	}

	private bool IsForcedDuty(DutyDef def)
	{
		if (def != null)
		{
			if (!IsExitDuty(def) && def != DutyDefOf.PrisonerEscape && def != DutyDefOf.PrisonerEscapeSapper && def != DutyDefOf.PrisonerAssaultColony && def != DutyDefOf.Kidnap)
			{
				return def == DutyDefOf.Steal;
			}
			return true;
		}
		return false;
	}

	public void Notify_TookDamage()
	{
		CustomPawnDuty customPawnDuty = curCustomDuty;
		if (customPawnDuty != null && customPawnDuty.endOnTookDamage)
		{
			curCustomDuty = null;
		}
	}
}
