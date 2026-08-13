using System;

namespace EchoMix.Shared;

public sealed class SongRequestDeclinedMessage
{
	public Guid RequestId { get; set; }

	public Guid ListenerId { get; set; }

	public string? Reason { get; set; }

	public bool IsFromCoHost { get; set; }
}
