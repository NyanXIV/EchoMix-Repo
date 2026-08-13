using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace EchoNav.Game;

public sealed record DynamicEventReadResult
{
	public required bool ContainerFound { get; init; }

	public ushort CurrentEventId { get; init; }

	public sbyte CurrentEventIndex { get; init; }

	public required IReadOnlyList<NavTarget> Targets { get; init; }

	public required IReadOnlyList<DynamicEventRaw> RawSlots { get; init; }

	public static DynamicEventReadResult NotFound { get; } = new DynamicEventReadResult
	{
		ContainerFound = false,
		Targets = Array.Empty<NavTarget>(),
		RawSlots = Array.Empty<DynamicEventRaw>()
	};

	[CompilerGenerated]
	[SetsRequiredMembers]
	private DynamicEventReadResult(DynamicEventReadResult original)
	{
		ContainerFound = original.ContainerFound;
		CurrentEventId = original.CurrentEventId;
		CurrentEventIndex = original.CurrentEventIndex;
		Targets = original.Targets;
		RawSlots = original.RawSlots;
	}
}
