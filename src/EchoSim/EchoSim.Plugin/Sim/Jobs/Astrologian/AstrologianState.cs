using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Astrologian;

public sealed class AstrologianState : SimState
{
	public double DotExpiresAt { get; set; }

	public bool NextDrawIsAstral { get; set; } = true;

	public bool LordReady { get; set; }

	public double GiantDominanceAt { get; set; } = double.MaxValue;

	public double StarExpiresAt { get; set; } = double.MaxValue;

	public override SimState Clone()
	{
		AstrologianState copy = new AstrologianState
		{
			DotExpiresAt = DotExpiresAt,
			NextDrawIsAstral = NextDrawIsAstral,
			LordReady = LordReady,
			GiantDominanceAt = GiantDominanceAt,
			StarExpiresAt = StarExpiresAt
		};
		CopyInto(copy);
		return copy;
	}
}
