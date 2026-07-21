using Prepatcher;
using Verse;

namespace CombatAI;

public static class ITRegionGridPrepatchedHelper
{
	[PrepatcherField]
	[ValueInitializer("InitRegionFields")]
	public static extern ref ITRegionGridPrepatched.IRegionFields CombatAI_RegionFields(Region region);

	public static ITRegionGridPrepatched.IRegionFields InitRegionFields(Region region)
	{
		ITRegionGridPrepatched.IRegionFields fields = new ITRegionGridPrepatched.IRegionFields();
		fields.fields = new ITRegionGridPrepatched.IFieldInfo[8];
		return fields;
	}
}
