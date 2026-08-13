using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using EchoMix.Plugin.UI.Controls;
using EchoMix.Shared;

namespace EchoMix.Plugin.UI;

public sealed class HostLobbyWindow : Window
{
	private const float ResizeLerpSpeed = 10f;

	private const float ExpandedWidth = 260f;

	private const float VisibleWidthThreshold = 20f;

	private readonly Plugin plugin;

	private float currentWidth;

	private int themeColorCount;

	public bool IsExpanded { get; set; }

	private float Scale => Math.Clamp(plugin.Configuration.UiScale, 0.75f, 1.5f);

	public HostLobbyWindow(Plugin plugin)
		: base("Host Lobby###echomix-hostlobby")
	{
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
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0250: Unknown result type (might be due to invalid IL or missing references)
		//IL_0319: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0433: Unknown result type (might be due to invalid IL or missing references)
		if (currentWidth < 20f)
		{
			return;
		}
		ImGui.SetWindowFontScale(Scale);
		DrawAccentBorder();
		BroadcastStatusMessage broadcast = plugin.AudioHostClient.LatestStatus.Broadcast;
		if (!broadcast.IsLive)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("Not currently live."));
			return;
		}
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(5, 1);
		((ImU8String)(ref val)).AppendLiteral("Room ");
		((ImU8String)(ref val)).AppendFormatted<string>(broadcast.RoomCode);
		ImGui.TextColored(ref Theme.CyanAccent, val);
		ImU8String val2 = default(ImU8String);
		((ImU8String)(ref val2))._002Ector(17, 1);
		((ImU8String)(ref val2)).AppendFormatted<int>(broadcast.HostRoster.Count);
		((ImU8String)(ref val2)).AppendLiteral(" DJ(s) connected.");
		ImGui.TextDisabled(val2);
		ImGui.Spacing();
		ImGui.Separator();
		ImGui.Spacing();
		HostRosterEntryDto leadEntry = broadcast.HostRoster.FirstOrDefault((HostRosterEntryDto h) => h.HostId == broadcast.LeadHostId);
		List<HostRosterEntryDto> coHosts = (from h in broadcast.HostRoster
			where h.HostId != broadcast.LeadHostId
			orderby h.ConnectedAtUtc
			select h).ToList();
		DrawSectionLabel("ON STAGE");
		if (leadEntry != null)
		{
			DrawRosterRow(leadEntry, broadcast, isLead: true);
		}
		else
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("Nobody's live right now."));
		}
		if (!broadcast.IsLead && leadEntry != null)
		{
			ImGui.Spacing();
			DrawLeadUpNext(broadcast);
		}
		ImGui.Spacing();
		ImGui.Spacing();
		DrawSectionLabel("CO-HOSTS");
		if (coHosts.Count == 0)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("Nobody else has joined yet."));
		}
		else
		{
			foreach (HostRosterEntryDto entry in coHosts)
			{
				DrawRosterRow(entry, broadcast, isLead: false);
			}
		}
		ImGui.Spacing();
		ImGui.Spacing();
		DrawSectionLabel($"LISTENERS ({broadcast.ListenerRoster.Count})");
		if (broadcast.ListenerRoster.Count == 0)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("Nobody's listening yet."));
		}
		else
		{
			foreach (ListenerRosterEntryDto item in broadcast.ListenerRoster.OrderBy((ListenerRosterEntryDto l) => l.ConnectedAtUtc))
			{
				DrawListenerRow(item);
			}
		}
		if (broadcast.HostRoster.Count > 1)
		{
			ImGui.Spacing();
			DrawSectionLabel("MONITOR");
			ImGui.TextColored(ref Theme.NeutralAccent, ImU8String.op_Implicit(broadcast.IsLead ? "You're on stage." : ("Monitoring " + (leadEntry?.DjName ?? "the lead") + ".")));
			ImGui.Spacing();
			float monitorVolume = broadcast.MonitorVolume;
			Vector2 faderSize = new Vector2(MathF.Min(180f, ImGui.GetContentRegionAvail().X), 32f) * Scale;
			float centerX = (ImGui.GetContentRegionAvail().X - faderSize.X) / 2f;
			if (centerX > 0f)
			{
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + centerX);
			}
			if (HorizontalFader.Draw("##monitorVolume", ref monitorVolume, 0f, 1.5f, 1f, faderSize, Theme.NeutralAccent, Theme.NeutralAccent, out var _, 1f))
			{
				plugin.AudioHostClient.Send("SetMonitorVolume", new SetMonitorVolumeCommand
				{
					Volume = monitorVolume
				});
			}
			float labelWidth = ImGui.CalcTextSize(ImU8String.op_Implicit("Monitor Volume"), false, -1f).X;
			float labelCenterX = (ImGui.GetContentRegionAvail().X - labelWidth) / 2f;
			if (labelCenterX > 0f)
			{
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + labelCenterX);
			}
			ImGui.TextDisabled(ImU8String.op_Implicit("Monitor Volume"));
		}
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

	private static void DrawSectionLabel(string label)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		ImGui.TextColored(ref Theme.NeutralAccent, ImU8String.op_Implicit(label));
		ImGui.Separator();
		ImGui.Spacing();
	}

	private void DrawRosterRow(HostRosterEntryDto entry, BroadcastStatusMessage broadcast, bool isLead)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		ImGui.PushID(ImU8String.op_Implicit(entry.HostId.ToString()));
		bool num = !isLead && broadcast.IsLead;
		ImGui.BeginGroup();
		Vector4 vector = (isLead ? Theme.OrangeAccent : Theme.Text);
		ImGui.TextColored(ref vector, ImU8String.op_Implicit(entry.DjName));
		ImGui.TextDisabled(ImU8String.op_Implicit(string.IsNullOrEmpty(entry.CharacterName) ? " " : entry.CharacterName));
		ImGui.EndGroup();
		if (num)
		{
			Vector2 buttonSize = new Vector2(100f, 26f) * Scale;
			ImGui.SameLine(ImGui.GetContentRegionAvail().X - buttonSize.X + ImGui.GetCursorPosX());
			if (PanelButton.Draw("##giveStage", null, null, "Give Stage", buttonSize, Theme.NeutralAccent))
			{
				plugin.AudioHostClient.Send("PromoteHost", new PromoteHostCommand
				{
					TargetHostId = entry.HostId
				});
			}
		}
		ImGui.Spacing();
		ImGui.PopID();
	}

	private static void DrawListenerRow(ListenerRosterEntryDto entry)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		ImGui.PushID(ImU8String.op_Implicit(entry.ListenerId.ToString()));
		ImGui.TextColored(ref Theme.Text, ImU8String.op_Implicit(string.IsNullOrEmpty(entry.CharacterName) ? "Unknown" : entry.CharacterName));
		ImGui.Spacing();
		ImGui.PopID();
	}

	private void DrawLeadUpNext(BroadcastStatusMessage broadcast)
	{
		List<TrackDto> upNextA = broadcast.LeadQueueA?.Tracks ?? new List<TrackDto>();
		List<TrackDto> upNextB = (broadcast.IsHostSpotifyModeActive ? new List<TrackDto>() : (broadcast.LeadQueueB?.Tracks ?? new List<TrackDto>()));
		if (upNextA.Count != 0 || upNextB.Count != 0)
		{
			DrawSectionLabel("UP NEXT");
			DrawUpNextList("A", upNextA);
			DrawUpNextList("B", upNextB);
		}
	}

	private static void DrawUpNextList(string deckLabel, List<TrackDto> tracks)
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		if (tracks.Count == 0)
		{
			return;
		}
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(6, 1);
		((ImU8String)(ref val)).AppendLiteral("Deck ");
		((ImU8String)(ref val)).AppendFormatted<string>(deckLabel);
		((ImU8String)(ref val)).AppendLiteral(":");
		ImGui.TextDisabled(val);
		foreach (TrackDto track in tracks)
		{
			ImU8String val2 = new ImU8String(2, 1);
			((ImU8String)(ref val2)).AppendLiteral("  ");
			((ImU8String)(ref val2)).AppendFormatted<string>(track.Title);
			ImGui.TextDisabled(val2);
		}
	}
}
