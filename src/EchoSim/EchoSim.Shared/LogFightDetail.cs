using System.Collections.Generic;

namespace EchoSim.Shared;

public sealed class LogFightDetail
{
	public string ReportCode { get; set; } = string.Empty;

	public int FightId { get; set; }

	public string FightName { get; set; } = string.Empty;

	public string PlayerName { get; set; } = string.Empty;

	public string Job { get; set; } = string.Empty;

	public double Duration { get; set; }

	public double TotalDamage { get; set; }

	public List<LogCast> Casts { get; set; } = new List<LogCast>();

	public List<LogDowntime> Downtime { get; set; } = new List<LogDowntime>();

	public List<LogDeath> Deaths { get; set; } = new List<LogDeath>();

	public bool DowntimeIsEstimated { get; set; } = true;

	public double? ParsePercent { get; set; }

	public double? RankedDps { get; set; }
}
