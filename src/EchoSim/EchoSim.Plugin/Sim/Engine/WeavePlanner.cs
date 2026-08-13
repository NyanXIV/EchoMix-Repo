using System;

namespace EchoSim.Sim.Engine;

public static class WeavePlanner
{
	public static double ClipBudget(SimState state, PlayerStats stats)
	{
		return ((state.CurrentGcdLength > 0.0) ? state.CurrentGcdLength : stats.Gcd) / 3.0;
	}

	public static bool CanWeave(SimState state, PlayerStats stats, double animationLock = 0.6)
	{
		double earliest = Math.Max(state.Time, state.AnimationLockUntil);
		if (earliest >= state.NextGcdAt - 1E-09)
		{
			return false;
		}
		return Math.Max(0.0, earliest + animationLock - state.NextGcdAt) <= ClipBudget(state, stats) + 1E-09;
	}

	public static bool FitsWithoutClipping(SimState state, double animationLock = 0.6)
	{
		double earliest = Math.Max(state.Time, state.AnimationLockUntil);
		if (earliest < state.NextGcdAt - 1E-09)
		{
			return earliest + animationLock <= state.NextGcdAt + 1E-09;
		}
		return false;
	}
}
