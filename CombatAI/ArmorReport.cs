using RimWorld;
using UnityEngine;
using Verse;

namespace CombatAI;

public struct ArmorReport
{
	public Pawn pawn;

	public float bodyBlunt;

	public float bodySharp;

	public float apparelBlunt;

	public float apparelSharp;

	public float bodySize;

	public bool hasShieldBelt;

	public bool immortal;

	public int createdAt;

	public CompShield shield;

	public MetaCombatAttribute weaknessAttributes;

	public float Sharp => bodySharp + apparelSharp;

	public float Blunt => bodyBlunt + apparelBlunt;

	public float TankInt => Mathf.Lerp(0f, 1f, (bodyBlunt * 0.5f + bodySharp * 0.5f + apparelBlunt * 0.5f + apparelSharp * 0.5f) / 38f);

	public bool IsValid => createdAt != 0;

	public float GetArmor(DamageDef damage)
	{
		if (damage == null)
		{
			return 0f;
		}
		if (damage.armorCategory != DamageArmorCategoryDefOf.Sharp)
		{
			return Blunt;
		}
		return Sharp;
	}

	public float GetBodyArmor(DamageDef damage)
	{
		if (damage == null)
		{
			return 0f;
		}
		if (damage.armorCategory != DamageArmorCategoryDefOf.Sharp)
		{
			return bodyBlunt;
		}
		return bodySharp;
	}

	public float GetArmor(DamageArmorCategoryDef category)
	{
		if (category == null)
		{
			return 0f;
		}
		if (category != DamageArmorCategoryDefOf.Sharp)
		{
			return Blunt;
		}
		return Sharp;
	}
}
