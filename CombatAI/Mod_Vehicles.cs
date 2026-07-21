using System;
using System.Runtime.CompilerServices;
using Verse;

namespace CombatAI;

[LoadIf("SmashPhil.VehicleFramework")]
public class Mod_Vehicles
{
	public static bool active;

	[LoadNamed("Vehicles.VehiclePawn", null)]
	public static Type Vehicle;

	[RunIf(true)]
	private static void OnActive()
	{
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsVehicle(Pawn pawn)
	{
		if (active)
		{
			return Vehicle?.IsInstanceOfType(pawn) ?? false;
		}
		return false;
	}
}
