using System;
using Verse;

namespace CombatAI;

public static class ExceptionUtility
{
	public static bool enabled = true;

	public static void ShowExceptionGui(this Exception er, bool rethrow = true)
	{
		Log.Error($"ISMA: base error {er}");
		if (rethrow)
		{
			throw er;
		}
	}
}
