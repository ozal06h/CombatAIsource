using System;
using System.Reflection;
using Verse;

namespace CombatAI.Compatibility;

public static class PawnMeleeVerbsCompat
{
	public static Verb GetCurMeleeVerb(object meleeVerbs)
	{
		if (meleeVerbs == null)
		{
			return null;
		}
		Type t = meleeVerbs.GetType();
		PropertyInfo p = t.GetProperty("curMeleeVerb", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null && p.GetValue(meleeVerbs) is Verb v)
		{
			return v;
		}
		PropertyInfo p2 = t.GetProperty("CurMeleeVerb", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p2 != null && p2.GetValue(meleeVerbs) is Verb v2)
		{
			return v2;
		}
		FieldInfo f = t.GetField("curMeleeVerb", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null && f.GetValue(meleeVerbs) is Verb v3)
		{
			return v3;
		}
		return null;
	}
}
