namespace EchoSim.Sim.Engine;

public sealed class StatusState
{
	public double ExpiresAt;

	public int Stacks;

	public double DamageMulti = 1.0;

	public double CritBonus;

	public double DirectHitBonus;

	public StatusState Clone()
	{
		return new StatusState
		{
			ExpiresAt = ExpiresAt,
			Stacks = Stacks,
			DamageMulti = DamageMulti,
			CritBonus = CritBonus,
			DirectHitBonus = DirectHitBonus
		};
	}
}
