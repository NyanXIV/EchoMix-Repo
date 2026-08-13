using System;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;

namespace EchoMix.Plugin.Audio;

public sealed class ProximityTracker
{
	private readonly IObjectTable objectTable;

	public ProximityTracker(IObjectTable objectTable)
	{
		this.objectTable = objectTable;
	}

	public float ComputeVolume(string? hostCharacterName, float maxDistance)
	{
		if (string.IsNullOrEmpty(hostCharacterName) || maxDistance <= 0f)
		{
			return 0f;
		}
		IPlayerCharacter localPlayer = objectTable.LocalPlayer;
		if (localPlayer == null)
		{
			return 0f;
		}
		IBattleChara host = objectTable.PlayerObjects.FirstOrDefault((IBattleChara p) => string.Equals(((IGameObject)p).Name.TextValue, hostCharacterName, StringComparison.OrdinalIgnoreCase));
		if (host == null)
		{
			return 0f;
		}
		float distance = Vector3.Distance(((IGameObject)localPlayer).Position, ((IGameObject)host).Position);
		return Math.Clamp(1f - distance / maxDistance, 0f, 1f);
	}
}
