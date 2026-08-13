namespace EchoMix.Shared;

public sealed class JoinRoomMessage
{
	public string RoomCode { get; set; } = string.Empty;

	public string PasswordHash { get; set; } = string.Empty;

	public string CharacterName { get; set; } = string.Empty;
}
