using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace EchoNav.Game;

public sealed record NavTarget
{
	public required NavTargetKind Kind { get; init; }

	public required uint Id { get; init; }

	public required string Name { get; init; }

	public required string TypeLabel { get; init; }

	public bool IsForkedTower { get; init; }

	public bool IsDormant { get; init; }

	public required Vector3 Position { get; init; }

	public float Radius { get; init; }

	public byte Progress { get; init; }

	public long SecondsRemaining { get; init; }

	public long StartedAtEpoch { get; init; }

	public bool IsStaging { get; init; }

	public required string StateLabel { get; init; }

	public bool IsEngageable { get; init; }

	public uint MapIconId { get; init; }

	public byte Level { get; init; }

	public int Participants { get; init; }

	public int MaxParticipants { get; init; }

	public string Key => $"{Kind}:{Id}";

	[CompilerGenerated]
	[SetsRequiredMembers]
	private NavTarget(NavTarget original)
	{
		Kind = original.Kind;
		Id = original.Id;
		Name = original.Name;
		TypeLabel = original.TypeLabel;
		IsForkedTower = original.IsForkedTower;
		IsDormant = original.IsDormant;
		Position = original.Position;
		Radius = original.Radius;
		Progress = original.Progress;
		SecondsRemaining = original.SecondsRemaining;
		StartedAtEpoch = original.StartedAtEpoch;
		IsStaging = original.IsStaging;
		StateLabel = original.StateLabel;
		IsEngageable = original.IsEngageable;
		MapIconId = original.MapIconId;
		Level = original.Level;
		Participants = original.Participants;
		MaxParticipants = original.MaxParticipants;
	}
}
