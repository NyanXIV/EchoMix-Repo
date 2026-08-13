using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using EchoMix.Plugin.UI.Controls;

namespace EchoMix.Plugin.UI;

public sealed class ServerNoticeToast : ToastWindow
{
	private string? lastShownNotice;

	private string noticeText = string.Empty;

	protected override float HoldSeconds => 10f;

	protected override Vector2 ToastSize => new Vector2(340f, 130f);

	protected override Vector4 BorderAccent => Theme.OrangeAccent;

	public ServerNoticeToast(Plugin plugin)
		: base(plugin, "###echomix-noticetoast")
	{
	}

	public void ShowIfNew(string? notice)
	{
		if (!string.IsNullOrEmpty(notice) && !(notice == lastShownNotice))
		{
			lastShownNotice = notice;
			noticeText = notice;
			ShowToast();
		}
	}

	public override void Draw()
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		ImGui.SetWindowFontScale(base.Scale);
		int colorCount = Theme.Push();
		ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit("Notice"));
		ImGui.TextWrapped(ImU8String.op_Implicit(noticeText));
		ImGui.Spacing();
		if (PanelButton.Draw(size: new Vector2(ImGui.GetContentRegionAvail().X, 26f * base.Scale), id: "##dismissServerNotice", iconFont: plugin.Fonts.Icon, icon: (FontAwesomeIcon)61452, text: "Got It", accent: Theme.OrangeAccent))
		{
			DismissNow();
		}
		Theme.Pop(colorCount);
	}
}
