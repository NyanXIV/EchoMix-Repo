using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class PlaylistDto
{
	public string Name { get; set; } = string.Empty;

	public List<TrackDto> Tracks { get; set; } = new List<TrackDto>();
}
