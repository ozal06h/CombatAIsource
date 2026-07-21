using System;
using UnityEngine;

namespace CombatAI;

[AttributeUsage(AttributeTargets.Method)]
public class CombatAI_DebugTooltip : Attribute
{
	public readonly KeyCode altKey;

	public readonly CombatAI_DebugTooltipType tooltipType;

	public CombatAI_DebugTooltip(CombatAI_DebugTooltipType tooltipType, KeyCode altKey = KeyCode.None)
	{
		this.tooltipType = tooltipType;
		this.altKey = altKey;
	}
}
