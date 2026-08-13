using System.Numerics;

namespace EchoNav.Game;

public sealed record PotForecast
{
	public bool IsUp { get; init; }

	public long SecondsUntilNext { get; init; }

	public string NextSide { get; init; } = string.Empty;

	public Vector3? NextPosition { get; init; }

	public string Detail { get; init; } = string.Empty;

	public bool Known => SecondsUntilNext > 0;

	public static PotForecast Unknown { get; } = new PotForecast
	{
		Detail = "Waiting to see a pot. The cycle is worked out from the last one, so this fills in the first time one appears.\nA fresh instance's first pot is North, twenty minutes in."
	};
}
