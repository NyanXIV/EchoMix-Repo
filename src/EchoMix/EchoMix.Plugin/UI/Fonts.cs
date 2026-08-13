using System;
using System.Runtime.CompilerServices;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Plugin;

namespace EchoMix.Plugin.UI;

public sealed class Fonts
{
	public IFontHandle Header { get; }

	public IFontHandle HeaderLarge { get; }

	public IFontHandle Icon { get; }

	public IFontHandle IconLarge { get; }

	public Fonts(IDalamudPluginInterface pluginInterface)
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Expected O, but got Unknown
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Expected O, but got Unknown
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Expected O, but got Unknown
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Expected O, but got Unknown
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
					//IL_0007: Unknown result type (might be due to invalid IL or missing references)
					tk.AddDalamudDefaultFont(34f, (ushort[])null);
				});
			};
		HeaderLarge = atlas.NewDelegateFontHandle(obj2);
		FontAtlasBuildStepDelegate obj3 = delegate(IFontAtlasBuildToolkit e)
			{
				FontAtlasBuildToolkitUtilities.OnPreBuild(e, (Action<IFontAtlasBuildToolkitPreBuild>)delegate(IFontAtlasBuildToolkitPreBuild tk)
				{
					//IL_0016: Unknown result type (might be due to invalid IL or missing references)
					SafeFontConfig val5 = default(SafeFontConfig);
					((SafeFontConfig)(ref val5))._002Ector();
					((SafeFontConfig)(ref val5)).SizePt = 17f;
					tk.AddFontAwesomeIconFont(ref val5);
				});
			};
		Icon = atlas.NewDelegateFontHandle(obj3);
		FontAtlasBuildStepDelegate obj4 = delegate(IFontAtlasBuildToolkit e)
			{
				FontAtlasBuildToolkitUtilities.OnPreBuild(e, (Action<IFontAtlasBuildToolkitPreBuild>)delegate(IFontAtlasBuildToolkitPreBuild tk)
				{
					//IL_0016: Unknown result type (might be due to invalid IL or missing references)
					SafeFontConfig val5 = default(SafeFontConfig);
					((SafeFontConfig)(ref val5))._002Ector();
					((SafeFontConfig)(ref val5)).SizePt = 56f;
					tk.AddFontAwesomeIconFont(ref val5);
				});
			};
		IconLarge = atlas.NewDelegateFontHandle(obj4);
	}
}
