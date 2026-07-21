using System.Collections.Generic;
using Verse;

namespace CombatAI.Compatibility;

public static class DefDatabaseCompat
{
	public static bool TryGetByName<T>(string defName, out T def) where T : Def
	{
		def = null;
		if (string.IsNullOrEmpty(defName))
		{
			return false;
		}
		try
		{
			List<T> list = DefDatabase<T>.AllDefsListForReading;
			if (list == null)
			{
				return false;
			}
			for (int i = 0; i < list.Count; i++)
			{
				T d = list[i];
				string dn = d.defName ?? d.defName;
				if (dn == defName)
				{
					def = d;
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}
}
