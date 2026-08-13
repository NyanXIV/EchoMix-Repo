using System;
using System.Collections.Generic;
using System.Numerics;
using EchoNav.Nav;

namespace EchoNav.Game;

public sealed record NavSnapshot
{
	public uint TerritoryType { get; init; }

	public PotForecast Pots { get; init; } = PotForecast.Unknown;

	public bool HasPlayer { get; init; }

	public Vector3 PlayerPosition { get; init; }

	public Vector3? BaseCamp { get; init; }

	public string BaseCampName { get; init; } = string.Empty;

	public bool ReturnAvailable { get; init; }

	public IReadOnlyList<NavTarget> Fates { get; init; } = Array.Empty<NavTarget>();

	public DynamicEventReadResult DynamicEvents { get; init; } = DynamicEventReadResult.NotFound;

	public NavMeshState MeshState { get; init; }

	public string MeshDetail { get; init; } = string.Empty;

	public IEnumerable<NavTarget> AllTargets
	{
		get
		{
			IReadOnlyList<NavTarget> targets = DynamicEvents.Targets;
			IReadOnlyList<NavTarget> fates = Fates;
			int num = 0;
			NavTarget[] array = new NavTarget[targets.Count + fates.Count];
			foreach (NavTarget item in targets)
			{
				array[num] = item;
				num++;
			}
			foreach (NavTarget item2 in fates)
			{
				array[num] = item2;
				num++;
			}
			return [.. array];
		}
	}

	public static NavSnapshot Empty { get; } = new NavSnapshot();
}
