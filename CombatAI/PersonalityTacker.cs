using System.Runtime.CompilerServices;
using RimWorld;
using Verse;

namespace CombatAI;

public class PersonalityTacker : GameComponent
{
	public struct PersonalityResult : IExposable
	{
		private const int version = 1;

		private static readonly PersonalityResult _default;

		private bool _valid;

		public float retreat;

		public float duck;

		public float cover;

		public float sapping;

		public float pathing;

		public float group;

		public bool IsValid
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				return _valid;
			}
		}

		public static PersonalityResult Default
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				return _default;
			}
		}

		static PersonalityResult()
		{
			_default = new PersonalityResult
			{
				retreat = 1f,
				duck = 1f,
				cover = 1f,
				sapping = 1f,
				pathing = 1f,
				group = 1f,
				_valid = true
			};
		}

		public static PersonalityResult operator +(PersonalityResult first, PersonalityResult second)
		{
			return new PersonalityResult
			{
				retreat = first.retreat + second.retreat,
				duck = first.duck + second.duck,
				cover = first.cover + second.cover,
				sapping = first.sapping + second.sapping,
				pathing = first.pathing + second.pathing,
				group = first.group + second.group,
				_valid = true
			};
		}

		public static PersonalityResult operator *(PersonalityResult first, PersonalityResult second)
		{
			return new PersonalityResult
			{
				retreat = first.retreat * second.retreat,
				duck = first.duck * second.duck,
				cover = first.cover * second.cover,
				sapping = first.sapping * second.sapping,
				pathing = first.pathing * second.pathing,
				group = first.group * second.group,
				_valid = true
			};
		}

		public static PersonalityResult operator +(PersonalityResult first, float val)
		{
			return new PersonalityResult
			{
				retreat = first.retreat + val,
				duck = first.duck + val,
				cover = first.cover + val,
				sapping = first.sapping + val,
				pathing = first.pathing + val,
				group = first.group + val,
				_valid = true
			};
		}

		public static PersonalityResult operator *(PersonalityResult first, float val)
		{
			return new PersonalityResult
			{
				retreat = first.retreat * val,
				duck = first.duck * val,
				cover = first.cover * val,
				sapping = first.sapping * val,
				pathing = first.pathing * val,
				group = first.group * val,
				_valid = true
			};
		}

		public static PersonalityResult From(Settings.FactionTechSettings settings)
		{
			return new PersonalityResult
			{
				retreat = settings.retreat,
				duck = settings.duck,
				cover = settings.cover,
				sapping = settings.sapping,
				pathing = settings.pathing,
				group = settings.group,
				_valid = true
			};
		}

		public void ExposeData()
		{
			Scribe_Values.Look(ref retreat, $"retreat.{1}", 1f);
			Scribe_Values.Look(ref duck, $"duck.{1}", 1f);
			Scribe_Values.Look(ref cover, $"cover.{1}", 1f);
			Scribe_Values.Look(ref sapping, $"sapping.{1}", 1f);
			Scribe_Values.Look(ref pathing, $"pathing.{1}", 1f);
			Scribe_Values.Look(ref group, $"group.{1}", 1f);
			Scribe_Values.Look(ref _valid, $"valid.{1}", defaultValue: false);
		}
	}

	public PersonalityTacker(Game game)
	{
	}

	public PersonalityResult GetPersonality(Thing thing)
	{
		if (thing == null)
		{
			return PersonalityResult.From(Finder.Settings.GetTechSettings(TechLevel.Undefined));
		}
		if (thing is Pawn pawn && pawn.RaceProps.Animal)
		{
			return PersonalityResult.From(Finder.Settings.GetTechSettings(TechLevel.Animal));
		}
		return GetPersonality(thing.Faction);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public PersonalityResult GetPersonality(Faction faction)
	{
		if (faction == null)
		{
			return PersonalityResult.From(Finder.Settings.GetTechSettings(TechLevel.Undefined));
		}
		if (faction.leader == null || !Finder.Settings.Personalities_Enabled)
		{
			return PersonalityResult.From(Finder.Settings.GetTechSettings(faction.def.techLevel));
		}
		return PersonalityResult.From(Finder.Settings.GetTechSettings(faction.def.techLevel)) * 0.6f + GetPawnPersonality(faction.leader) * 0.2f + GetFactionPersonality(faction) * 0.2f;
	}

	private PersonalityResult GetPawnPersonality(Pawn pawn)
	{
		if (!TKVCache<int, Pawn, PersonalityResult>.TryGet(pawn.thingIDNumber, out var result) || !result.IsValid)
		{
			int seed = pawn.thingIDNumber;
			Rand.PushState(seed + GenTicks.TicksGame % 3600000 / 420000);
			result = PersonalityResult.Default;
			result.retreat = Rand.Range(0f, 2f);
			result.duck = Rand.Range(0f, 2f);
			result.sapping = Rand.Range(0f, 2f);
			result.pathing = Rand.Range(0.5f, 2f);
			result.cover = Rand.Range(0.5f, 2f);
			result.group = Rand.Range(0.5f, 2f);
			Rand.PopState();
			TKVCache<int, Pawn, PersonalityResult>.Put(pawn.thingIDNumber, result);
		}
		return result;
	}

	private PersonalityResult GetFactionPersonality(Faction faction)
	{
		if (!TKVCache<int, Faction, PersonalityResult>.TryGet(faction.loadID, out var result) || !result.IsValid)
		{
			int seed = faction.loadID;
			Rand.PushState(seed + GenTicks.TicksGame % 3600000 / 120000);
			result = PersonalityResult.Default;
			result.retreat = Rand.Range(0f, 2f);
			result.duck = Rand.Range(0f, 2f);
			result.sapping = Rand.Range(0f, 2f);
			result.pathing = Rand.Range(0.5f, 2f);
			result.cover = Rand.Range(0.5f, 2f);
			result.group = Rand.Range(0.5f, 2f);
			Rand.PopState();
			TKVCache<int, Faction, PersonalityResult>.Put(faction.loadID, result);
		}
		return result;
	}
}
