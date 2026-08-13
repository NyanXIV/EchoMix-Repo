namespace EchoMix.Plugin.Audio;

public readonly record struct AutoJoinDecision(AutoJoinDecisionKind Kind, string? RoomCode)
{
	public static readonly AutoJoinDecision None = new AutoJoinDecision(AutoJoinDecisionKind.None, null);

	public static readonly AutoJoinDecision Leave = new AutoJoinDecision(AutoJoinDecisionKind.Leave, null);

	public static AutoJoinDecision Join(string roomCode)
	{
		return new AutoJoinDecision(AutoJoinDecisionKind.Join, roomCode);
	}

	public static AutoJoinDecision SwitchTo(string roomCode)
	{
		return new AutoJoinDecision(AutoJoinDecisionKind.SwitchTo, roomCode);
	}
}
