namespace EchoSim.Sim;

public sealed record RaidBuff(string Name, double DamageMulti = 1.0, double CritBonus = 0.0, double DirectHitBonus = 0.0, double Duration = 20.0, double Cooldown = 120.0, double FirstUse = 0.0);
