using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;
using Verse;

namespace CombatAI;

public class PerformanceTracker : GameComponent
{
	private readonly Stopwatch stopwatch = new Stopwatch();

	private float performance = 1f;

	private bool tpsCriticallyLow;

	public float Performance
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			if (!Finder.Settings.PerformanceOpt_Enabled)
			{
				return 1f;
			}
			return performance;
		}
	}

	public bool TpsCriticallyLow
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			if (Finder.Settings.PerformanceOpt_Enabled)
			{
				return tpsCriticallyLow;
			}
			return false;
		}
	}

	public float AvgTickTimeMs
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get;
		private set; } = 0.016f;

	public float Tps
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Maths.Min(1f / AvgTickTimeMs, TargetTps);
		}
	}

	public float TpsDeficit
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Maths.Max(TargetTps - Tps, 0f);
		}
	}

	public float TargetTps
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Maths.Min(Find.TickManager.TickRateMultiplier * 60f, 900f);
		}
	}

	public PerformanceTracker(Game game)
	{
		Finder.Performance = this;
	}

	public override void GameComponentTick()
	{
		base.GameComponentTick();
		if (!stopwatch.IsRunning)
		{
			stopwatch.Start();
			return;
		}
		float deltaT = (float)stopwatch.ElapsedTicks / (float)Stopwatch.Frequency;
		stopwatch.Restart();
		if (deltaT > 0.5f)
		{
			stopwatch.Stop();
			return;
		}
		AvgTickTimeMs = (AvgTickTimeMs * 44f + deltaT) / 45f;
		performance = Mathf.Clamp01(((Tps < 55f) ? 0.5f : 1f) * (1f - TpsDeficit / (TargetTps + 1f)));
		tpsCriticallyLow = TpsDeficit > Find.TickManager.TickRateMultiplier * 5f;
	}

	public override void GameComponentOnGUI()
	{
		base.GameComponentOnGUI();
		if (Finder.Settings.Debug)
		{
			string lowMsg = (TpsCriticallyLow ? "<color=red>LOW</color>" : "NROMAL");
			Widgets.DrawBoxSolid(new Rect(Vector2.zero, new Vector2(100f, 5f)), Color.gray);
			Widgets.DrawBoxSolid(new Rect(Vector2.zero, new Vector2(100f * Performance, 5f)), TpsCriticallyLow ? Color.yellow : Color.blue);
			Widgets.Label(new Rect(Vector2.zero, new Vector2(200f, 25f)), $"{Tps}\t{TpsDeficit}\t{Math.Round(Performance, 2)}");
		}
	}
}
