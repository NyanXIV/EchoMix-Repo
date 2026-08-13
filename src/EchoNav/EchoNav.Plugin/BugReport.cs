using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace EchoNav;

public sealed record BugReport
{
	public string Plugin { get; init; } = "EchoNav";

	public string Name { get; init; } = string.Empty;

	public required string Description { get; init; }

	public string Version { get; init; } = string.Empty;

	public uint Territory { get; init; }

	public string MeshState { get; init; } = string.Empty;

	public string JourneyStage { get; init; } = string.Empty;

	public string MovementStatus { get; init; } = string.Empty;

	public bool UsingHook { get; init; }

	public bool UsingLiveCamera { get; init; }

	public bool Calibrated { get; init; }

	[CompilerGenerated]
	[SetsRequiredMembers]
	private BugReport(BugReport original)
	{
		Plugin = original.Plugin;
		Name = original.Name;
		Description = original.Description;
		Version = original.Version;
		Territory = original.Territory;
		MeshState = original.MeshState;
		JourneyStage = original.JourneyStage;
		MovementStatus = original.MovementStatus;
		UsingHook = original.UsingHook;
		UsingLiveCamera = original.UsingLiveCamera;
		Calibrated = original.Calibrated;
	}
}
