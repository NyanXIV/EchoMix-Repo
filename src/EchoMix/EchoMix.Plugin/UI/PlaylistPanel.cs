using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ImGuiFileDialog;
using EchoMix.Plugin.Ipc;
using EchoMix.Plugin.UI.Controls;
using EchoMix.Shared;

namespace EchoMix.Plugin.UI;

public sealed class PlaylistPanel
{
	private readonly Plugin plugin;

	private readonly FileDialogManager fileDialogManager = new FileDialogManager();

	private string? selectedPlaylistName;

	private string newPlaylistName = string.Empty;

	public PlaylistPanel(Plugin plugin)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		this.plugin = plugin;
	}

	public void Draw()
	{
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_018b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_021f: Unknown result type (might be due to invalid IL or missing references)
		//IL_029b: Unknown result type (might be due to invalid IL or missing references)
		fileDialogManager.Draw();
		float scale = Math.Clamp(plugin.Configuration.UiScale, 0.75f, 1.5f);
		AudioHostClient client = plugin.AudioHostClient;
		IReadOnlyList<PlaylistDto> playlists = client.LatestPlaylists;
		PlaylistDto selected = playlists.FirstOrDefault((PlaylistDto p) => p.Name == selectedPlaylistName);
		ImGui.SetNextItemWidth(240f * scale);
		ImGui.InputTextWithHint(ImU8String.op_Implicit("##new-playlist"), ImU8String.op_Implicit("New playlist name"), ref newPlaylistName, 64, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		ImGui.SameLine();
		if (PanelButton.Draw("##createPlaylist", plugin.Fonts.Icon, (FontAwesomeIcon)61543, null, new Vector2(32f, 24f) * scale, Theme.NeutralAccent) && !string.IsNullOrWhiteSpace(newPlaylistName))
		{
			string name = newPlaylistName.Trim();
			client.Send("CreatePlaylist", new PlaylistNameCommand
			{
				PlaylistName = name
			});
			selectedPlaylistName = name;
			newPlaylistName = string.Empty;
		}
		ImGui.Spacing();
		ImGui.Separator();
		ImGui.Spacing();
		float sidebarWidth = 220f * scale;
		float columnHeight = MathF.Max(200f * scale, ImGui.GetContentRegionAvail().Y);
		float x = 200f * scale;
		float num = ImGui.GetContentRegionAvail().X - sidebarWidth;
		ImGuiStylePtr style = ImGui.GetStyle();
		float tracksWidth = MathF.Max(x, num - ((ImGuiStylePtr)(ref style)).ItemSpacing.X);
		ImGui.PushStyleVar((ImGuiStyleVar)1, new Vector2(10f, 10f) * scale);
		ImGui.BeginChild(ImU8String.op_Implicit("##playlist-sidebar"), new Vector2(sidebarWidth, columnHeight), false, (ImGuiWindowFlags)128);
		ImGui.SetWindowFontScale(scale);
		using (plugin.Fonts.Header.PushSafe())
		{
			ImGui.TextColored(ref Theme.NeutralAccent, ImU8String.op_Implicit("PLAYLISTS"));
		}
		ImGui.Separator();
		ImGui.Spacing();
		if (playlists.Count == 0)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("No playlists yet - create one above."));
		}
		foreach (PlaylistDto playlist in playlists)
		{
			if (ImGui.Selectable(ImU8String.op_Implicit(playlist.Name), playlist.Name == selectedPlaylistName, (ImGuiSelectableFlags)0, default(Vector2)))
			{
				selectedPlaylistName = playlist.Name;
			}
		}
		ImGui.EndChild();
		ImGui.PopStyleVar();
		ImGui.SameLine();
		ImGui.PushStyleVar((ImGuiStyleVar)1, new Vector2(10f, 10f) * scale);
		ImGui.BeginChild(ImU8String.op_Implicit("##playlist-tracks"), new Vector2(tracksWidth, columnHeight), false, (ImGuiWindowFlags)128);
		ImGui.SetWindowFontScale(scale);
		DrawTrackList(selected, scale, tracksWidth);
		ImGui.EndChild();
		ImGui.PopStyleVar();
	}

	private static float RightAlignedX(float columnWidth, float elementsWidth, float scale)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		float num = columnWidth - 10f * scale;
		ImGuiStylePtr style = ImGui.GetStyle();
		return num - ((ImGuiStylePtr)(ref style)).ScrollbarSize - elementsWidth;
	}

	private void DrawTrackList(PlaylistDto? selected, float scale, float columnWidth)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		AudioHostClient client = plugin.AudioHostClient;
		if (selected == null)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("Select a playlist to see its songs, or create one above."));
			return;
		}
		using (plugin.Fonts.Header.PushSafe())
		{
			ImGui.TextColored(ref Theme.NeutralAccent, ImU8String.op_Implicit(selected.Name));
		}
		Vector2 headerButtonSize = new Vector2(32f, 26f) * scale;
		float headerButtonsWidth = headerButtonSize.X * 2f + 8f * scale;
		ImGui.SameLine(RightAlignedX(columnWidth, headerButtonsWidth, scale));
		if (PanelButton.Draw("##uploadTrack", plugin.Fonts.Icon, (FontAwesomeIcon)61587, null, headerButtonSize, Theme.NeutralAccent))
		{
			OpenUploadDialog(selected.Name);
		}
		ImGui.SameLine();
		if (PanelButton.Draw("##deletePlaylist", plugin.Fonts.Icon, (FontAwesomeIcon)61944, null, headerButtonSize, Theme.NeutralAccent))
		{
			client.Send("DeletePlaylist", new PlaylistNameCommand
			{
				PlaylistName = selected.Name
			});
			selectedPlaylistName = null;
			return;
		}
		ImGui.Spacing();
		ImGui.Separator();
		ImGui.Spacing();
		if (selected.Tracks.Count == 0)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("No songs yet - use Upload above to add some."));
			return;
		}
		foreach (TrackDto track in selected.Tracks)
		{
			ImGui.PushID(ImU8String.op_Implicit(track.FilePath));
			ImGui.AlignTextToFramePadding();
			ImGui.Text(ImU8String.op_Implicit(track.Title));
			ImGui.SameLine();
			ImU8String val = new ImU8String(2, 1);
			((ImU8String)(ref val)).AppendLiteral("(");
			((ImU8String)(ref val)).AppendFormatted<string>(FormatTime(track.DurationSeconds));
			((ImU8String)(ref val)).AppendLiteral(")");
			ImGui.TextDisabled(val);
			Vector2 removeSize = new Vector2(30f, 24f) * scale;
			ImGui.SameLine(RightAlignedX(columnWidth, removeSize.X, scale));
			if (PanelButton.Draw("##removeTrack", plugin.Fonts.Icon, (FontAwesomeIcon)61453, null, removeSize, Theme.NeutralAccent))
			{
				client.Send("RemoveTrack", new RemoveTrackCommand
				{
					PlaylistName = selected.Name,
					TrackFilePath = track.FilePath
				});
			}
			ImGui.Spacing();
			ImGui.Separator();
			ImGui.Spacing();
			ImGui.PopID();
		}
	}

	private static string FormatTime(double seconds)
	{
		TimeSpan t = TimeSpan.FromSeconds(seconds);
		return $"{(int)t.TotalMinutes:00}:{t.Seconds:00}";
	}

	private void OpenUploadDialog(string playlistName)
	{
		fileDialogManager.OpenFileDialog("Select audio files to upload", "Audio files{.mp3,.wav,.wma,.aac,.m4a,.flac,.ogg}", (Action<bool, List<string>>)delegate(bool success, List<string> paths)
		{
			if (!success)
			{
				return;
			}
			foreach (string current in paths)
			{
				plugin.AudioHostClient.Send("UploadTrack", new UploadTrackCommand
				{
					PlaylistName = playlistName,
					SourceFilePath = current
				});
			}
		}, 20, (string)null, false);
	}
}
