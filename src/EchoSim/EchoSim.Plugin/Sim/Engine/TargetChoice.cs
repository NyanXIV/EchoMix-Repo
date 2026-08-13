using System.Collections.Generic;

namespace EchoSim.Sim.Engine;

public static class TargetChoice
{
	public static ActionDef Best(IJobSim job, SimState state, ActionDef single, ActionDef area)
	{
		if (!(Value(job, state, area) > Value(job, state, single)))
		{
			return single;
		}
		return area;
	}

	public static double Value(IJobSim job, SimState state, ActionDef action)
	{
		return action.WithoutMissedPositional(job.EffectivePotency(action, state), state.Targets, state.PositionalsLostFrom) * action.TargetMultiplier(state.Targets);
	}

	public static double CyclePotencyPerGcd(IReadOnlyDictionary<string, ActionDef> actions, int targets, params string[] cycle)
	{
		return CyclePotencyPerGcd(actions, targets, 3, cycle);
	}

	public static double CyclePotencyPerGcd(IReadOnlyDictionary<string, ActionDef> actions, int targets, int lostFrom, params string[] cycle)
	{
		if (cycle.Length == 0)
		{
			return 0.0;
		}
		double total = 0.0;
		string previous = null;
		foreach (string name in cycle)
		{
			if (actions.TryGetValue(name, out ActionDef action))
			{
				bool combos = action.ComboFrom != null && action.ComboFrom == previous;
				double potency = action.WithoutMissedPositional(combos ? action.ComboPotency : action.Potency, targets, lostFrom);
				total += potency * action.TargetMultiplier(targets);
				if (action.IsGcd && !action.PreservesCombo)
				{
					previous = action.Name;
				}
			}
		}
		return total / (double)cycle.Length;
	}
}
