using System;

namespace EchoSim.Sim.Analysis;

public readonly record struct DeathWindow(double Time, double ResumedAt, double ResurrectedAt = 0.0, bool ByLimitBreak = false)
{
	public double Duration => Math.Max(0.0, ResumedAt - Time);

	public double PenaltyStartsAt
	{
		get
		{
			if (!(ResurrectedAt > 0.0))
			{
				return ResumedAt;
			}
			return ResurrectedAt;
		}
	}
}
