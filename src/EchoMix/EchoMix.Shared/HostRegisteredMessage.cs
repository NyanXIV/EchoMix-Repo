using System;

namespace EchoMix.Shared;

public sealed class HostRegisteredMessage
{
	public bool Accepted { get; set; }

	public string RoomCode { get; set; } = string.Empty;

	public string? RejectReason { get; set; }

	public Guid HostId { get; set; }

	public bool IsLead { get; set; }

	public DateTime? RoomCreatedAtUtc { get; set; }
}
