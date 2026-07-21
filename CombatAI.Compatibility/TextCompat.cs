using System;
using System.Reflection;
using UnityEngine;
using Verse;

namespace CombatAI.Compatibility;

public static class TextCompat
{
	public static void SetAnchor(TextAnchor anchor)
	{
		try
		{
			Type t = typeof(Text);
			FieldInfo f = t.GetField("anchorInt", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (f != null)
			{
				f.SetValue(null, anchor);
				return;
			}
			PropertyInfo p = t.GetProperty("anchor", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (p != null)
			{
				p.SetValue(null, anchor);
			}
		}
		catch
		{
		}
	}

	public static void SetWordWrap(bool wordWrap)
	{
		try
		{
			Type t = typeof(Text);
			FieldInfo f = t.GetField("wordWrapInt", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (f != null)
			{
				f.SetValue(null, wordWrap);
				return;
			}
			PropertyInfo p = t.GetProperty("wordWrap", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (p != null)
			{
				p.SetValue(null, wordWrap);
			}
		}
		catch
		{
		}
	}
}
