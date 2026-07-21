using System;
using System.Reflection;
using Verse;

namespace CombatAI.Compatibility;

public static class TickManagerCompat
{
	public static long GetTicksGame()
	{
		try
		{
			Type t = typeof(Find).Assembly.GetType("Verse.TickManager");
			if (t == null)
			{
				t = typeof(TickManager);
			}
			PropertyInfo prop = t.GetProperty("TicksGame", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (prop != null)
			{
				return Convert.ToInt64(prop.GetValue(Find.TickManager));
			}
			FieldInfo f = t.GetField("ticksGameInt", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (f != null)
			{
				return Convert.ToInt64(f.GetValue(Find.TickManager));
			}
		}
		catch
		{
		}
		return 0L;
	}
}
