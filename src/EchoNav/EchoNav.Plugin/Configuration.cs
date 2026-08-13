using System.Numerics;
using Dalamud.Configuration;

namespace EchoNav;

public sealed class Configuration : IPluginConfiguration
{
	public const int CurrentVersion = 2;

	public const float DefaultWindowWidth = 440f;

	public const float DefaultWindowHeight = 403f;

	public const float UnsetPosition = -99999f;

	public int Version { get; set; } = 1;

	public bool IsMainWindowOpen { get; set; }

	public float WindowWidth { get; set; } = 440f;

	public float WindowHeight { get; set; } = 403f;

	public bool WindowLocked { get; set; }

	public float FullWindowX { get; set; } = -99999f;

	public float FullWindowY { get; set; } = -99999f;

	public float MinimisedX { get; set; } = -99999f;

	public float MinimisedY { get; set; } = -99999f;

	public bool StartMinimised { get; set; }

	public Vector4? AccentColour { get; set; }

	public bool IsDebugWindowOpen { get; set; }

	public bool ArrivalSound { get; set; } = true;

	public bool AutoMount { get; set; } = true;

	public Vector3? PotNorthPosition { get; set; }

	public Vector3? PotSouthPosition { get; set; }

	public long PotLastSpawnEpoch { get; set; }

	public string PotLastSpawnSide { get; set; } = string.Empty;

	public int PotLastSpawnVisit { get; set; } = -1;

	public int ZoneVisit { get; set; }

	public bool AvoidMonsters { get; set; }

	public string? LastSeenChangelogVersion { get; set; }

	public int IgnoreMonstersBelowLevel { get; set; }

	public bool CollectCoffers { get; set; }

	public bool PhantomBuffAtCrystals { get; set; }

	public uint MountId { get; set; }

	public bool? LateralProbePositive { get; set; }

	public float? CameraOffset { get; set; }

	public bool? CameraOppositeSense { get; set; }

	public bool HasFullCalibration
	{
		get
		{
			if (LateralProbePositive.HasValue && CameraOffset.HasValue)
			{
				return CameraOppositeSense.HasValue;
			}
			return false;
		}
	}

	public void Migrate()
	{
		if (Version < 2)
		{
			WindowWidth = 440f;
			WindowHeight = 403f;
			Version = 2;
			Save();
		}
	}

	public void ClearCalibration()
	{
		LateralProbePositive = null;
		CameraOffset = null;
		CameraOppositeSense = null;
		Save();
	}

	public void Save()
	{
		Plugin.PluginInterface.SavePluginConfig((IPluginConfiguration)(object)this);
	}
}
