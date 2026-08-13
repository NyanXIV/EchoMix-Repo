using System.Collections.Generic;

namespace EchoSim.Shared;

public sealed class LogFightSummary
{
	public int Id { get; set; }

	public string Name { get; set; } = string.Empty;

	public string Difficulty { get; set; } = string.Empty;

	public bool Kill { get; set; }

	public double Duration { get; set; }

	public double StartTime { get; set; }

	public double? BossPercentage { get; set; }

	public List<LogPlayer> Players { get; set; } = new List<LogPlayer>();
}
