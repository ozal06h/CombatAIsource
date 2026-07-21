using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace CombatAI.Patches;

public static class LabelSuppressor_Patch
{
	private static readonly string[] CandidateNames = new string[10] { "DrawLabel", "DrawPawnLabel", "DrawGUIOverlay", "DrawName", "DoNameLabel", "DrawPawnGUI", "DrawPawnOverlay", "DrawNameLabel", "DrawPawnLabelAt", "DrawHeadLabel" };

	public static void Patch()
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected O, but got Unknown
		try
		{
			Harmony harmony = Finder.Harmony;
			HarmonyMethod prefix = new HarmonyMethod(typeof(LabelSuppressor_Patch).GetMethod("LabelPrefix", BindingFlags.Static | BindingFlags.NonPublic));
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			Assembly[] array = assemblies;
			foreach (Assembly asm in array)
			{
				Type[] types;
				try
				{
					types = asm.GetTypes();
				}
				catch
				{
					continue;
				}
				Type[] array2 = types;
				foreach (Type t in array2)
				{
					MethodInfo[] methods;
					try
					{
						methods = t.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
					}
					catch
					{
						continue;
					}
					MethodInfo[] array3 = methods;
					foreach (MethodInfo m in array3)
					{
						if (!CandidateNames.Contains(m.Name))
						{
							continue;
						}
						ParameterInfo[] ps = m.GetParameters();
						if (ps.Any((ParameterInfo p) => p.ParameterType == typeof(Pawn) || typeof(Pawn).IsAssignableFrom(p.ParameterType)))
						{
							try
							{
								Log.Message("ISMA: Attempting to patch label method " + t.FullName + "." + m.Name);
								harmony.Patch((MethodBase)m, prefix, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
							}
							catch (Exception ex)
							{
								Log.Warning("ISMA: Failed to patch " + t.FullName + "." + m.Name + ": " + ex.Message);
							}
						}
					}
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Error("ISMA: LabelSuppressor_Patch.Patch failed: " + ex2);
		}
	}

	private static bool LabelPrefix(object __instance, object[] __args)
	{
		try
		{
			if (!Finder.Settings.FogOfWar_Enabled)
			{
				return true;
			}
			Pawn pawn = null;
			if (__instance is Pawn p)
			{
				pawn = p;
			}
			else if (__instance is Thing t && t is Pawn tp)
			{
				pawn = tp;
			}
			if (pawn == null && __args != null)
			{
				foreach (object a in __args)
				{
					if (a is Pawn ap)
					{
						pawn = ap;
						break;
					}
					if (a is Thing at && at is Pawn apt)
					{
						pawn = apt;
						break;
					}
					if (a is Vector3)
					{
					}
				}
			}
			if (pawn != null && pawn.Spawned && !pawn.Destroyed)
			{
				MapComponent_FogGrid grid = pawn.Map?.GetComp_Fast<MapComponent_FogGrid>();
				if (grid != null && grid.IsFogged(pawn.Position))
				{
					return false;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warning("ISMA: LabelSuppressor_Patch.LabelPrefix exception: " + ex);
		}
		return true;
	}
}
