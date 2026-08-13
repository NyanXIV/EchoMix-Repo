using System;

namespace EchoSim.Shared;

public sealed class LeaderboardProfileEntry
{
	public string EncounterKey { get; set; } = string.Empty;

	public uint JobId { get; set; }

	public double Score { get; set; }

	public int Rank { get; set; }

	public int TotalEntries { get; set; }

	public bool Verified { get; set; }

	public DateTime AchievedAt { get; set; }

	public double ActiveSeconds { get; set; }
}
