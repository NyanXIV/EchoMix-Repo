using System;
using System.Collections.Generic;
using System.Numerics;

namespace EchoNav.Game;

public sealed class PotTracker(Configuration configuration)
{
	public const string North = "North";

	public const string South = "South";

	private static readonly Dictionary<string, string> PotFates = new Dictionary<string, string>
	{
		["Daylight Pottery"] = "North",
		["In a Pot of Bother"] = "South"
	};

	private const long CycleSeconds = 1800L;

	public PotForecast Forecast { get; private set; } = PotForecast.Unknown;

	public void Observe(IReadOnlyList<NavTarget> fates, PotInstance instance)
	{
		long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		NavTarget pot = null;
		string side = string.Empty;
		foreach (NavTarget fate in fates)
		{
			if (fate.Kind == NavTargetKind.Fate && PotFates.TryGetValue(fate.Name, out string which))
			{
				pot = fate;
				side = which;
				break;
			}
		}
		if (pot != null)
		{
			Record(pot, side, now, instance);
		}
		Forecast = Predict(pot != null, now, instance);
	}

	private void Record(NavTarget pot, string side, long now, PotInstance instance)
	{
		Learn(side, pot.Position);
		long spawned = pot.StartedAtEpoch;
		if (spawned <= 0)
		{
			if (configuration.PotLastSpawnSide == side && instance.Matches(configuration) && now - configuration.PotLastSpawnEpoch < 1800)
			{
				return;
			}
			spawned = now;
		}
		if (configuration.PotLastSpawnEpoch != spawned || !(configuration.PotLastSpawnSide == side) || !instance.Matches(configuration))
		{
			configuration.PotLastSpawnEpoch = spawned;
			configuration.PotLastSpawnSide = side;
			instance.StampOnto(configuration);
			configuration.Save();
		}
	}

	private void Learn(string side, Vector3 position)
	{
		if (!((side == "North") ? configuration.PotNorthPosition : configuration.PotSouthPosition).HasValue)
		{
			if (side == "North")
			{
				configuration.PotNorthPosition = position;
			}
			else
			{
				configuration.PotSouthPosition = position;
			}
			configuration.Save();
		}
	}

	private PotForecast Predict(bool isUp, long now, PotInstance instance)
	{
		long last = configuration.PotLastSpawnEpoch;
		string lastSide = configuration.PotLastSpawnSide;
		if (last <= 0 || string.IsNullOrEmpty(lastSide) || !instance.Matches(configuration))
		{
			return PotForecast.Unknown with
			{
				IsUp = isUp,
				Detail = ((last > 0) ? "The cycle runs separately in each instance, and the last pot on record was seen in a different one. It fills back in the first time a pot appears here.\nA fresh instance's first pot is North, twenty minutes in." : PotForecast.Unknown.Detail)
			};
		}
		long next = last + 1800;
		string side = Opposite(lastSide);
		while (next <= now)
		{
			next += 1800;
			side = Opposite(side);
		}
		Vector3? position = ((side == "North") ? configuration.PotNorthPosition : configuration.PotSouthPosition);
		long remaining = next - now;
		return new PotForecast
		{
			IsUp = isUp,
			SecondsUntilNext = remaining,
			NextSide = side,
			NextPosition = position,
			Detail = $"{(isUp ? "A pot is up now. " : string.Empty)}The next one is {side}, in {remaining / 60}:{remaining % 60:D2}.\nPots alternate between the two spots every {30L} minutes, timed " + "from the last spawn.\n" + (position.HasValue ? "Click to head there now." : ("No pot has been seen at the " + side.ToLowerInvariant() + " spot yet, so there is nowhere to walk to - that fills in the first time one appears there."))
		};
	}

	private static string Opposite(string side)
	{
		if (!(side == "North"))
		{
			return "North";
		}
		return "South";
	}
}
