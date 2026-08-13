using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Scholar;

public sealed class ScholarState : SimState
{
	public int Aetherflow { get; set; }

	public double DotExpiresAt { get; set; }

	public override SimState Clone()
	{
		ScholarState copy = new ScholarState
		{
			Aetherflow = Aetherflow,
			DotExpiresAt = DotExpiresAt
		};
		CopyInto(copy);
		return copy;
	}
}
