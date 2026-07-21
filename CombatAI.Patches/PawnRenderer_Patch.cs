using System;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using CombatAI.Compatibility;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace CombatAI.Patches;

[HarmonyPatch(typeof(PawnRenderer), "RenderPawnAt")]
public static class PawnRenderer_Patch
{
	private static Func<PawnRenderer, Pawn> _getPawn;

	static PawnRenderer_Patch()
	{
		try
		{
			Type type = typeof(PawnRenderer);
			ParameterExpression param = Expression.Parameter(typeof(PawnRenderer), "pr");
			FieldInfo field = type.GetField("pawn", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null && field.FieldType == typeof(Pawn))
			{
				_getPawn = Expression.Lambda<Func<PawnRenderer, Pawn>>(Expression.Field(param, field), new ParameterExpression[1] { param }).Compile();
				return;
			}
			PropertyInfo prop = type.GetProperty("pawn", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ?? type.GetProperty("Pawn", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (prop != null && prop.PropertyType == typeof(Pawn))
			{
				_getPawn = Expression.Lambda<Func<PawnRenderer, Pawn>>(Expression.Property(param, prop), new ParameterExpression[1] { param }).Compile();
			}
		}
		catch
		{
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static Pawn GetPawnSafe(PawnRenderer instance)
	{
		if (_getPawn == null)
		{
			return CompatHelpers.GetPawn(instance);
		}
		return _getPawn(instance);
	}

	private static bool Prefix(PawnRenderer __instance, Vector3 drawLoc)
	{
		if (!Finder.Settings.FogOfWar_Enabled)
		{
			return true;
		}
		Pawn prPawn = GetPawnSafe(__instance);
		if (prPawn != null && prPawn.Spawned)
		{
			MapComponent_FogGrid grid = prPawn.Map?.GetComp_Fast<MapComponent_FogGrid>();
			if (grid != null)
			{
				return !grid.IsFogged(drawLoc.ToIntVec3());
			}
		}
		return true;
	}

	public static void Patch()
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected O, but got Unknown
		try
		{
			Harmony harmony = Finder.Harmony;
			HarmonyMethod prefix = new HarmonyMethod(typeof(PawnRenderer_Patch).GetMethod("DrawPrefix", BindingFlags.Static | BindingFlags.NonPublic));
			Type type = typeof(PawnRenderer);
			MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			MethodInfo[] array = methods;
			foreach (MethodInfo m in array)
			{
				if (m.Name == "DrawPawn")
				{
					Log.Message($"ISMA: Patching PawnRenderer.{m.Name} - {m}");
					harmony.Patch((MethodBase)m, prefix, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Error("ISMA: PawnRenderer DrawPawn manual patch failed: " + ex);
		}
	}

	private static bool DrawPrefix(PawnRenderer __instance, object[] __args)
	{
		try
		{
			if (!Finder.Settings.FogOfWar_Enabled)
			{
				return true;
			}
			Pawn prPawn = GetPawnSafe(__instance);
			if (prPawn != null && prPawn.Spawned)
			{
				MapComponent_FogGrid grid = prPawn.Map?.GetComp_Fast<MapComponent_FogGrid>();
				if (grid != null)
				{
					IntVec3 cell = IntVec3.Invalid;
					if (__args != null)
					{
						foreach (object a in __args)
						{
							if (a is Vector3 v)
							{
								cell = v.ToIntVec3();
								break;
							}
							if (a is IntVec3 iv)
							{
								cell = iv;
								break;
							}
							if (a is Thing t)
							{
								cell = t.Position;
								break;
							}
						}
					}
					if (cell.IsValid)
					{
						return !grid.IsFogged(cell);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warning("ISMA: PawnRenderer DrawPrefix exception: " + ex);
		}
		return true;
	}
}
