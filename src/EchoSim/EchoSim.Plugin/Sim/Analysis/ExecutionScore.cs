using System;

namespace EchoSim.Sim.Analysis;

public readonly record struct ExecutionScore(double Overall, double Rotation, double Uptime, double Coverage = 1.0)
{
	public bool HasValue => Overall >= 0.0;

	public double Displayed => Math.Min(Overall, 100.0);

	public bool IsRepresentative => Coverage >= 0.8;

	public string Weakness
	{
		get
		{
			if (!(Rotation < Uptime))
			{
				return "uptime";
			}
			return "rotation";
		}
	}

	public static readonly ExecutionScore None = new ExecutionScore(-1.0, -1.0, -1.0);
}
