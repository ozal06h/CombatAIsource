using System.Collections.Generic;
using Verse;

namespace CombatAI;

public class PawnBodyModel
{
	private struct BodyPartInfo
	{
		public readonly BodyPartRecord part;

		public readonly float weightedCoverage;

		public List<BodyPartRecord> Parts => part.parts;

		public BodyPartInfo(BodyPartRecord part, float weightCoverage)
		{
			this.part = part;
			weightedCoverage = weightCoverage;
		}
	}

	private static readonly List<BodyPartInfo> _temp = new List<BodyPartInfo>();

	private static readonly List<BodyPartInfo> _majorParts = new List<BodyPartInfo>(32);

	public readonly BodyDef body;

	public readonly Dictionary<BodyPartGroupDef, float> coverageByPartGroup = new Dictionary<BodyPartGroupDef, float>(32);

	public PawnBodyModel(BodyDef body)
	{
		this.body = body;
		_temp.Clear();
		_majorParts.Clear();
		_temp.Add(new BodyPartInfo(body.corePart, 1f));
		_majorParts.Add(_temp[0]);
		while (_temp.Count > 0)
		{
			BodyPartInfo partInfo = _temp.Pop();
			List<BodyPartRecord> parts = partInfo.Parts;
			for (int i = 0; i < parts.Count; i++)
			{
				BodyPartRecord subPart = parts[i];
				if (subPart.depth != BodyPartDepth.Inside)
				{
					float weightedCoverage = partInfo.weightedCoverage * subPart.coverage;
					if ((double)weightedCoverage > 0.04)
					{
						BodyPartInfo subInfo = new BodyPartInfo(subPart, weightedCoverage);
						_temp.Add(subInfo);
						_majorParts.Add(subInfo);
					}
				}
			}
		}
		_temp.Clear();
		_majorParts.SortBy((BodyPartInfo m) => -1f * m.weightedCoverage);
		for (int i2 = 0; i2 < _majorParts.Count; i2++)
		{
			BodyPartInfo partInfo = _majorParts[i2];
			List<BodyPartGroupDef> groups = partInfo.part.groups;
			if (groups == null)
			{
				continue;
			}
			for (int j = 0; j < groups.Count; j++)
			{
				BodyPartGroupDef group = groups[j];
				if (!coverageByPartGroup.ContainsKey(group))
				{
					coverageByPartGroup[group] = partInfo.weightedCoverage * (float)((partInfo.part.height != BodyPartHeight.Top) ? 1 : 4);
				}
			}
		}
		_majorParts.Clear();
	}

	public float Coverage(BodyPartGroupDef groupDef)
	{
		if (coverageByPartGroup.TryGetValue(groupDef, out var coverage))
		{
			return coverage;
		}
		return 0f;
	}

	public void Release()
	{
		coverageByPartGroup.Clear();
		_temp.Clear();
		_majorParts.Clear();
	}
}
