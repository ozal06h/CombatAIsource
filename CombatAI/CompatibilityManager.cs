using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CombatAI.Compatibility;
using HarmonyLib;
using Verse;

namespace CombatAI;

public class CompatibilityManager
{
	private static List<Type> types;

	public static void Initialize()
	{
		types = (from t in typeof(CompatibilityManager).Assembly.GetTypes()
			where t.HasAttribute<LoadIf>()
			select t).ToList();
		LoadIf attr;
		foreach (Type type in types)
		{
			if ((attr = type.TryGetAttribute<LoadIf>()) == null || attr.packageId == null)
			{
				continue;
			}
			bool loaded = LoadedModManager.RunningMods.Any((ModContentPack m) => ModContentPackCompat.GetPackageIdPlayerFacing(m).ToLower() == attr.packageId || m.PackageId == attr.packageId);
			if (loaded)
			{
				Log.Message("CAI: attempting LoadIf for " + attr.packageId);
				foreach (FieldInfo field in AccessTools.GetDeclaredFields(type))
				{
					if (!field.IsStatic || field.HasAttribute<UnsavedAttribute>())
					{
						continue;
					}
					bool success = false;
					Type fieldType = field.FieldType;
					LoadNamed named;
					if (typeof(Def).IsAssignableFrom(fieldType))
					{
						field.SetValue(null, AccessTools.Method(typeof(DefDatabase<>).MakeGenericType(fieldType), "GetNamed", (Type[])null, (Type[])null).Invoke(null, new object[2] { field.Name, false }));
						success = true;
					}
					else if (field.HasAttribute<LoadNamed>() && (named = field.TryGetAttribute<LoadNamed>())?.name != null)
					{
						switch (named.type)
						{
						case LoadableType.Unspecified:
							if (typeof(Type).IsAssignableFrom(fieldType))
							{
								field.SetValue(null, AccessTools.TypeByName(named.name));
								success = true;
							}
							else if (typeof(FieldInfo).IsAssignableFrom(fieldType))
							{
								field.SetValue(null, AccessTools.Field(named.name));
								success = true;
							}
							else if (typeof(MethodInfo).IsAssignableFrom(fieldType))
							{
								field.SetValue(null, AccessTools.Method(named.name, named.prams, (Type[])null));
								success = true;
							}
							break;
						case LoadableType.Field:
							field.SetValue(null, AccessTools.Field(named.name));
							success = true;
							break;
						case LoadableType.Type:
							field.SetValue(null, AccessTools.TypeByName(named.name));
							success = true;
							break;
						case LoadableType.Constructor:
							field.SetValue(null, AccessTools.Constructor(AccessTools.TypeByName(named.name), named.prams, false));
							success = true;
							break;
						case LoadableType.Setter:
							field.SetValue(null, AccessTools.PropertySetter(named.name));
							success = true;
							break;
						case LoadableType.Getter:
							field.SetValue(null, AccessTools.PropertyGetter(named.name));
							success = true;
							break;
						case LoadableType.Method:
							field.SetValue(null, AccessTools.Method(named.name, named.prams, (Type[])null));
							success = true;
							break;
						}
					}
					else if (typeof(bool).IsAssignableFrom(fieldType) && field.Name == "active")
					{
						field.SetValue(null, true);
						success = true;
					}
					if (!success || field.GetValue(null) == null)
					{
						Log.Error($"CAI: Failed to find '{field.Name}'({field.FieldType}) from '{attr.packageId}'");
					}
					else
					{
						Log.Message($"CAI: <color=green>Load success</color> '{field.Name}'t<{field.FieldType}> from '{attr.packageId}'");
					}
				}
			}
			foreach (MethodInfo method in AccessTools.GetDeclaredMethods(type))
			{
				RunIf runned;
				if (method.HasAttribute<RunIf>() && (runned = method.TryGetAttribute<RunIf>()) != null && loaded == runned.loaded)
				{
					method.Invoke(null, new object[0]);
				}
			}
		}
	}

	private static T GetDef<T>(string name) where T : Def
	{
		return DefDatabase<T>.GetNamed(name);
	}
}
