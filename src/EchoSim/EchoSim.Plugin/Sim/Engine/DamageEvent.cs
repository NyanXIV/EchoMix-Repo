namespace EchoSim.Sim.Engine;

public readonly record struct DamageEvent(double Time, string Source, double Potency, double BuffMulti, double Damage, bool IsAutoAttack, bool AutoCrit = false, bool AutoDirectHit = false);
