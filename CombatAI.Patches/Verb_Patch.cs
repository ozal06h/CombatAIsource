using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace CombatAI.Patches;

public class Verb_Patch
{
	[HarmonyPatch]
	private static class Verb_TryStartCast_Patch
	{
		public static IEnumerable<MethodBase> TargetMethods()
		{
			HashSet<MethodBase> methods = new HashSet<MethodBase>();
			foreach (Type t in typeof(Verb).AllSubclasses())
			{
				MethodInfo[] methods2 = t.GetMethods(AccessTools.all);
				foreach (MethodInfo method in methods2)
				{
					if ((!(method.DeclaringType != null) || method.DeclaringType.FullName == null || !method.DeclaringType.FullName.StartsWith("CombatExtended")) && method != null && !methods.Contains(method) && !method.IsStatic && method.ReturnType == typeof(bool) && (method.Name.Contains("TryStartCastOn") || method.Name.Contains("TryCastShot")) && !method.IsAbstract && MethodBaseExtensions.HasMethodBody((MethodBase)method) && method.DeclaringType == t)
					{
						Log.Message("ISMA: Patched verb type " + t.FullName + ":" + method.Name);
						methods.Add(method);
					}
				}
			}
			MethodInfo[] methods3 = typeof(Verb).GetMethods(AccessTools.all);
			foreach (MethodInfo method2 in methods3)
			{
				if (method2 != null && !methods.Contains(method2) && !method2.IsStatic && method2.ReturnType == typeof(bool) && (method2.Name.Contains("TryStartCastOn") || method2.Name.Contains("TryCastShot")) && !method2.IsAbstract && MethodBaseExtensions.HasMethodBody((MethodBase)method2) && method2.DeclaringType == typeof(Verb))
				{
					Log.Message("ISMA: Patched verb type " + typeof(Verb).FullName + ":" + method2.Name);
					methods.Add(method2);
				}
			}
			return methods;
		}

		public static bool Prefix(Verb __instance, ref bool __result, out bool __state, object[] __args)
		{
			if (__state = __instance != callerVerb)
			{
				callerVerb = __instance;
			}
			if (ShouldBlockBySharedSightForVerb(__instance, __args))
			{
				__result = false;
				return false;
			}
			return true;
		}

		public static void Postfix(Verb __instance, bool __result, bool __state)
		{
			if (!(__state && __result) || __instance.caster == null)
			{
				return;
			}
			LocalTargetInfo currentTarget = __instance.CurrentTarget;
			if (currentTarget.IsValid && currentTarget.Thing is Pawn targetPawn)
			{
				Thing caster = __instance.caster;
				if (caster != null && caster.HostileTo(targetPawn))
				{
					targetPawn.AI()?.Notify_BeingTargeted(__instance.caster, __instance);
				}
			}
		}
	}

	[HarmonyPatch]
	private static class Verb_TryCastNextBurstShot_Patch
	{
		private static MethodBase mFleckMakerStatic = AccessTools.Method(typeof(FleckMaker), "Static", new Type[4]
		{
			typeof(IntVec3),
			typeof(Map),
			typeof(FleckDef),
			typeof(float)
		}, (Type[])null);

		public static IEnumerable<MethodBase> TargetMethods()
		{
			HashSet<MethodBase> methods = new HashSet<MethodBase>();
			foreach (Type t in typeof(Verb).AllSubclasses())
			{
				MethodInfo[] methods2 = t.GetMethods(AccessTools.all);
				foreach (MethodInfo method in methods2)
				{
					if ((!(method.DeclaringType != null) || method.DeclaringType.FullName == null || !method.DeclaringType.FullName.StartsWith("CombatExtended")) && method != null && !methods.Contains(method) && !method.IsStatic && method.Name.Contains("TryCastNextBurstShot") && !method.IsAbstract && MethodBaseExtensions.HasMethodBody((MethodBase)method) && method.DeclaringType == t)
					{
						Log.Message("ISMA: TryCastNextBurstShot Patched verb type " + t.FullName + ":" + method.Name);
						methods.Add(method);
					}
				}
			}
			MethodInfo[] methods3 = typeof(Verb).GetMethods(AccessTools.all);
			foreach (MethodInfo method2 in methods3)
			{
				if (method2 != null && !methods.Contains(method2) && !method2.IsStatic && method2.Name.Contains("TryCastNextBurstShot") && !method2.IsAbstract && MethodBaseExtensions.HasMethodBody((MethodBase)method2) && method2.DeclaringType == typeof(Verb))
				{
					Log.Message("ISMA: TryCastNextBurstShot Patched verb type " + typeof(Verb).FullName + ":" + method2.Name);
					methods.Add(method2);
				}
			}
			return methods;
		}

		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> codes = instructions.ToList();
			bool finished = false;
			for (int i = 0; i < codes.Count; i++)
			{
				yield return codes[i];
				if (!finished && codes[i].opcode == OpCodes.Call && CodeInstructionExtensions.OperandIs(codes[i], (MemberInfo)mFleckMakerStatic))
				{
					finished = true;
					yield return new CodeInstruction(OpCodes.Ldarg_0, (object)null);
					yield return new CodeInstruction(OpCodes.Call, (object)AccessTools.Method(typeof(Verb_TryCastNextBurstShot_Patch), "OnShot", (Type[])null, (Type[])null));
				}
			}
		}

		public static void OnShot(Verb verb)
		{
			if (verb.verbProps.muzzleFlashScale > 0f)
			{
				verb.caster.Map?.GetComp_Fast<MapComponent_FogGrid>()?.RevealShotSpot(verb.caster.Position, verb.verbProps.muzzleFlashScale);
			}
		}
	}

	private static Verb callerVerb;

	internal static bool ShouldBlockBySharedSightForVerb(Verb verb, object[] args)
	{
		if (!Finder.Settings.FogOfWar_Enabled || !Finder.Settings.NewSightSystem_Enabled)
		{
			return false;
		}
		if (verb?.caster == null || verb.verbProps == null || verb.verbProps.IsMeleeAttack)
		{
			return false;
		}
		Map map = verb.caster.Map;
		if (map == null || !TryGetTargetCell(verb, args, out var targetCell) || !targetCell.IsValid || !targetCell.InBounds(map))
		{
			return false;
		}
		if (verb.caster is Pawn pawn)
		{
			if (!pawn.TryGetSightReader(out var reader) || reader == null)
			{
				return false;
			}
			return reader.GetDynamicFriendlyFlags(targetCell) == 0;
		}
		Faction faction = verb.caster.Faction;
		if (faction == null)
		{
			return false;
		}
		SightTracker tracker = map.GetComp_Fast<SightTracker>();
		if (tracker != null && tracker.TryGetReader(faction, out var factionReader) && factionReader != null)
		{
			return factionReader.GetDynamicFriendlyFlags(targetCell) == 0;
		}
		return false;
	}

	private static bool TryGetTargetCell(Verb verb, object[] args, out IntVec3 cell)
	{
		if (args != null)
		{
			for (int i = 0; i < args.Length; i++)
			{
				if (TryConvertToCell(args[i], out cell))
				{
					return true;
				}
			}
		}
		if (verb != null && TryConvertToCell(verb.CurrentTarget, out cell))
		{
			return true;
		}
		cell = IntVec3.Invalid;
		return false;
	}

	private static bool TryConvertToCell(object obj, out IntVec3 cell)
	{
		if (obj != null)
		{
			if (!(obj is IntVec3 ıntVec))
			{
				if (!(obj is Thing thing))
				{
					if (!(obj is LocalTargetInfo localTargetInfo))
					{
						if (obj is TargetInfo targetInfo)
						{
							TargetInfo ti = targetInfo;
							if (ti.IsValid)
							{
								cell = ti.Cell;
								return cell.IsValid;
							}
						}
					}
					else
					{
						LocalTargetInfo lti = localTargetInfo;
						if (lti.IsValid)
						{
							if (lti.HasThing && lti.Thing != null && lti.Thing.Spawned)
							{
								cell = lti.Thing.Position;
								return true;
							}
							cell = lti.Cell;
							return cell.IsValid;
						}
					}
				}
				else
				{
					Thing t = thing;
					if (t.Spawned)
					{
						cell = t.Position;
						return true;
					}
				}
				cell = IntVec3.Invalid;
				return false;
			}
			IntVec3 c = ıntVec;
			cell = c;
			return true;
		}
		cell = IntVec3.Invalid;
		return false;
	}
}
