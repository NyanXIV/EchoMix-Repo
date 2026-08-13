using System;

namespace EchoMix.Shared;

public sealed class JoinAcceptedMessage
{
	public string DjName { get; set; } = string.Empty;

	public string CharacterName { get; set; } = string.Empty;

	public bool IsProximityAudio { get; set; }

	public float ProximityRange { get; set; } = 30f;

	public int SampleRate { get; set; }

	public DateTime? RoomCreatedAtUtc { get; set; }
}
