using Dalamud.Game;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Plugin.Services;
using EchoNav.Game;

namespace EchoNav.UI;

public sealed class EncounterArt(ITextureProvider textures)
{
	public IDalamudTextureWrap? Icon(NavTarget target)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		if (target.MapIconId != 0)
		{
			ITextureProvider obj = textures;
			GameIconLookup val = new GameIconLookup(target.MapIconId, false, true, (ClientLanguage?)null);
			return obj.GetFromGameIcon(ref val).GetWrapOrDefault((IDalamudTextureWrap)null);
		}
		return null;
	}
}
