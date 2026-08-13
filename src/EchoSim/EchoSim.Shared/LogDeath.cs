namespace EchoSim.Shared;

public sealed class LogDeath
{
	public double Time { get; set; }

	public double ResumedAt { get; set; }

	public double ResurrectedAt { get; set; }

	public bool ByLimitBreak { get; set; }
}
