using System;
using System.Collections.Generic;

namespace EchoSim.Sim.Validation;

public sealed record GearSetup(string JobName, IReadOnlyList<GearSlotSetup> Slots)
{
	public bool StatsFromCharacterSheet { get; init; }

	public IReadOnlyList<SubStat> UselessStats { get; init; } = Array.Empty<SubStat>();

	public IReadOnlyList<SubStat> UnavailableStats { get; init; } = Array.Empty<SubStat>();

	public IReadOnlyList<SubStat> AvoidedStats { get; init; } = Array.Empty<SubStat>();

	public string SpeedStatLabel { get; init; } = "SkS";
}
