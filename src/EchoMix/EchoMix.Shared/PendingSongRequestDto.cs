using System;

namespace EchoMix.Shared;

public sealed class PendingSongRequestDto
{
	public Guid RequestId { get; set; }

	public string RequesterName { get; set; } = string.Empty;

	public string FileName { get; set; } = string.Empty;

	public double DurationSeconds { get; set; }

	public DateTime ReceivedAtUtc { get; set; }

	public bool IsFromCoHost { get; set; }
}
