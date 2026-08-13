using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace EchoNav.Nav.Mesh;

public sealed record OffMeshConnection
{
	public required Vector3 From { get; init; }

	public required Vector3 To { get; init; }

	public float Radius { get; init; } = 2f;

	public bool Bidirectional { get; init; } = true;

	[CompilerGenerated]
	[SetsRequiredMembers]
	private OffMeshConnection(OffMeshConnection original)
	{
		From = original.From;
		To = original.To;
		Radius = original.Radius;
		Bidirectional = original.Bidirectional;
	}
}
