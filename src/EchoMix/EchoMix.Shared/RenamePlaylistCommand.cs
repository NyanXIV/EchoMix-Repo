namespace EchoMix.Shared;

public sealed class RenamePlaylistCommand
{
	public string PlaylistName { get; set; } = string.Empty;

	public string NewName { get; set; } = string.Empty;
}
