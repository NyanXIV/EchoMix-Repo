using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.WhiteMage;

public sealed class WhiteMageState : SimState
{
	public int Lilies { get; set; }

	public int BloodLily { get; set; }

	public double NextLilyAt { get; set; } = 20.0;

	public double DotExpiresAt { get; set; }

	public bool BloodLilyReady => BloodLily >= 3;

	public void AdvanceResources(double time)
	{
		while (NextLilyAt <= time + 1E-09)
		{
			if (Lilies >= 3)
			{
				Count("lily.overcapped");
			}
			else
			{
				Lilies++;
			}
			NextLilyAt += 20.0;
		}
	}

	public override SimState Clone()
	{
		WhiteMageState copy = new WhiteMageState
		{
			Lilies = Lilies,
			BloodLily = BloodLily,
			NextLilyAt = NextLilyAt,
			DotExpiresAt = DotExpiresAt
		};
		CopyInto(copy);
		return copy;
	}
}
