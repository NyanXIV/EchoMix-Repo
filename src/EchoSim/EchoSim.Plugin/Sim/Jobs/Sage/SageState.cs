using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Sage;

public sealed class SageState : SimState
{
	public double DotExpiresAt { get; set; }

	public override SimState Clone()
	{
		SageState copy = new SageState
		{
			DotExpiresAt = DotExpiresAt
		};
		CopyInto(copy);
		return copy;
	}
}
