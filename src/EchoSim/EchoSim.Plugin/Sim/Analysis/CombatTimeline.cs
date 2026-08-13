using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Analysis;

public sealed class CombatTimeline
{
	public required string JobName { get; init; }

	public required double Duration { get; init; }

	public required IReadOnlyList<TimelineCast> Casts { get; init; }

	public IReadOnlyList<DowntimeWindow> Downtime { get; init; } = Array.Empty<DowntimeWindow>();

	public IReadOnlyList<DeathWindow> Deaths { get; init; } = Array.Empty<DeathWindow>();

	public string Source { get; init; } = "simulation";

	public double TotalDamage => Casts.Sum((TimelineCast c) => c.Damage);

	public double UptimeSeconds => Duration - Downtime.Sum((DowntimeWindow d) => d.Duration);

	public bool IsDowntime(double time)
	{
		return Downtime.Any((DowntimeWindow d) => d.Contains(time));
	}

	public int PossibleUses(double recast)
	{
		if (!(recast <= 0.0))
		{
			return (int)Math.Floor(UptimeSeconds / recast) + 1;
		}
		return 0;
	}

	public int CastCount(string action)
	{
		return Casts.Count((TimelineCast c) => c.Action == action);
	}

	public int CastCount(ActionDef action)
	{
		return Casts.Count((TimelineCast c) => action.MatchesLoggedName(c.Action));
	}

	public IEnumerable<TimelineCast> Of(string action)
	{
		return Casts.Where((TimelineCast c) => c.Action == action);
	}
}
