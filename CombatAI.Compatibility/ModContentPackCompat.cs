using System;
using System.Reflection;
using Verse;

namespace CombatAI.Compatibility;

public static class ModContentPackCompat
{
	public static string GetPackageIdPlayerFacing(ModContentPack pack)
	{
		if (pack == null)
		{
			return string.Empty;
		}
		Type t = pack.GetType();
		FieldInfo f = t.GetField("packageIdPlayerFacingInt", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null)
		{
			object v = f.GetValue(pack);
			if (v is string s)
			{
				return s;
			}
		}
		PropertyInfo p = t.GetProperty("PackageId", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null && p.GetValue(pack) is string v2)
		{
			return v2;
		}
		return pack.ToString();
	}
}
