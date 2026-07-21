using System;
using Verse;

namespace CombatAI;

public struct AIEnvAgentInfo(Thing thing, AIEnvAgentState state) : IEquatable<Thing>, IEquatable<AIEnvAgentInfo>
{
	public AIEnvAgentState state = state;

	public readonly Thing thing = thing;

	public bool IsValid => thing != null;

	public AIEnvAgentInfo Combine(AIEnvAgentInfo other)
	{
		if (other.thing != thing)
		{
			throw new InvalidOperationException("Both items must have the same parent thing");
		}
		return new AIEnvAgentInfo(thing, state | other.state);
	}

	public bool Equals(Thing other)
	{
		return other == thing;
	}

	public bool Equals(AIEnvAgentInfo other)
	{
		return other.thing == thing;
	}

	public override bool Equals(object obj)
	{
		if (!(obj is Thing thing) || this.thing != thing)
		{
			if (obj is AIEnvAgentInfo other)
			{
				return other.thing == this.thing;
			}
			return false;
		}
		return true;
	}

	public override int GetHashCode()
	{
		return thing?.GetHashCode() ?? (-1);
	}
}
