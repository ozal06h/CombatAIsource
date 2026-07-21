using System;
using UnityEngine;
using Verse;

namespace CombatAI.Comps;

public class CompProperties_CCTVTop : CompProperties_Sighter
{
	public Type animator;

	[Unsaved(false)]
	public float baseWidth;

	public float fieldOfView;

	public GraphicData graphicData;

	[Unsaved(false)]
	public Material turretTopMat;

	public bool wallMounted;

	public CompProperties_CCTVTop()
	{
		compClass = typeof(ThingComp_CCTVTop);
	}

	public override void ResolveReferences(ThingDef parentDef)
	{
		base.ResolveReferences(parentDef);
		baseWidth = Mathf.Sin(0.5f * fieldOfView * MathF.PI / 180f) * (float)radius * 2f;
		LongEventHandler.ExecuteWhenFinished(delegate
		{
			turretTopMat = MaterialPool.MatFrom(graphicData.texPath);
		});
	}
}
