using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace EchoNav.Game;

public sealed record DynamicEventRaw
{
	public required int Slot { get; init; }

	public required ushort DynamicEventId { get; init; }

	public required string State { get; init; }

	public required byte EventType { get; init; }

	public required string Name { get; init; }

	public required Vector3 MarkerPosition { get; init; }

	public required uint MarkerIconId { get; init; }

	public required float MarkerRadius { get; init; }

	public required ushort MarkerTerritoryTypeId { get; init; }

	public required uint MarkerMapId { get; init; }

	public required uint SecondsLeft { get; init; }

	public required int StartTimestamp { get; init; }

	public required uint SecondsRegistrationTime { get; init; }

	public required uint SecondsWarmupTime { get; init; }

	public required uint SecondsDuration { get; init; }

	public required long StagingSecondsLeft { get; init; }

	public required byte Progress { get; init; }

	public required byte Participants { get; init; }

	public required byte MaxParticipants { get; init; }

	[CompilerGenerated]
	[SetsRequiredMembers]
	private DynamicEventRaw(DynamicEventRaw original)
	{
		Slot = original.Slot;
		DynamicEventId = original.DynamicEventId;
		State = original.State;
		EventType = original.EventType;
		Name = original.Name;
		MarkerPosition = original.MarkerPosition;
		MarkerIconId = original.MarkerIconId;
		MarkerRadius = original.MarkerRadius;
		MarkerTerritoryTypeId = original.MarkerTerritoryTypeId;
		MarkerMapId = original.MarkerMapId;
		SecondsLeft = original.SecondsLeft;
		StartTimestamp = original.StartTimestamp;
		SecondsRegistrationTime = original.SecondsRegistrationTime;
		SecondsWarmupTime = original.SecondsWarmupTime;
		SecondsDuration = original.SecondsDuration;
		StagingSecondsLeft = original.StagingSecondsLeft;
		Progress = original.Progress;
		Participants = original.Participants;
		MaxParticipants = original.MaxParticipants;
	}
}
