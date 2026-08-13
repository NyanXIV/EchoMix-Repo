using Dalamud.Game.ClientState.Objects.SubKinds;
using Lumina.Excel.Sheets;

namespace EchoSim.Game;

public static class WorldRegions
{
	public static string? SlugFor(uint regionGroupId)
	{
		return regionGroupId switch
		{
			1u => "JP", 
			2u => "NA", 
			3u => "EU", 
			4u => "OC", 
			7u => "NA", 
			_ => null, 
		};
	}

	public static string ForLocalPlayer()
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
		World? world = ((localPlayer != null) ? localPlayer.HomeWorld.ValueNullable : ((World?)null));
		WorldDCGroupType? val;
		if (!world.HasValue)
		{
			val = null;
		}
		else
		{
			World valueOrDefault = world.GetValueOrDefault();
			val = ((World)(ref valueOrDefault)).DataCenter.ValueNullable;
		}
		WorldDCGroupType? dataCentre = val;
		string text;
		if (dataCentre.HasValue)
		{
			WorldDCGroupType value = dataCentre.Value;
			text = SlugFor(((WorldDCGroupType)(ref value)).Region.RowId);
			if (text == null)
			{
				return string.Empty;
			}
		}
		else
		{
			text = string.Empty;
		}
		return text;
	}
}
