using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace EchoNav.Nav;

public sealed record TravelPlan
{
	public required IReadOnlyList<Vector3> Route { get; init; }

	public required float Cost { get; init; }

	public KnownAetheryte? FromShard { get; init; }

	public KnownAetheryte? ToShard { get; init; }

	public Vector3 FinalDestination { get; init; }

	public bool UsesReturn { get; init; }

	public bool UsesTeleport => ToShard != null;

	[CompilerGenerated]
	[SetsRequiredMembers]
	private TravelPlan(TravelPlan original)
	{
		Route = original.Route;
		Cost = original.Cost;
		FromShard = original.FromShard;
		ToShard = original.ToShard;
		FinalDestination = original.FinalDestination;
		UsesReturn = original.UsesReturn;
	}
}
