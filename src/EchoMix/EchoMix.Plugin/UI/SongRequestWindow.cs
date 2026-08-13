using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Interface;
using Dalamud.Interface.ImGuiFileDialog;
using Dalamud.Interface.Windowing;
using EchoMix.Plugin.UI.Controls;
using EchoMix.Shared;

namespace EchoMix.Plugin.UI;

public sealed class SongRequestWindow : Window
{
	private const float ResizeLerpSpeed = 10f;

	private const float ExpandedWidth = 260f;

	private const float VisibleWidthThreshold = 20f;

	private readonly Plugin plugin;

	private readonly FileDialogManager fileDialogManager = new FileDialogManager();

	private float currentWidth;

	private int themeColorCount;

	public bool IsExpanded { get; set; }

	private float Scale => Math.Clamp(plugin.Configuration.UiScale, 0.75f, 1.5f);

	public SongRequestWindow(Plugin plugin)
		: base("Song Request###echomix-songrequest")
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		this.plugin = plugin;
	}

	public override void PreDraw()
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		themeColorCount = Theme.Push();
		Vector2 anchor = plugin.DjDeckWindow.WindowScreenPosition;
		Vector2 mainSize = plugin.DjDeckWindow.CurrentWindowSize;
		ImGuiIOPtr iO = ImGui.GetIO();
		float dt = ((ImGuiIOPtr)(ref iO)).DeltaTime;
		float targetWidth = (IsExpanded ? (260f * Scale) : 0f);
		currentWidth = UiHelpers.Lerp(currentWidth, targetWidth, 10f, dt);
		((Window)this).Position = anchor + new Vector2(mainSize.X, 0f);
		((Window)this).PositionCondition = (ImGuiCond)1;
		((Window)this).Size = new Vector2(MathF.Max(1f, currentWidth), mainSize.Y) * UiHelpers.WindowSizeCompensation;
		((Window)this).SizeCondition = (ImGuiCond)1;
		((Window)this).Flags = (ImGuiWindowFlags)63;
		if (currentWidth < 20f)
		{
			((Window)this).Flags = (ImGuiWindowFlags)(((Window)this).Flags | 0x80);
		}
	}

	public override void PostDraw()
	{
		Theme.Pop(themeColorCount);
	}

	public override void Draw()
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		if (!(currentWidth < 20f))
		{
			ImGui.SetWindowFontScale(Scale);
			DrawAccentBorder();
			fileDialogManager.Draw();
			BroadcastStatusMessage broadcast = plugin.AudioHostClient.LatestStatus.Broadcast;
			ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit("Request a Song"));
			ImU8String val = default(ImU8String);
			((ImU8String)(ref val))._002Ector(12, 1);
			((ImU8String)(ref val)).AppendLiteral("Playing for ");
			((ImU8String)(ref val)).AppendFormatted<string>(broadcast.HostDjName);
			ImGui.TextDisabled(val);
			ImGui.Spacing();
			ImGui.Separator();
			ImGui.Spacing();
			float cooldown = broadcast.SongRequestCooldownSecondsRemaining;
			bool onCooldown = cooldown > 0.05f;
			ImGui.TextWrapped(ImU8String.op_Implicit("Pick a song from your own PC to send the DJ - they can play it or decline it."));
			ImGui.Spacing();
			if (onCooldown)
			{
				ImGui.PushStyleVar((ImGuiStyleVar)0, 0.5f);
			}
			string buttonLabel = (onCooldown ? $"Wait {(int)MathF.Ceiling(cooldown)}s" : "Choose a File...");
			if (PanelButton.Draw("##pickSongRequest", plugin.Fonts.Icon, (FontAwesomeIcon)61587, buttonLabel, new Vector2(220f, 32f) * Scale, Theme.OrangeAccent) && !onCooldown)
			{
				OpenRequestDialog();
			}
			if (onCooldown)
			{
				ImGui.PopStyleVar();
			}
			if (onCooldown)
			{
				ImGui.Spacing();
				ImU8String val2 = default(ImU8String);
				((ImU8String)(ref val2))._002Ector(27, 1);
				((ImU8String)(ref val2)).AppendLiteral("You can request again in ");
				((ImU8String)(ref val2)).AppendFormatted<int>((int)MathF.Ceiling(cooldown));
				((ImU8String)(ref val2)).AppendLiteral("s.");
				ImGui.TextColored(ref Theme.OrangeAccent, val2);
			}
			if (!string.IsNullOrEmpty(broadcast.SongRequestError))
			{
				ImGui.Spacing();
				ImGui.TextWrapped(ImU8String.op_Implicit(broadcast.SongRequestError));
			}
		}
	}

	private void OpenRequestDialog()
	{
		fileDialogManager.OpenFileDialog("Pick a song to request", "Audio files{.mp3,.wav,.wma,.aac,.m4a,.flac,.ogg}", (Action<bool, List<string>>)delegate(bool success, List<string> paths)
		{
			if (success && paths.Count != 0)
			{
				IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
				string requesterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? "Unknown";
				plugin.AudioHostClient.Send("RequestSong", new RequestSongCommand
				{
					SourceFilePath = paths[0],
					RequesterName = requesterName
				});
			}
		}, 1, (string)null, false);
	}

	private void DrawAccentBorder()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		Vector2 pos = ImGui.GetWindowPos();
		Vector2 size = ImGui.GetWindowSize();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		uint color = ImGui.GetColorU32(Theme.OrangeAccent);
		float thickness = 3f * Scale;
		Vector2 topLeft = pos;
		Vector2 topRight = new Vector2(pos.X + size.X, pos.Y);
		Vector2 bottomLeft = new Vector2(pos.X, pos.Y + size.Y);
		Vector2 bottomRight = pos + size;
		((ImDrawListPtr)(ref drawList)).PushClipRect(pos - new Vector2(thickness, thickness), pos + size + new Vector2(thickness, thickness), false);
		((ImDrawListPtr)(ref drawList)).AddLine(topLeft, topRight, color, thickness);
		((ImDrawListPtr)(ref drawList)).AddLine(topRight, bottomRight, color, thickness);
		((ImDrawListPtr)(ref drawList)).AddLine(bottomLeft, bottomRight, color, thickness);
		((ImDrawListPtr)(ref drawList)).PopClipRect();
	}
}
