using System;

namespace EchoSim.Shared;

public sealed class LeaderboardEntry
{
	public int Rank { get; set; }

	public string Character { get; set; } = string.Empty;

	public string World { get; set; } = string.Empty;

	public uint JobId { get; set; }

	public double Score { get; set; }

	public bool Verified { get; set; }

	public DateTime AchievedAt { get; set; }

	public double ActiveSeconds { get; set; }

	public bool IsYou { get; set; }
}
