using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace EchoGlam.Game;

public sealed record BugReport
{
	public string Plugin { get; init; } = "EchoGlam";

	public string Name { get; init; } = string.Empty;

	public required string Description { get; init; }

	public string Version { get; init; } = string.Empty;

	public string Relay { get; init; } = string.Empty;

	public string Tab { get; init; } = string.Empty;

	public float Scale { get; init; }

	public bool AppearanceAvailable { get; init; }

	public int SlotsOverridden { get; init; }

	public int CatalogueSize { get; init; }

	[CompilerGenerated]
	[SetsRequiredMembers]
	private BugReport(BugReport original)
	{
		Plugin = original.Plugin;
		Name = original.Name;
		Description = original.Description;
		Version = original.Version;
		Relay = original.Relay;
		Tab = original.Tab;
		Scale = original.Scale;
		AppearanceAvailable = original.AppearanceAvailable;
		SlotsOverridden = original.SlotsOverridden;
		CatalogueSize = original.CatalogueSize;
	}
}
