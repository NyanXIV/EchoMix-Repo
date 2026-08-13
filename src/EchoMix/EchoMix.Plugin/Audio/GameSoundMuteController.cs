using Dalamud.Game.Config;
using Dalamud.Plugin.Services;

namespace EchoMix.Plugin.Audio;

public sealed class GameSoundMuteController
{
	private static readonly SystemConfigOption[] Categories = (SystemConfigOption[])(object)new SystemConfigOption[2]
	{
		(SystemConfigOption)186,
		(SystemConfigOption)189
	};

	private readonly IGameConfig gameConfig;

	private readonly bool[] originalMuted = new bool[Categories.Length];

	private bool isControlling;

	public GameSoundMuteController(IGameConfig gameConfig)
	{
		this.gameConfig = gameConfig;
	}

	public void SetShouldMute(bool shouldMute)
	{
		if (shouldMute && !isControlling)
		{
			for (int i = 0; i < Categories.Length; i++)
			{
				gameConfig.TryGet(Categories[i], ref originalMuted[i]);
				gameConfig.Set(Categories[i], true);
			}
			isControlling = true;
		}
		else if (!shouldMute && isControlling)
		{
			for (int j = 0; j < Categories.Length; j++)
			{
				gameConfig.Set(Categories[j], originalMuted[j]);
			}
			isControlling = false;
		}
	}
}
