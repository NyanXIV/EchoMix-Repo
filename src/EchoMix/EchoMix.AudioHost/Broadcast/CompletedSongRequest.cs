using System;

namespace EchoMix.AudioHost.Broadcast;

public sealed class CompletedSongRequest
{
	public Guid RequestId { get; init; }

	public Guid ListenerId { get; init; }

	public string RequesterName { get; init; } = string.Empty;

	public string FileName { get; init; } = string.Empty;

	public byte[] FileBytes { get; init; } = Array.Empty<byte>();

	public bool IsFromCoHost { get; init; }
}
