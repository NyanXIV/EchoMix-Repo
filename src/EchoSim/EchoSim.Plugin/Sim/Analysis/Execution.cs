using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Analysis;

public static class Execution
{
	public sealed class CeilingCurve
	{
		private readonly double[] times;

		private readonly double[] potency;

		private readonly double[] gcds;

		public double Duration { get; }

		public bool IsUsable
		{
			get
			{
				if (times.Length > 1)
				{
					return Duration > 0.0;
				}
				return false;
			}
		}

		private CeilingCurve(double[] times, double[] potency, double[] gcds, double duration)
		{
			this.times = times;
			this.potency = potency;
			this.gcds = gcds;
			Duration = duration;
		}

		public static CeilingCurve From(IJobSim job, SimResult reference)
		{
			List<double> times = new List<double>();
			List<double> runningPotency = new List<double>();
			List<double> runningGcds = new List<double>();
			double total = 0.0;
			double count = 0.0;
			string previousGcd = null;
			foreach (TimelineEntry entry in reference.Timeline.OrderBy((TimelineEntry t) => t.Time))
			{
				bool isGcd = entry.Kind != ActionKind.OffGcd;
				if (job.Actions.TryGetValue(entry.Action, out ActionDef action))
				{
					bool combos = action.ComboFrom != null && action.ComboFrom == previousGcd;
					total += (double)(combos ? action.ComboPotency : action.Potency);
					if (action.IsGcd && !action.PreservesCombo)
					{
						previousGcd = action.Name;
					}
				}
				else if (isGcd)
				{
					previousGcd = null;
				}
				if (isGcd)
				{
					count += 1.0;
				}
				times.Add(entry.Time);
				runningPotency.Add(total);
				runningGcds.Add(count);
			}
			return new CeilingCurve(times.ToArray(), runningPotency.ToArray(), runningGcds.ToArray(), reference.Duration);
		}

		public (double Potency, double Gcds) At(double elapsed)
		{
			if (!IsUsable || elapsed <= 0.0)
			{
				return (Potency: 0.0, Gcds: 0.0);
			}
			if (elapsed >= Duration)
			{
				double scale = elapsed / Duration;
				return (Potency: potency[^1] * scale, Gcds: gcds[^1] * scale);
			}
			int index = Array.BinarySearch(times, elapsed);
			if (index < 0)
			{
				index = ~index - 1;
			}
			if (index >= 0)
			{
				return (Potency: potency[index], Gcds: gcds[index]);
			}
			return (Potency: 0.0, Gcds: 0.0);
		}
	}

	public const int MinimumGcds = 1;

	public const double ReferenceDuration = 600.0;

	public static double SequencePotency(IJobSim job, IEnumerable<TimelineCast> casts)
	{
		return SequencePotency(job, casts.Select((TimelineCast c) => (Action: c.Action, IsGcd: c.IsGcd)));
	}

	public static double SequencePotency(IJobSim job, IEnumerable<(string Action, bool IsGcd)> casts)
	{
		double total = 0.0;
		string previousGcd = null;
		foreach (var (name, isGcd) in casts)
		{
			if (!job.Actions.TryGetValue(name, out ActionDef action))
			{
				if (isGcd)
				{
					previousGcd = null;
				}
				continue;
			}
			bool combos = action.ComboFrom != null && action.ComboFrom == previousGcd;
			total += (double)(combos ? action.ComboPotency : action.Potency);
			if (action.IsGcd && !action.PreservesCombo)
			{
				previousGcd = action.Name;
			}
		}
		return total;
	}

	public static ExecutionScore Score(IJobSim job, IReadOnlyList<TimelineCast> casts, double elapsed, CeilingCurve ceiling)
	{
		if (elapsed <= 0.0 || !ceiling.IsUsable || casts.Count == 0)
		{
			return ExecutionScore.None;
		}
		(double, double) expected = ceiling.At(elapsed);
		if (expected.Item2 <= 0.0 || expected.Item1 <= 0.0)
		{
			return ExecutionScore.None;
		}
		List<TimelineCast> source = casts.Where((TimelineCast c) => job.Actions.ContainsKey(c.Action)).ToList();
		double potency = SequencePotency(job, casts);
		int modelledGcds = source.Count((TimelineCast c) => c.IsGcd);
		int allGcds = casts.Count((TimelineCast c) => c.IsGcd);
		double coverage = ((allGcds > 0) ? ((double)modelledGcds / (double)allGcds) : 1.0);
		if (modelledGcds < 1 || allGcds == 0)
		{
			return ExecutionScore.None with
			{
				Coverage = coverage
			};
		}
		double rotation = potency / (double)modelledGcds / (expected.Item1 / expected.Item2);
		double uptime = (double)allGcds / expected.Item2;
		return new ExecutionScore(Math.Clamp(rotation * uptime * 100.0, 0.0, 999.0), Math.Clamp(rotation * 100.0, 0.0, 999.0), Math.Clamp(uptime * 100.0, 0.0, 999.0), coverage);
	}
}
