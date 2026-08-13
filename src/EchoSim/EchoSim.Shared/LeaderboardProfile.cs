using System.Collections.Generic;

namespace EchoSim.Shared;

public sealed class LeaderboardProfile
{
	public string Character { get; set; } = string.Empty;

	public string World { get; set; } = string.Empty;

	public int Season { get; set; } = 1;

	public List<LeaderboardProfileEntry> Entries { get; set; } = new List<LeaderboardProfileEntry>();

	public bool IsYou { get; set; }
}
