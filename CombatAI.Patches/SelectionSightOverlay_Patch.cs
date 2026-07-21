using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace CombatAI.Patches;

[HarmonyPatch]
public static class SelectionSightOverlay_Patch
{
	[HarmonyPatch(typeof(GizmoGridDrawer), "DrawGizmoGridFor")]
	private static class GizmoGridDrawer_DrawGizmoGridFor_Patch
	{
		public static void Postfix(Gizmo mouseoverGizmo)
		{
			hoveredWeaponOwnerThingId = -1;
			if (!(mouseoverGizmo is Command_VerbTarget { verb: not null } command))
			{
				return;
			}
			Thing owner = command.verb.caster;
			if (owner == null || owner == null)
			{
				return;
			}
			if (owner is Pawn pawn)
			{
				if (pawn.TryGetAttackVerb() == null)
				{
					return;
				}
			}
			else if (!(owner is Building_TurretGun))
			{
				return;
			}
			hoveredWeaponOwnerThingId = owner.thingIDNumber;
		}
	}

	[HarmonyPatch(typeof(Pawn), "DrawExtraSelectionOverlays")]
	private static class Pawn_DrawExtraSelectionOverlays_Patch
	{
		public static void Postfix(Pawn __instance)
		{
			if (CanDrawSightRing(__instance))
			{
				float sightRange = SightUtility.GetSightRadius(__instance).sight;
				if (sightRange > 0.1f)
				{
					GenDraw.DrawRadiusRing(__instance.Position, sightRange, SightRingColor);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Building_TurretGun), "DrawExtraSelectionOverlays")]
	private static class Building_TurretGun_DrawExtraSelectionOverlays_Patch
	{
		public static void Postfix(Building_TurretGun __instance)
		{
			if (CanDrawSightRing(__instance))
			{
				float sightRange = SightUtility.GetSightRadius(__instance).sight;
				if (sightRange > 0.1f)
				{
					GenDraw.DrawRadiusRing(__instance.Position, sightRange, SightRingColor);
				}
			}
		}
	}

	private static readonly Color SightRingColor = new Color(0.2f, 0.95f, 0.2f, 1f);

	private static int hoveredWeaponOwnerThingId = -1;

	private static bool CanDrawSightRing(Thing thing)
	{
		if (!Finder.Settings.FogOfWar_Enabled || !Finder.Settings.NewSightSystem_Enabled || !Finder.Settings.NewSightSystem_ShowSightRing)
		{
			return false;
		}
		if (thing != null && thing.Spawned && thing.Map != null)
		{
			return thing.thingIDNumber == hoveredWeaponOwnerThingId;
		}
		return false;
	}
}
