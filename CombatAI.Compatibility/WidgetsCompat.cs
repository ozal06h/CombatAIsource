using System;
using System.Reflection;
using UnityEngine;
using Verse;

namespace CombatAI.Compatibility;

public static class WidgetsCompat
{
	public static Color MenuSectionBGBorderColor
	{
		get
		{
			Type t = typeof(Widgets);
			FieldInfo f = t.GetField("MenuSectionBGBorderColor", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (f != null)
			{
				object value = f.GetValue(null);
				if (value is Color)
				{
					return (Color)value;
				}
			}
			PropertyInfo p = t.GetProperty("MenuSectionBGBorderColor", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (p != null)
			{
				object value = p.GetValue(null);
				if (value is Color)
				{
					return (Color)value;
				}
			}
			return Color.black;
		}
	}
}
