using System;
using System.Collections.Generic;

namespace EchoSim.Shared;

public sealed class LeaderboardSubmission
{
	public string Character { get; set; } = string.Empty;

	public string World { get; set; } = string.Empty;

	public string Region { get; set; } = string.Empty;

	public uint JobId { get; set; }

	public string EncounterKey { get; set; } = string.Empty;

	public double ActiveSeconds { get; set; }

	public double Duration { get; set; }

	public List<LeaderboardCast> Casts { get; set; } = new List<LeaderboardCast>();

	public List<LeaderboardDowntime> Downtime { get; set; } = new List<LeaderboardDowntime>();

	public string OwnerKey { get; set; } = string.Empty;

	public string PluginVersion { get; set; } = string.Empty;

	public DateTime KilledAt { get; set; }

	public string? ReportCode { get; set; }

	public int? FightId { get; set; }
}
