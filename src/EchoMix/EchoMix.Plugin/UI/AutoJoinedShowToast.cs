using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoMix.Plugin.UI;

public sealed class AutoJoinedShowToast : ToastWindow
{
	private string djName = string.Empty;

	protected override Vector2 ToastSize => new Vector2(260f, 76f);

	public AutoJoinedShowToast(Plugin plugin)
		: base(plugin, "###echomix-autojoinedtoast")
	{
	}

	public void Show(string djName)
	{
		this.djName = djName;
		ShowToast();
	}

	public override void Draw()
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		ImGui.SetWindowFontScale(base.Scale);
		int colorCount = Theme.Push();
		ImGui.TextColored(ref Theme.CyanAccent, ImU8String.op_Implicit("Auto-Joined (Beta)"));
		ImGui.TextColored(ref Theme.Text, ImU8String.op_Implicit(UiHelpers.TruncateToWidth(djName, ImGui.GetContentRegionAvail().X)));
		ImGui.TextDisabled(ImU8String.op_Implicit("Joined Show"));
		Theme.Pop(colorCount);
	}
}
