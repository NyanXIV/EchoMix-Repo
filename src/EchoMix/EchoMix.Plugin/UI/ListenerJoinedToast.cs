using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoMix.Plugin.UI;

public sealed class ListenerJoinedToast : ToastWindow
{
	private string characterName = string.Empty;

	protected override Vector2 ToastSize => new Vector2(300f, 90f);

	public ListenerJoinedToast(Plugin plugin)
		: base(plugin, "###echomix-listenerjoinedtoast")
	{
	}

	public void Show(string characterName)
	{
		this.characterName = characterName;
		ShowToast();
	}

	public override void Draw()
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		ImGui.SetWindowFontScale(base.Scale);
		int colorCount = Theme.Push();
		ImGui.TextColored(ref Theme.CyanAccent, ImU8String.op_Implicit("Listener Joined"));
		ImGui.TextColored(ref Theme.Text, ImU8String.op_Implicit(UiHelpers.TruncateToWidth(characterName, ImGui.GetContentRegionAvail().X)));
		ImGui.TextDisabled(ImU8String.op_Implicit("joined your show!"));
		Theme.Pop(colorCount);
	}
}
