using System.Collections.Generic;
using System.Linq;
using CombatAI.Compatibility;
using Verse;

namespace CombatAI;

public class RaidTargetCollectionDef : Def
{
	private string packageId;

	private List<string> targets = new List<string>();

	[Unsaved(false)]
	public List<ThingDef> targetDefs;

	public bool Initialized => targetDefs != null;

	public void PostPostLoad()
	{
		if (targets == null)
		{
			targets = new List<string>();
		}
		if (targetDefs == null)
		{
			targetDefs = new List<ThingDef>();
		}
		targetDefs.Clear();
		if (!packageId.NullOrEmpty())
		{
			packageId = packageId.ToLower();
			if (!LoadedModManager.RunningMods.Any((ModContentPack m) => ModContentPackCompat.GetPackageIdPlayerFacing(m).ToLower() == packageId || m.PackageId == packageId))
			{
				return;
			}
		}
		foreach (string defName in targets)
		{
			if (DefDatabaseCompat.TryGetByName<ThingDef>(defName, out var def))
			{
				targetDefs.Add(def);
				Log.Message($"ISMA: {def} added to raid targets.");
				continue;
			}
			Log.Warning("ISMA: " + defName + " part of " + packageId + " not found!");
		}
	}
}
