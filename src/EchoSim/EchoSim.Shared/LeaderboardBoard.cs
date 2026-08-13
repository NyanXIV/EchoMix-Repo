using System.Collections.Generic;

namespace EchoSim.Shared;

public sealed class LeaderboardBoard
{
	public string EncounterKey { get; set; } = string.Empty;

	public uint JobId { get; set; }

	public List<LeaderboardEntry> Top { get; set; } = new List<LeaderboardEntry>();

	public LeaderboardEntry? You { get; set; }

	public int TotalEntries { get; set; }
}
