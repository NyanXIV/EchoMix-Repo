namespace EchoSim.Shared;

public readonly record struct DamageHit(double Time, long TargetId, double Amount);
