using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Optimizer;

public sealed class LookaheadRotation(Func<IRotation> rolloutPolicyFactory, IReadOnlyList<ActionDef> candidatePool, double horizon = 25.0) : IRotation
{
	private sealed class ForcedOpening(ActionDef first, IRotation continuation) : IRotation
	{
		private bool played;

		public string Name => "rollout";

		public void Reset(SimState state, PlayerStats stats)
		{
			continuation.Reset(state, stats);
		}

		public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
		{
			if (played)
			{
				return continuation.NextAction(state, job, stats);
			}
			played = true;
			return first;
		}
	}

	private const double MaxIdleTolerance = 1.0;

	public string Name => $"Lookahead search ({horizon:F0}s horizon)";

	public void Reset(SimState state, PlayerStats stats)
	{
		rolloutPolicyFactory().Reset(state, stats);
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		List<ActionDef> candidates = Candidates(state, job);
		if (candidates.Count == 0)
		{
			return null;
		}
		if (candidates.Count == 1)
		{
			return candidates[0];
		}
		ActionDef best = null;
		double bestScore = double.NegativeInfinity;
		foreach (ActionDef candidate in candidates)
		{
			SimState branch = state.Clone();
			ForcedOpening policy = new ForcedOpening(candidate, rolloutPolicyFactory());
			double score = Simulator.Rollout(job, policy, stats, branch, horizon);
			if (score > bestScore)
			{
				bestScore = score;
				best = candidate;
			}
		}
		return best;
	}

	private List<ActionDef> Candidates(SimState state, IJobSim job)
	{
		List<ActionDef> results = new List<ActionDef>();
		double reference = Math.Max(state.Time, state.NextGcdAt);
		foreach (ActionDef action in candidatePool)
		{
			if (job.CanUse(action, state) && !(Simulator.EarliestUsable(action, state) - reference > 1.0))
			{
				results.Add(action);
			}
		}
		return results;
	}
}
