using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Interface;
using EchoMix.Plugin.Ipc;
using EchoMix.Plugin.UI.Controls;
using EchoMix.Shared;

namespace EchoMix.Plugin.UI;

public sealed class FollowNotificationToast : ToastWindow
{
	private string djName = string.Empty;

	private string roomCode = string.Empty;

	protected override Vector2 ToastSize => new Vector2(300f, 112f);

	public FollowNotificationToast(Plugin plugin)
		: base(plugin, "###echomix-followtoast")
	{
	}

	public void Show(string djName, string roomCode)
	{
		this.djName = djName;
		this.roomCode = roomCode;
		ShowToast();
	}

	public override void Draw()
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		ImGui.SetWindowFontScale(base.Scale);
		int colorCount = Theme.Push();
		ImGui.TextColored(ref Theme.CyanAccent, ImU8String.op_Implicit("Now Live"));
		ImGui.TextColored(ref Theme.Text, ImU8String.op_Implicit(UiHelpers.TruncateToWidth(djName, ImGui.GetContentRegionAvail().X)));
		ImGui.TextDisabled(ImU8String.op_Implicit("just started a show!"));
		ImGui.Spacing();
		if (PanelButton.Draw(size: new Vector2(ImGui.GetContentRegionAvail().X, 28f * base.Scale), id: "##joinFollowedShow", iconFont: plugin.Fonts.Icon, icon: (FontAwesomeIcon)62198, text: "Join", accent: Theme.OrangeAccent))
		{
			if (!plugin.Configuration.ListenerAutoJoinNearbyShows)
			{
				AudioHostClient audioHostClient = plugin.AudioHostClient;
				ConnectToRemoteCommand obj = new ConnectToRemoteCommand
				{
					RoomCode = roomCode,
					Password = string.Empty
				};
				IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
				obj.CharacterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? string.Empty;
				audioHostClient.Send("ConnectToRemote", obj);
			}
			DismissNow();
		}
		Theme.Pop(colorCount);
	}
}
