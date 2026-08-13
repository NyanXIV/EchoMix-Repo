using System;
using System.Numerics;
using Dalamud.Configuration;

namespace EchoGlam;

public sealed class Configuration : IPluginConfiguration
{
	public const int CurrentVersion = 1;

	public const float DefaultWindowWidth = 900f;

	public const float DefaultWindowHeight = 700f;

	public const float UnsetPosition = -99999f;

	public int Version { get; set; } = 1;

	public bool IsMainWindowOpen { get; set; }

	public bool IsDebugWindowOpen { get; set; }

	public int LastTab { get; set; }

	public float WindowWidth { get; set; } = 900f;

	public float WindowHeight { get; set; } = 700f;

	public bool WindowLocked { get; set; }

	public bool StartMinimised { get; set; }

	public float FullWindowX { get; set; } = -99999f;

	public float FullWindowY { get; set; } = -99999f;

	public float MinimisedX { get; set; } = -99999f;

	public float MinimisedY { get; set; } = -99999f;

	public Vector4? AccentColour { get; set; }

	public string? LastSeenChangelogVersion { get; set; }

	public string OwnerKey { get; set; } = string.Empty;

	public void Migrate()
	{
		if (Version < 1)
		{
			Version = 1;
			Save();
		}
	}

	public string EnsureOwnerKey()
	{
		if (!string.IsNullOrEmpty(OwnerKey))
		{
			return OwnerKey;
		}
		OwnerKey = Guid.NewGuid().ToString("N");
		Save();
		return OwnerKey;
	}

	public void Save()
	{
		Plugin.PluginInterface.SavePluginConfig((IPluginConfiguration)(object)this);
	}
}
