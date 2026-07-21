using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using CombatAI.Compatibility;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace CombatAI;

public class CombatAI_DebugTooltipHelper : GameComponent
{
	private static readonly List<Pair<Func<Map, IntVec3, string>, KeyCode>> mapCallbacks;

	private static readonly List<Pair<Func<World, int, string>, KeyCode>> worldCallbacks;

	private static readonly Rect MouseRect;

	private readonly StringBuilder builder = new StringBuilder();

	static CombatAI_DebugTooltipHelper()
	{
		mapCallbacks = new List<Pair<Func<Map, IntVec3, string>, KeyCode>>();
		worldCallbacks = new List<Pair<Func<World, int, string>, KeyCode>>();
		MouseRect = new Rect(0f, 0f, 50f, 50f);
		IEnumerable<MethodInfo> functions = from methodInfo in typeof(CombatAI_DebugTooltipHelper).Assembly.GetTypes().SelectMany((Type t) => t.GetMethods(AccessTools.all))
			where methodInfo.HasAttribute<CombatAI_DebugTooltip>() && methodInfo.IsStatic
			select methodInfo;
		foreach (MethodInfo m in functions)
		{
			CombatAI_DebugTooltip attribute = m.TryGetAttribute<CombatAI_DebugTooltip>();
			if (attribute.tooltipType == CombatAI_DebugTooltipType.World)
			{
				ParameterInfo[] param = m.GetParameters();
				if (param[0].ParameterType != typeof(World) || param[1].ParameterType != typeof(int))
				{
					Log.Error("ISMA: Error processing debug tooltip " + m.GetType().Name + ":" + m.Name + " " + GeneralExtensions.FullDescription((MethodBase)m) + " need to have (World, int) as parameters, skipped");
				}
				else
				{
					worldCallbacks.Add(new Pair<Func<World, int, string>, KeyCode>((World world, int tile) => (string)m.Invoke(null, new object[2] { world, tile }), attribute.altKey));
				}
			}
			else
			{
				if (attribute.tooltipType != CombatAI_DebugTooltipType.Map)
				{
					continue;
				}
				ParameterInfo[] param2 = m.GetParameters();
				if (param2[0].ParameterType != typeof(Map) || param2[1].ParameterType != typeof(IntVec3))
				{
					Log.Error("ISMA: Error processing debug tooltip " + m.GetType().Name + ":" + m.Name + " " + GeneralExtensions.FullDescription((MethodBase)m) + " need to have (Map, IntVec3) as parameters, skipped");
				}
				else
				{
					mapCallbacks.Add(new Pair<Func<Map, IntVec3, string>, KeyCode>((Map map, IntVec3 cell) => (string)m.Invoke(null, new object[2] { map, cell }), attribute.altKey));
				}
			}
		}
	}

	public CombatAI_DebugTooltipHelper(Game game)
	{
	}

	public override void GameComponentOnGUI()
	{
		base.GameComponentOnGUI();
		if (!Finder.Settings.Debug || !InputCompat.AnyKey() || Find.CurrentMap == null || Current.ProgramState != ProgramState.Playing)
		{
			return;
		}
		Rect mouseRect = MouseRect;
		mouseRect.center = Event.current.mousePosition;
		Camera worldCamera = Find.WorldCamera;
		if (!worldCamera.gameObject.activeInHierarchy)
		{
			IntVec3 mouseCell = UI.MouseCell();
			if (mouseCell.InBounds(Find.CurrentMap))
			{
				TryMapTooltips(mouseRect, mouseCell);
			}
		}
		else
		{
			int tile = GenWorld.MouseTile();
			if (tile != -1)
			{
				TryWorldTooltips(mouseRect, tile);
			}
		}
	}

	private void TryMapTooltips(Rect mouseRect, IntVec3 mouseCell)
	{
		bool bracketShown = false;
		for (int i = 0; i < mapCallbacks.Count; i++)
		{
			Pair<Func<Map, IntVec3, string>, KeyCode> callback = mapCallbacks[i];
			if (InputCompat.GetKey((callback.Second == KeyCode.None) ? KeyCode.LeftShift : callback.Second))
			{
				string message = callback.First(Find.CurrentMap, mouseCell);
				if (!message.NullOrEmpty())
				{
					DoTipSignal(mouseRect, message, i);
				}
				if (!bracketShown)
				{
					GenUI.RenderMouseoverBracket();
					bracketShown = true;
				}
			}
		}
	}

	private void TryWorldTooltips(Rect mouseRect, int tile)
	{
		for (int i = 0; i < worldCallbacks.Count; i++)
		{
			Pair<Func<World, int, string>, KeyCode> callback = worldCallbacks[i];
			if (InputCompat.GetKey((callback.Second == KeyCode.None) ? KeyCode.LeftShift : callback.Second))
			{
				string message = callback.First(Find.World, tile);
				if (!message.NullOrEmpty())
				{
					DoTipSignal(mouseRect, message, i);
				}
			}
		}
	}

	private TipSignal DoTipSignal(Rect rect, string message, int id)
	{
		builder.Clear();
		builder.Append("<color=orange>DEBUG_CAI:</color>. ");
		builder.AppendLine(message);
		TipSignal tip = new TipSignal
		{
			text = builder.ToString(),
			uniqueId = id + 1037,
			priority = (TooltipPriority)3
		};
		TooltipHandler.TipRegion(rect, tip);
		return tip;
	}
}
