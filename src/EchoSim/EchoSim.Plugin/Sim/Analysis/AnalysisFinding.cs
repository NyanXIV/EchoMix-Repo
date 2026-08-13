namespace EchoSim.Sim.Analysis;

public sealed record AnalysisFinding(string Title, string Explanation, double PotencyLost, double? Time = null, int UsesMissed = 0)
{
	public bool IsPriced => PotencyLost > 0.0;

	public double DpsCost(double damagePerPotency, double duration)
	{
		if (!(duration <= 0.0))
		{
			return PotencyLost * damagePerPotency / duration;
		}
		return 0.0;
	}
}
