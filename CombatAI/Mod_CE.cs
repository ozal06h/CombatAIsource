using System;
using System.Reflection;
using CombatAI.Compatibility;
using CombatAI.Patches;
using HarmonyLib;
using RimWorld;
using Verse;

namespace CombatAI;

[LoadIf("CETeam.CombatExtended")]
public class Mod_CE
{
	private static class Building_TurretGunCE_Patch
	{
		public static void SpawnSetup(Building_Turret __instance)
		{
			__instance.Map.GetComp_Fast<TurretTracker>().Register(__instance);
		}

		public static void DeSpawn(Building_Turret __instance)
		{
			__instance.Map.GetComp_Fast<TurretTracker>().DeRegister(__instance);
		}
	}

	private static class Verb_ShootCE_Targeting_Patch
	{
		public static bool Prefix(Verb __instance, ref bool __result, object[] __args)
		{
			if (Verb_Patch.ShouldBlockBySharedSightForVerb(__instance, __args))
			{
				__result = false;
				return false;
			}
			return true;
		}

		public static void Postfix(Verb __instance, bool __result)
		{
			if (__result && __instance?.caster != null)
			{
				LocalTargetInfo currentTarget = __instance.CurrentTarget;
				if (currentTarget.IsValid && currentTarget.Thing is Pawn targetPawn && __instance.caster.HostileTo(targetPawn))
				{
					targetPawn.AI()?.Notify_BeingTargeted(__instance.caster, __instance);
				}
			}
		}
	}

	[Unsaved(false)]
	private static readonly FlagArray turretsCE = new FlagArray(32767);

	public static bool active;

	public static JobDef ReloadWeapon;

	public static JobDef HunkerDown;

	[LoadNamed("CombatExtended.Verb_ShootCE:_isAiming", null)]
	public static FieldInfo Verb_ShootCE_isAiming;

	[LoadNamed("CombatExtended.Verb_ShootCE", null)]
	public static Type Verb_ShootCE;

	[LoadNamed("CombatExtended.ProjectilePropertiesCE", null)]
	public static Type ProjectilePropertiesCE;

	[LoadNamed("CombatExtended.ProjectilePropertiesCE:armorPenetrationSharp", null)]
	public static FieldInfo ProjectilePropertiesCE_ArmorPenetrationSharp;

	[LoadNamed("CombatExtended.ProjectilePropertiesCE:armorPenetrationBlunt", null)]
	public static FieldInfo ProjectilePropertiesCE_ArmorPenetrationBlunt;

	[LoadNamed("CombatExtended.ToolCE", null)]
	public static Type ToolCE;

	[LoadNamed("CombatExtended.ToolCE:armorPenetrationSharp", null)]
	public static FieldInfo ToolCE_ArmorPenetrationSharp;

	[LoadNamed("CombatExtended.ToolCE:armorPenetrationBlunt", null)]
	public static FieldInfo ToolCE_ArmorPenetrationBlunt;

	[LoadNamed("CombatExtended.Building_TurretGunCE", null)]
	public static Type Building_TurretGunCE;

	[LoadNamed("CombatExtended.Building_TurretGunCE:Active", LoadableType.Getter, null)]
	public static MethodInfo Building_TurretGunCE_Active;

	[LoadNamed("CombatExtended.Building_TurretGunCE:MannedByColonist", LoadableType.Getter, null)]
	public static MethodInfo Building_TurretGunCE_MannedByColonist;

	[LoadNamed("CombatExtended.Building_TurretGunCE:IsMannable", LoadableType.Getter, null)]
	public static MethodInfo Building_TurretGunCE_IsMannable;

	public static bool IsAimingCE(Verb verb)
	{
		if (Verb_ShootCE_isAiming != null && Verb_ShootCE.IsInstanceOfType(verb))
		{
			return (bool)Verb_ShootCE_isAiming.GetValue(verb);
		}
		return false;
	}

	public static bool IsTurretActiveCE(Building_Turret turret)
	{
		if (turret == null)
		{
			return false;
		}
		if (!turretsCE[turret.def.index])
		{
			return false;
		}
		bool manable = false;
		if (Building_TurretGunCE_IsMannable != null)
		{
			manable = (bool)Building_TurretGunCE_IsMannable.Invoke(turret, Array.Empty<object>());
		}
		if (manable)
		{
			if (Building_TurretGunCE_MannedByColonist != null)
			{
				return (bool)Building_TurretGunCE_MannedByColonist.Invoke(turret, Array.Empty<object>());
			}
			return false;
		}
		if (Building_TurretGunCE_Active != null)
		{
			return (bool)Building_TurretGunCE_Active.Invoke(turret, Array.Empty<object>());
		}
		return false;
	}

	public static float GetProjectileArmorPenetration(ProjectileProperties props)
	{
		if (props.GetType() != ProjectilePropertiesCE)
		{
			return ProjectilePropertiesCompat.GetArmorPenetration(props);
		}
		if (props.damageDef.armorCategory == DamageArmorCategoryDefOf.Sharp)
		{
			return (float)ProjectilePropertiesCE_ArmorPenetrationSharp.GetValue(props);
		}
		return (float)ProjectilePropertiesCE_ArmorPenetrationBlunt.GetValue(props);
	}

	[RunIf(true)]
	private static void OnActive()
	{
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Expected O, but got Unknown
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Expected O, but got Unknown
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Expected O, but got Unknown
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Expected O, but got Unknown
		Finder.Settings.LeanCE_Enabled = true;
		foreach (ThingDef def in DefDatabase<ThingDef>.AllDefs)
		{
			if (def.thingClass == Building_TurretGunCE)
			{
				turretsCE[def.index] = true;
			}
		}
		Finder.Harmony.Patch((MethodBase)AccessTools.Method(Building_TurretGunCE, "SpawnSetup", (Type[])null, (Type[])null), (HarmonyMethod)null, new HarmonyMethod(AccessTools.Method(typeof(Building_TurretGunCE_Patch), "SpawnSetup", (Type[])null, (Type[])null)), (HarmonyMethod)null, (HarmonyMethod)null);
		Finder.Harmony.Patch((MethodBase)AccessTools.Method(Building_TurretGunCE, "DeSpawn", (Type[])null, (Type[])null), new HarmonyMethod(AccessTools.Method(typeof(Building_TurretGunCE_Patch), "DeSpawn", (Type[])null, (Type[])null)), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
		MethodInfo mCETryStartCastOn = AccessTools.GetDeclaredMethods(Verb_ShootCE).FirstOrDefault((MethodInfo m) => m.Name == "TryStartCastOn" && m.ReturnType == typeof(bool));
		if (mCETryStartCastOn != null)
		{
			Finder.Harmony.Patch((MethodBase)mCETryStartCastOn, new HarmonyMethod(AccessTools.Method(typeof(Verb_ShootCE_Targeting_Patch), "Prefix", (Type[])null, (Type[])null)), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			Finder.Harmony.Patch((MethodBase)mCETryStartCastOn, (HarmonyMethod)null, new HarmonyMethod(AccessTools.Method(typeof(Verb_ShootCE_Targeting_Patch), "Postfix", (Type[])null, (Type[])null)), (HarmonyMethod)null, (HarmonyMethod)null);
			Log.Message("ISMA: Patched Verb_ShootCE:TryStartCastOn for targeting notifications.");
		}
	}

	[RunIf(false)]
	private static void OnInActive()
	{
		Finder.Settings.LeanCE_Enabled = false;
	}
}
