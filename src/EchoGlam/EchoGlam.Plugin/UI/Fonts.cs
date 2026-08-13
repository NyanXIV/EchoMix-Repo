using System;
using System.Runtime.CompilerServices;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Plugin;

namespace EchoGlam.UI;

public sealed class Fonts
{
	public IFontHandle Header { get; }

	public IFontHandle Icon { get; }

	public Fonts(IDalamudPluginInterface pluginInterface)
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Expected O, but got Unknown
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Expected O, but got Unknown
		IFontAtlas atlas = pluginInterface.UiBuilder.FontAtlas;
		FontAtlasBuildStepDelegate obj = delegate(IFontAtlasBuildToolkit e)
			{
				FontAtlasBuildToolkitUtilities.OnPreBuild(e, (Action<IFontAtlasBuildToolkitPreBuild>)delegate(IFontAtlasBuildToolkitPreBuild tk)
				{
					//IL_0007: Unknown result type (might be due to invalid IL or missing references)
					tk.AddDalamudDefaultFont(21f, (ushort[])null);
				});
			};
		Header = atlas.NewDelegateFontHandle(obj);
		FontAtlasBuildStepDelegate obj2 = delegate(IFontAtlasBuildToolkit e)
			{
				FontAtlasBuildToolkitUtilities.OnPreBuild(e, (Action<IFontAtlasBuildToolkitPreBuild>)delegate(IFontAtlasBuildToolkitPreBuild tk)
				{
					//IL_0016: Unknown result type (might be due to invalid IL or missing references)
					SafeFontConfig val3 = default(SafeFontConfig);
					((SafeFontConfig)(ref val3))._002Ector();
					((SafeFontConfig)(ref val3)).SizePt = 17f;
					tk.AddFontAwesomeIconFont(ref val3);
				});
			};
		Icon = atlas.NewDelegateFontHandle(obj2);
	}
}
