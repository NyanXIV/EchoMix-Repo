namespace EchoSim.Shared;

public sealed class LeaderboardSubmitResult
{
	public bool Accepted { get; set; }

	public string Reason { get; set; } = string.Empty;

	public double Score { get; set; }

	public int Rank { get; set; }

	public int TotalEntries { get; set; }
}
