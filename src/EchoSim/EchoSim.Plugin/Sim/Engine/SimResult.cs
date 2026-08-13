using System;
using System.Collections.Generic;
using System.Linq;

namespace EchoSim.Sim.Engine;

public sealed class SimResult
{
	public required string JobName { get; init; }

	public required double Duration { get; init; }

	public required PlayerStats Stats { get; init; }

	public List<DamageEvent> Damage { get; } = new List<DamageEvent>();

	public List<TimelineEntry> Timeline { get; } = new List<TimelineEntry>();

	public List<string> Warnings { get; } = new List<string>();

	public SimState? FinalState { get; set; }

	public double TotalDamage => Damage.Sum((DamageEvent d) => d.Damage);

	public double Dps
	{
		get
		{
			if (!(Duration > 0.0))
			{
				return 0.0;
			}
			return TotalDamage / Duration;
		}
	}

	public double TotalGcdDelay => Timeline.Sum((TimelineEntry t) => t.GcdDelaySeconds);

	public double GcdTimeConsumed { get; set; }

	public double GcdUptime
	{
		get
		{
			if (!(Duration > 0.0))
			{
				return 0.0;
			}
			return Math.Min(1.0, GcdTimeConsumed / Duration);
		}
	}

	public int GcdCount => Timeline.Count(delegate(TimelineEntry t)
	{
		ActionKind kind = t.Kind;
		return (kind == ActionKind.Gcd || kind == ActionKind.Ninjutsu) ? true : false;
	});

	public List<SkillBreakdown> Breakdown()
	{
		double total = TotalDamage;
		Dictionary<string, SkillBreakdown> byName = new Dictionary<string, SkillBreakdown>();
		foreach (DamageEvent d in Damage)
		{
			if (!byName.TryGetValue(d.Source, out var entry))
			{
				string source = d.Source;
				SkillBreakdown obj = new SkillBreakdown
				{
					Name = d.Source
				};
				entry = obj;
				byName[source] = obj;
			}
			entry.Casts++;
			entry.TotalDamage += d.Damage;
			entry.TotalPotency += d.Potency;
		}
		foreach (SkillBreakdown entry2 in byName.Values)
		{
			entry2.DamageShare = ((total > 0.0) ? (entry2.TotalDamage / total) : 0.0);
		}
		return byName.Values.OrderByDescending((SkillBreakdown e) => e.TotalDamage).ToList();
	}

	public float[] DpsBuckets(double bucketSeconds = 10.0)
	{
		int count = Math.Max(1, (int)Math.Ceiling(Duration / bucketSeconds));
		double[] buckets = new double[count];
		foreach (DamageEvent d in Damage)
		{
			int index = (int)(d.Time / bucketSeconds);
			if (index >= 0 && index < count)
			{
				buckets[index] += d.Damage;
			}
		}
		float[] result = new float[count];
		for (int i = 0; i < count; i++)
		{
			double width = Math.Min(bucketSeconds, Duration - (double)i * bucketSeconds);
			result[i] = ((width > 0.0) ? ((float)(buckets[i] / width)) : 0f);
		}
		return result;
	}
}
