using System.Reflection;

namespace CombatAI;

[LoadIf("Murmur.OOCMoveSpeedBoost")]
public class Mod_MoveSpeed
{
	public static bool active;

	[LoadNamed("MURSpeedMod.S:mult", null)]
	public static FieldInfo S;

	[LoadNamed("MURSpeedMod.SpeedModSettings:boostToggle", null)]
	public static FieldInfo boostToggle;

	public static float Mult => 1f;

	[RunIf(true)]
	private static void OnActive()
	{
		active = boostToggle != null && S != null;
	}
}
