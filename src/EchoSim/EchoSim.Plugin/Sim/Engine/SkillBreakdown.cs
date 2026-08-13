namespace EchoSim.Sim.Engine;

public sealed class SkillBreakdown
{
	public required string Name { get; init; }

	public int Casts { get; set; }

	public double TotalDamage { get; set; }

	public double TotalPotency { get; set; }

	public double DamageShare { get; set; }
}
