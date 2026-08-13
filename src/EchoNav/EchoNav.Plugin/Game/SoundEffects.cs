using System;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace EchoNav.Game;

public static class SoundEffects
{
	public const uint Arrival = 5u;

	public static void Play(uint soundEffectId)
	{
		try
		{
			UIGlobals.PlayChatSoundEffect(soundEffectId);
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, $"[EchoNav] Could not play sound effect {soundEffectId}", Array.Empty<object>());
		}
	}
}
