namespace EchoSim.Sim.Engine;

public readonly record struct TimelineEntry(double Time, string Action, ActionKind Kind, double Damage, double GcdDelaySeconds);
