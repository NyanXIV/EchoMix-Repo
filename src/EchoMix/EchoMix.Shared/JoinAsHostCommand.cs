namespace EchoMix.Shared;

public sealed class JoinAsHostCommand
{
	public string RoomCode { get; set; } = string.Empty;

	public string HostPassword { get; set; } = string.Empty;

	public string DjName { get; set; } = string.Empty;

	public string CharacterName { get; set; } = string.Empty;
}
