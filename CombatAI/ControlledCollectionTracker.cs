using System.Collections.Generic;

namespace CombatAI;

public class ControlledCollectionTracker
{
	public abstract class ITCollection
	{
		public abstract bool IsValid { get; }

		public abstract bool TryGetCount(out int count);
	}

	public class ITList<T>
	{
	}

	public static void Register<T>(ICollection<T> collection)
	{
	}
}
