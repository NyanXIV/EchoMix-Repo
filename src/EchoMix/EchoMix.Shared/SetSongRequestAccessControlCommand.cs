using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class SetSongRequestAccessControlCommand
{
	public SongRequestAccessMode Mode { get; set; }

	public List<string> Whitelist { get; set; } = new List<string>();

	public List<string> Blacklist { get; set; } = new List<string>();
}
