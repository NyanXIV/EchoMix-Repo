using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class PlaylistsSnapshotMessage
{
	public List<PlaylistDto> Playlists { get; set; } = new List<PlaylistDto>();
}
