using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace CombatAI.Comps;

public class ThingComp_CCTVTop : ThingComp_Sighter
{
	public CCTVTopAnimator animator;

	private bool cachedActive;

	public float CurRotation => animator.CurRotation - parent.Rotation.AsAngle;

	public float BaseWidth => Props.baseWidth;

	public Vector3 LookDirection => Vector3Utility.FromAngleFlat(CurRotation + 90f);

	public new CompProperties_CCTVTop Props => props as CompProperties_CCTVTop;

	public override void CompTick()
	{
		base.CompTick();
		if (parent.IsHashIntervalTick(240))
		{
			cachedActive = base.Active;
		}
		if (cachedActive)
		{
			animator.Tick();
		}
	}

	public override void PostPostMake()
	{
		base.PostPostMake();
		if (animator == null)
		{
			animator = (CCTVTopAnimator)Activator.CreateInstance((props as CompProperties_CCTVTop).animator, this);
		}
	}

	public override void PostSpawnSetup(bool respawningAfterLoad)
	{
		base.PostSpawnSetup(respawningAfterLoad);
		parent.Map.GetComp_Fast<WallCCTVTracker>().Register(this);
	}

	public override void PostDraw()
	{
		base.PostDraw();
		CompProperties_CCTVTop props = Props;
		float rot = CurRotation;
		Vector3 position = props.graphicData.drawOffset.RotatedBy(rot);
		Matrix4x4 matrix = default(Matrix4x4);
		matrix.SetTRS(parent.DrawPos + Altitudes.AltIncVect + position, rot.ToQuat(), new Vector3(props.graphicData.drawSize.x, 1f, props.graphicData.drawSize.y));
		Graphics.DrawMesh(MeshPool.plane10, matrix, props.turretTopMat, 0);
	}

	public override void PostExposeData()
	{
		base.PostExposeData();
		Scribe_Deep.Look(ref animator, "animator", this);
		if (animator == null)
		{
			animator = (CCTVTopAnimator)Activator.CreateInstance((props as CompProperties_CCTVTop).animator, this);
		}
	}

	public override IEnumerable<Gizmo> CompGetGizmosExtra()
	{
		return animator?.GetGizmos();
	}
}
