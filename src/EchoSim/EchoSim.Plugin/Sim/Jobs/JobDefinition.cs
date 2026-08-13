using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs;

public sealed record JobDefinition(uint ClassJobId, string Name, Func<IJobSim> CreateSim, Func<IReadOnlyList<double>, IRotation> CreateRotation, Func<StatPreset> ReferenceGear, (string Timing, string Action, string Why)[] PrePullSteps, IReadOnlyList<string> OpenerSteps)
{
	public double? TargetGcd { get; init; }
}
