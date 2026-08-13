namespace EchoMix.Shared;

public sealed class ConnectToRemoteCommand
{
	public string RoomCode { get; set; } = string.Empty;

	public string Password { get; set; } = string.Empty;

	public string CharacterName { get; set; } = string.Empty;
}
