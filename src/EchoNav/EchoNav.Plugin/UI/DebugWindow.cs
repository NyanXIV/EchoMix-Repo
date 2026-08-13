using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using EchoNav.Game;
using EchoNav.Nav;

namespace EchoNav.UI;

public sealed class DebugWindow(Plugin plugin) : Window("EchoNav diagnostics###EchoNavDebug")
{
	private string statusMessage = string.Empty;

	private Vector4 statusColor = new Vector4(0.7f, 0.7f, 0.7f, 1f);

	private IReadOnlyList<string> rowLabels = Array.Empty<string>();

	private int callbackIndex = 1;

	private static readonly Vector4 Good = new Vector4(0.45f, 0.85f, 0.45f, 1f);

	private static readonly Vector4 Bad = new Vector4(0.95f, 0.45f, 0.45f, 1f);

	private static readonly Vector4 Warn = new Vector4(0.95f, 0.78f, 0.4f, 1f);

	private static readonly Vector4 Dim = new Vector4(0.65f, 0.65f, 0.65f, 1f);

	public override void Draw()
	{
		NavSnapshot snapshot = plugin.Snapshot;
		DrawEnvironment(snapshot);
		ImGui.Separator();
		DrawDriverStatus(snapshot);
		ImGui.Separator();
		DrawCriticalEncounters(snapshot);
		ImGui.Separator();
		DrawFates(snapshot);
		ImGui.Separator();
		DrawFooter(snapshot);
	}

	private static void DrawEnvironment(NavSnapshot snapshot)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(11, 1);
		((ImU8String)(ref val)).AppendLiteral("Territory: ");
		((ImU8String)(ref val)).AppendFormatted<uint>(snapshot.TerritoryType);
		ImGui.TextUnformatted(val);
		ImGui.TextUnformatted(ImU8String.op_Implicit(snapshot.HasPlayer ? ("Player: " + Format(snapshot.PlayerPosition)) : "Player: (not loaded)"));
	}

	private void DrawDriverStatus(NavSnapshot snapshot)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_0260: Unknown result type (might be due to invalid IL or missing references)
		//IL_028d: Unknown result type (might be due to invalid IL or missing references)
		//IL_031f: Unknown result type (might be due to invalid IL or missing references)
		//IL_03db: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0540: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_0616: Unknown result type (might be due to invalid IL or missing references)
		//IL_0507: Unknown result type (might be due to invalid IL or missing references)
		//IL_0698: Unknown result type (might be due to invalid IL or missing references)
		//IL_0684: Unknown result type (might be due to invalid IL or missing references)
		//IL_06fc: Unknown result type (might be due to invalid IL or missing references)
		MovementDriver driver = plugin.MovementDriver;
		ImGui.TextUnformatted(ImU8String.op_Implicit("Movement:"));
		ImGui.SameLine();
		Vector4 vector;
		switch (driver.Status)
		{
		case MovementStatus.Probing:
		case MovementStatus.Running:
		case MovementStatus.Arrived:
			vector = Good;
			break;
		case MovementStatus.Blocked:
			vector = Bad;
			break;
		case MovementStatus.WaitingForFocus:
			vector = Warn;
			break;
		default:
			vector = Dim;
			break;
		}
		Vector4 color = vector;
		ImGui.TextColored(ref color, ImU8String.op_Implicit(driver.Status.ToString()));
		if (driver.IsRunning && !string.IsNullOrEmpty(driver.TargetLabel))
		{
			ImGui.SameLine();
			ImU8String val = default(ImU8String);
			((ImU8String)(ref val))._002Ector(4, 2);
			((ImU8String)(ref val)).AppendLiteral("-> ");
			((ImU8String)(ref val)).AppendFormatted<string>(driver.TargetLabel);
			((ImU8String)(ref val)).AppendLiteral(" ");
			((ImU8String)(ref val)).AppendFormatted<string>(Format(driver.Destination));
			ImGui.TextUnformatted(val);
		}
		if (!string.IsNullOrEmpty(driver.StatusDetail))
		{
			ImGui.SameLine();
			ImU8String val2 = default(ImU8String);
			((ImU8String)(ref val2))._002Ector(2, 1);
			((ImU8String)(ref val2)).AppendLiteral("- ");
			((ImU8String)(ref val2)).AppendFormatted<string>(driver.StatusDetail);
			ImGui.TextColored(ref Dim, val2);
		}
		ImGui.TextColored(ref Dim, ImU8String.op_Implicit(driver.IsCalibrated ? $"steering: {(driver.UsingHook ? "game hook" : "WASD fallback")}  lateral {((driver.LateralProbePositive == true) ? "+" : "-")}ve  moveMode={driver.ObservedMoveMode?.ToString() ?? "?"}  camera={(driver.UsingLiveCamera ? "live" : "inferred")}" : "not calibrated yet - the first run measures the controls (takes about a second)"));
		bool willProbe = !plugin.Configuration.HasFullCalibration;
		vector = (willProbe ? Warn : Good);
		ImGui.TextColored(ref vector, ImU8String.op_Implicit(willProbe ? "start-up: will measure the controls first (one short walk, then never again)" : "start-up: goes straight down the route, no measuring walk"));
		MountController mount = plugin.MountController;
		bool autoMount = plugin.Configuration.AutoMount;
		if (ImGui.Checkbox(ImU8String.op_Implicit("auto-mount##automount"), ref autoMount))
		{
			plugin.Configuration.AutoMount = autoMount;
			plugin.Configuration.Save();
		}
		ImGui.SameLine();
		vector = (mount.IsMounted ? Good : Dim);
		ImGui.TextColored(ref vector, ImU8String.op_Implicit(mount.IsMounted ? "mounted" : $"on foot (last mount status {mount.LastStatus})"));
		if (driver.IsRunning)
		{
			ImU8String val3 = default(ImU8String);
			((ImU8String)(ref val3))._002Ector(39, 5);
			((ImU8String)(ref val3)).AppendLiteral("camera=");
			((ImU8String)(ref val3)).AppendFormatted<float>(driver.CameraHeading, "F2");
			((ImU8String)(ref val3)).AppendLiteral("  relBearing=");
			((ImU8String)(ref val3)).AppendFormatted<float>(driver.LastRelativeBearing, "F2");
			((ImU8String)(ref val3)).AppendLiteral("  ");
			((ImU8String)(ref val3)).AppendLiteral("dir=");
			((ImU8String)(ref val3)).AppendFormatted<string>(driver.CurrentCombo);
			((ImU8String)(ref val3)).AppendLiteral("  dist=");
			((ImU8String)(ref val3)).AppendFormatted<float>(driver.LastDistance, "F1");
			((ImU8String)(ref val3)).AppendLiteral("  leg=");
			((ImU8String)(ref val3)).AppendFormatted<string>(driver.RouteProgress);
			ImGui.TextColored(ref Dim, val3);
			if (plugin.Configuration.AvoidMonsters)
			{
				vector = (driver.DeflectionBlocked ? Warn : ((driver.DeflectionDegrees != 0f) ? Good : Dim));
				ImGui.TextColored(ref vector, ImU8String.op_Implicit($"avoid: nearby={plugin.BattleNpcsInRange} seen={driver.Threats.Count} pushing={driver.ThreatsPushing} kl={plugin.PhantomState.KnowledgeLevel} bend={driver.DeflectionDegrees:F0}deg" + (driver.DeflectionBlocked ? "  (no room to step aside)" : string.Empty)));
			}
		}
		DrawPotStatus(snapshot);
		DrawPhantomStatus();
		DrawMeshStatus(snapshot);
		JourneyController journey = plugin.Journey;
		if (journey.Stage != JourneyStage.Idle)
		{
			ImGui.TextUnformatted(ImU8String.op_Implicit("Journey:"));
			ImGui.SameLine();
			vector = ((journey.Stage == JourneyStage.Failed) ? Bad : ((journey.Stage == JourneyStage.Done) ? Good : Warn));
			ImU8String val4 = default(ImU8String);
			((ImU8String)(ref val4))._002Ector(3, 2);
			((ImU8String)(ref val4)).AppendFormatted<JourneyStage>(journey.Stage);
			((ImU8String)(ref val4)).AppendLiteral(" - ");
			((ImU8String)(ref val4)).AppendFormatted<string>(journey.Detail);
			ImGui.TextColored(ref vector, val4);
		}
		if (ImGui.Button(ImU8String.op_Implicit("Stop##navstop"), default(Vector2)))
		{
			plugin.Journey.Stop();
			SetStatus("Stopped.", Dim);
		}
		ImGui.SameLine();
		TrailRecorder recorder = plugin.TrailRecorder;
		if (ImGui.Button(ImU8String.op_Implicit(recorder.IsRecording ? "Stop recording##trail" : "Record trail##trail"), default(Vector2)))
		{
			if (recorder.IsRecording)
			{
				recorder.Stop(snapshot.TerritoryType);
			}
			else
			{
				recorder.Start(snapshot.TerritoryType);
			}
		}
		if (!string.IsNullOrEmpty(recorder.Detail))
		{
			ImGui.SameLine();
			vector = (recorder.IsRecording ? Good : Dim);
			ImGui.TextColored(ref vector, ImU8String.op_Implicit(recorder.Detail));
		}
		ImGui.SameLine();
		if (ImGui.Button(ImU8String.op_Implicit("Recalibrate##navcal"), default(Vector2)))
		{
			plugin.MovementDriver.Stop();
			plugin.Configuration.ClearCalibration();
			SetStatus("Calibration cleared - the next Go will measure again.", Dim);
		}
		if (!driver.UsingHook && !KeyboardInput.IsGameFocused)
		{
			ImGui.SameLine();
			ImGui.TextColored(ref Warn, ImU8String.op_Implicit("(game not focused - keys can't be sent)"));
		}
	}

	private void DrawPotStatus(NavSnapshot snapshot)
	{
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		Configuration config = plugin.Configuration;
		PotForecast pots = snapshot.Pots;
		InstanceReader reader = plugin.InstanceReader;
		long directorStart = reader.DirectorStart;
		long age = ((directorStart > 0) ? (DateTimeOffset.UtcNow.ToUnixTimeSeconds() - directorStart) : 0);
		Vector4 vector = ((directorStart > 0) ? Dim : Warn);
		ImGui.TextColored(ref vector, ImU8String.op_Implicit($"instance: director={directorStart} via {reader.Source} ({reader.DirectorCount} in list)" + ((directorStart > 0) ? $" age {age / 60}:{age % 60:D2}" : string.Empty) + $"  publicInstance={reader.PublicInstanceId}  zoneVisit={config.ZoneVisit}"));
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(65, 1);
		((ImU8String)(ref val)).AppendLiteral("   director changes this session: ");
		((ImU8String)(ref val)).AppendFormatted<int>(reader.Changes);
		((ImU8String)(ref val)).AppendLiteral(" (entry time, not instance age)");
		ImGui.TextColored(ref Dim, val);
		if (config.PotLastSpawnEpoch <= 0)
		{
			ImGui.TextColored(ref Dim, ImU8String.op_Implicit("pots: nothing recorded yet"));
		}
		else
		{
			bool stale = config.PotLastSpawnVisit != config.ZoneVisit;
			long sinceEntry = ((directorStart > 0) ? (config.PotLastSpawnEpoch - directorStart) : 0);
			DateTimeOffset recorded = DateTimeOffset.FromUnixTimeSeconds(config.PotLastSpawnEpoch).ToLocalTime();
			vector = (stale ? Warn : (pots.IsUp ? Good : Dim));
			ImGui.TextColored(ref vector, ImU8String.op_Implicit($"pots: last {config.PotLastSpawnSide} at {recorded:HH:mm:ss} ({(stale ? "stale, other instance" : $"{sinceEntry / 60}:{sinceEntry % 60:D2} after entry")})" + "  next " + (string.IsNullOrEmpty(pots.NextSide) ? "?" : pots.NextSide) + " in " + $"{pots.SecondsUntilNext / 60}:{pots.SecondsUntilNext % 60:D2}"));
		}
		ImU8String val2 = default(ImU8String);
		((ImU8String)(ref val2))._002Ector(18, 2);
		((ImU8String)(ref val2)).AppendLiteral("   north ");
		Vector3? potNorthPosition = config.PotNorthPosition;
		object obj;
		if (potNorthPosition.HasValue)
		{
			Vector3 n = potNorthPosition.GetValueOrDefault();
			obj = Format(n);
		}
		else
		{
			obj = "not seen";
		}
		((ImU8String)(ref val2)).AppendFormatted<string>((string)obj);
		((ImU8String)(ref val2)).AppendLiteral("   ");
		((ImU8String)(ref val2)).AppendLiteral("south ");
		potNorthPosition = config.PotSouthPosition;
		object obj2;
		if (potNorthPosition.HasValue)
		{
			Vector3 s = potNorthPosition.GetValueOrDefault();
			obj2 = Format(s);
		}
		else
		{
			obj2 = "not seen";
		}
		((ImU8String)(ref val2)).AppendFormatted<string>((string)obj2);
		ImGui.TextColored(ref Dim, val2);
	}

	private void DrawPhantomStatus()
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		PhantomBuffer buffer = plugin.PhantomBuffer;
		PhantomSnapshot state = plugin.PhantomState;
		if (!state.Available)
		{
			ImGui.TextColored(ref Dim, ImU8String.op_Implicit("phantom: no Occult Crescent state"));
			return;
		}
		Vector4 colour = buffer.Stage switch
		{
			PhantomBuffStage.Failed => Warn, 
			PhantomBuffStage.Idle => Dim, 
			_ => Good, 
		};
		ImGui.TextColored(ref colour, ImU8String.op_Implicit($"phantom: {buffer.Stage}  on Ph. {PhantomJobs.NameOf(state.CurrentJob)}  knowledge={state.KnowledgeLevel} ({state.KnowledgePoints}/{state.KnowledgeNeeded})  gaps=[{string.Join(" ", state.UnknownBytes)}]  auto={plugin.Configuration.PhantomBuffAtCrystals}" + (string.IsNullOrEmpty(buffer.Detail) ? string.Empty : ("  \"" + buffer.Detail + "\""))));
		ImGui.TextColored(ref Dim, ImU8String.op_Implicit("   " + string.Join("  ", PhantomJobs.Buffs.Select((PhantomBuff b) => $"{b.JobName} {state.LevelOf(b.JobId)}/{b.JobLevel}")) + $"  Freelancer {state.LevelOf(0)}/{15}"));
	}

	private void DrawMeshStatus(NavSnapshot snapshot)
	{
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0202: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		var (label, colour) = snapshot.MeshState switch
		{
			NavMeshState.Ready => ("ready", Good), 
			NavMeshState.Building => ("building", Warn), 
			NavMeshState.Loading => ("loading", Warn), 
			NavMeshState.Failed => ("failed", Bad), 
			_ => ("none", Dim), 
		};
		ImGui.TextUnformatted(ImU8String.op_Implicit("navmesh:"));
		ImGui.SameLine();
		ImGui.TextColored(ref colour, ImU8String.op_Implicit(label));
		if (!string.IsNullOrEmpty(snapshot.MeshDetail))
		{
			ImGui.SameLine();
			ImU8String val = default(ImU8String);
			((ImU8String)(ref val))._002Ector(2, 1);
			((ImU8String)(ref val)).AppendLiteral("(");
			((ImU8String)(ref val)).AppendFormatted<string>(snapshot.MeshDetail);
			((ImU8String)(ref val)).AppendLiteral(")");
			ImGui.TextColored(ref Dim, val);
		}
		if (plugin.Router.LastPlanMs > 0.0)
		{
			MeshRoutePlanner router = plugin.Router;
			ImGui.SameLine();
			Vector4 vector = ((!router.LastPlanReachedGoal) ? Bad : ((router.LastPlanMs > 30.0) ? Warn : Dim));
			ImGui.TextColored(ref vector, ImU8String.op_Implicit($"last route: {router.LastPlanMs:F0}ms ({router.LastSearchMs:F0}ms searching), {router.LastPlanPoints} pts" + (router.LastPlanReachedGoal ? string.Empty : "  UNREACHABLE - ends in a straight line")));
		}
		if (snapshot.MeshState == NavMeshState.Building)
		{
			ImGui.TextColored(ref Dim, ImU8String.op_Implicit("first visit to a zone without a prebuilt mesh - this takes about a minute, once"));
		}
		DrawAetherytes(snapshot);
	}

	private void DrawAetherytes(NavSnapshot snapshot)
	{
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0202: Unknown result type (might be due to invalid IL or missing references)
		//IL_0387: Unknown result type (might be due to invalid IL or missing references)
		//IL_0272: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_025a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b0d: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b40: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0641: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b66: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b6b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b82: Unknown result type (might be due to invalid IL or missing references)
		//IL_068b: Unknown result type (might be due to invalid IL or missing references)
		//IL_067f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0490: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ba5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bbd: Unknown result type (might be due to invalid IL or missing references)
		//IL_071e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0511: Unknown result type (might be due to invalid IL or missing references)
		//IL_0516: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_030e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0321: Unknown result type (might be due to invalid IL or missing references)
		//IL_0326: Unknown result type (might be due to invalid IL or missing references)
		//IL_0361: Unknown result type (might be due to invalid IL or missing references)
		//IL_0770: Unknown result type (might be due to invalid IL or missing references)
		//IL_0796: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0817: Unknown result type (might be due to invalid IL or missing references)
		//IL_088c: Unknown result type (might be due to invalid IL or missing references)
		//IL_08a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_08b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_08ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_0909: Unknown result type (might be due to invalid IL or missing references)
		//IL_09a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_09ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_09c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a62: Unknown result type (might be due to invalid IL or missing references)
		//IL_09f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a23: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a28: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a3f: Unknown result type (might be due to invalid IL or missing references)
		IReadOnlyList<KnownAetheryte> shards = plugin.AetheryteRegistry.Current;
		int routable = 0;
		foreach (KnownAetheryte shard in shards)
		{
			if (plugin.Router.IsReachable(shard.Position))
			{
				routable++;
			}
		}
		ReturnAction ret = plugin.ReturnAction;
		ImGui.TextColored(ref Dim, ImU8String.op_Implicit("Occult Return:"));
		ImGui.SameLine();
		uint? actionId = ret.ActionId;
		Vector4 vector;
		if (actionId.HasValue)
		{
			uint id = actionId.GetValueOrDefault();
			bool usable = ret.IsAvailable;
			vector = (usable ? Good : Warn);
			ImU8String val = default(ImU8String);
			((ImU8String)(ref val))._002Ector(7, 2);
			((ImU8String)(ref val)).AppendLiteral("action ");
			((ImU8String)(ref val)).AppendFormatted<uint>(id);
			((ImU8String)(ref val)).AppendFormatted<string>(usable ? " (usable)" : $" (status {ret.LastStatus})");
			ImGui.TextColored(ref vector, val);
			ImGui.SameLine();
			if (ImGui.SmallButton(ImU8String.op_Implicit("Use##testreturn")))
			{
				bool ok = ret.Use();
				SetStatus(ok ? "Returning to base camp." : "Return refused.", ok ? Good : Bad);
			}
		}
		else
		{
			ImGui.TextColored(ref Bad, ImU8String.op_Implicit("not found in the Action sheet"));
		}
		ImGui.SameLine();
		KnownAetheryte baseCamp = plugin.AetheryteRegistry.MainAetheryte;
		vector = ((baseCamp == null) ? Warn : Dim);
		ImGui.TextColored(ref vector, ImU8String.op_Implicit((baseCamp == null) ? "- base camp unidentified" : ("- returns to " + baseCamp.DisplayName)));
		ImU8String val2 = default(ImU8String);
		((ImU8String)(ref val2))._002Ector(14, 1);
		((ImU8String)(ref val2)).AppendLiteral("shards: ");
		((ImU8String)(ref val2)).AppendFormatted<int>(shards.Count);
		((ImU8String)(ref val2)).AppendLiteral(" known");
		ImGui.TextColored(ref Dim, val2);
		if (shards.Count > 0)
		{
			ImGui.SameLine();
			vector = ((routable == shards.Count) ? Good : Warn);
			ImU8String val3 = default(ImU8String);
			((ImU8String)(ref val3))._002Ector(21, 1);
			((ImU8String)(ref val3)).AppendLiteral("(");
			((ImU8String)(ref val3)).AppendFormatted<int>(routable);
			((ImU8String)(ref val3)).AppendLiteral(" reachable by graph)");
			ImGui.TextColored(ref vector, val3);
		}
		if (shards.Count > 0 && ImGui.CollapsingHeader(ImU8String.op_Implicit("shard list##shards"), (ImGuiTreeNodeFlags)0))
		{
			foreach (KnownAetheryte shard2 in shards)
			{
				float distance = (snapshot.HasPlayer ? Vector3.Distance(snapshot.PlayerPosition, shard2.Position) : 0f);
				bool named = !string.IsNullOrEmpty(shard2.AethernetName);
				vector = (named ? Good : Warn);
				ImU8String val4 = new ImU8String(2, 1);
				((ImU8String)(ref val4)).AppendLiteral("  ");
				((ImU8String)(ref val4)).AppendFormatted<string>(named ? shard2.AethernetName : "unnamed - visit it and open the shard menu");
				ImGui.TextColored(ref vector, val4);
				ImGui.SameLine();
				ImU8String val5 = new ImU8String(3, 2);
				((ImU8String)(ref val5)).AppendFormatted<string>(Format(shard2.Position));
				((ImU8String)(ref val5)).AppendLiteral("  ");
				((ImU8String)(ref val5)).AppendFormatted<float>(distance, "F0");
				((ImU8String)(ref val5)).AppendLiteral("y");
				ImGui.TextColored(ref Dim, val5);
			}
		}
		if (ImGui.CollapsingHeader(ImU8String.op_Implicit("aethernet destinations (sheet)##aethernet"), (ImGuiTreeNodeFlags)0))
		{
			IReadOnlyList<AethernetDestination> readOnlyList = plugin.AethernetDirectory.For(snapshot.TerritoryType);
			if (readOnlyList.Count == 0)
			{
				ImGui.TextColored(ref Bad, ImU8String.op_Implicit("  none listed for this territory (either column)"));
			}
			foreach (AethernetDestination destination in readOnlyList)
			{
				ImU8String val6 = new ImU8String(44, 6);
				((ImU8String)(ref val6)).AppendLiteral("  #");
				((ImU8String)(ref val6)).AppendFormatted<uint>(destination.RowId);
				((ImU8String)(ref val6)).AppendLiteral(" \"");
				((ImU8String)(ref val6)).AppendFormatted<string>(destination.Name);
				((ImU8String)(ref val6)).AppendLiteral("\" ");
				((ImU8String)(ref val6)).AppendFormatted<string>(Format(destination.Position));
				((ImU8String)(ref val6)).AppendLiteral("  aetheryteTerritory=");
				((ImU8String)(ref val6)).AppendFormatted<uint>(destination.AetheryteTerritory);
				((ImU8String)(ref val6)).AppendLiteral(" levelTerritory=");
				((ImU8String)(ref val6)).AppendFormatted<uint>(destination.LevelTerritory);
				((ImU8String)(ref val6)).AppendFormatted<string>(destination.IsMainAetheryte ? "  (main)" : string.Empty);
				ImGui.TextColored(ref Dim, val6);
			}
			if (snapshot.HasPlayer)
			{
				ImGui.TextColored(ref Dim, ImU8String.op_Implicit("  nearest sheet entries to you, any zone:"));
				foreach (var item in plugin.AethernetDirectory.NearestAnywhere(snapshot.PlayerPosition, 5))
				{
					AethernetDestination destination2 = item.Destination;
					float distance2 = item.Distance;
					ImU8String val7 = new ImU8String(26, 5);
					((ImU8String)(ref val7)).AppendLiteral("    ");
					((ImU8String)(ref val7)).AppendFormatted<float>(distance2, 8, "N0");
					((ImU8String)(ref val7)).AppendLiteral("y  #");
					((ImU8String)(ref val7)).AppendFormatted<uint>(destination2.RowId);
					((ImU8String)(ref val7)).AppendLiteral(" \"");
					((ImU8String)(ref val7)).AppendFormatted<string>(destination2.Name);
					((ImU8String)(ref val7)).AppendLiteral("\"");
					((ImU8String)(ref val7)).AppendLiteral("  aTerr=");
					((ImU8String)(ref val7)).AppendFormatted<uint>(destination2.AetheryteTerritory);
					((ImU8String)(ref val7)).AppendLiteral(" lTerr=");
					((ImU8String)(ref val7)).AppendFormatted<uint>(destination2.LevelTerritory);
					ImGui.TextColored(ref Dim, val7);
				}
			}
		}
		if (ImGui.CollapsingHeader(ImU8String.op_Implicit("aethernet window (diagnostic)##menu"), (ImGuiTreeNodeFlags)0))
		{
			AethernetMenu menu = plugin.AethernetMenu;
			vector = (string.IsNullOrEmpty(menu.OpenAddonName) ? Dim : Good);
			ImU8String val8 = default(ImU8String);
			((ImU8String)(ref val8))._002Ector(10, 1);
			((ImU8String)(ref val8)).AppendLiteral("  window: ");
			((ImU8String)(ref val8)).AppendFormatted<string>(string.IsNullOrEmpty(menu.OpenAddonName) ? "(none of the expected names are open)" : menu.OpenAddonName);
			ImGui.TextColored(ref vector, val8);
			if (!string.IsNullOrEmpty(menu.CurrentLocation))
			{
				ImU8String val9 = default(ImU8String);
				((ImU8String)(ref val9))._002Ector(15, 1);
				((ImU8String)(ref val9)).AppendLiteral("  standing at: ");
				((ImU8String)(ref val9)).AppendFormatted<string>(menu.CurrentLocation);
				ImGui.TextColored(ref Good, val9);
			}
			if (ImGui.SmallButton(ImU8String.op_Implicit("Read rows##readrows")))
			{
				rowLabels = menu.ReadRowLabels();
				SetStatus($"Read {rowLabels.Count} row label(s).", (rowLabels.Count > 0) ? Good : Warn);
			}
			if (!string.IsNullOrEmpty(menu.LastSelectResult))
			{
				ImGui.SameLine();
				ImGui.TextColored(ref Warn, ImU8String.op_Implicit(menu.LastSelectResult));
			}
			ImU8String val10 = default(ImU8String);
			for (int i = 0; i < rowLabels.Count; i++)
			{
				((ImU8String)(ref val10))._002Ector(5, 2);
				((ImU8String)(ref val10)).AppendLiteral("  [");
				((ImU8String)(ref val10)).AppendFormatted<int>(i);
				((ImU8String)(ref val10)).AppendLiteral("] ");
				((ImU8String)(ref val10)).AppendFormatted<string>(rowLabels[i]);
				ImGui.TextColored(ref Dim, val10);
			}
			ImGui.TextColored(ref Dim, ImU8String.op_Implicit("  --- teleport (highlight then confirm, automatically) ---"));
			ImU8String val11 = default(ImU8String);
			ImU8String val12 = default(ImU8String);
			for (int j = 0; j < menu.Destinations.Count; j++)
			{
				((ImU8String)(ref val11))._002Ector(5, 2);
				((ImU8String)(ref val11)).AppendLiteral("  [");
				((ImU8String)(ref val11)).AppendFormatted<int>(j);
				((ImU8String)(ref val11)).AppendLiteral("] ");
				((ImU8String)(ref val11)).AppendFormatted<string>(menu.Destinations[j]);
				ImGui.TextColored(ref Dim, val11);
				ImGui.SameLine();
				((ImU8String)(ref val12))._002Ector(14, 1);
				((ImU8String)(ref val12)).AppendLiteral("Teleport##dest");
				((ImU8String)(ref val12)).AppendFormatted<int>(j);
				if (ImGui.SmallButton(val12))
				{
					bool ok2 = menu.Select(j);
					SetStatus(ok2 ? ("Teleporting to " + menu.Destinations[j] + ".") : "Selection failed.", ok2 ? Good : Bad);
				}
			}
			ImGui.TextColored(ref Dim, ImU8String.op_Implicit("  --- selection attempts (index, then each callback shape) ---"));
			ImGui.SetNextItemWidth(120f);
			ImU8String val13 = ImU8String.op_Implicit("index##cbindex");
			ref int reference = ref callbackIndex;
			ImU8String val14 = default(ImU8String);
			ImGui.InputInt(val13, ref reference, 0, 0, val14, (ImGuiInputTextFlags)0);
			for (int shape = 0; shape < 4; shape++)
			{
				if (shape > 0)
				{
					ImGui.SameLine();
				}
				((ImU8String)(ref val14))._002Ector(10, 2);
				((ImU8String)(ref val14)).AppendLiteral("shape ");
				((ImU8String)(ref val14)).AppendFormatted<int>(shape);
				((ImU8String)(ref val14)).AppendLiteral("##cb");
				((ImU8String)(ref val14)).AppendFormatted<int>(shape);
				if (ImGui.SmallButton(val14))
				{
					menu.TryCallback(shape, callbackIndex);
					SetStatus($"Sent callback shape {shape} with index {callbackIndex}.", Dim);
				}
			}
			foreach (string line in menu.NodeDump)
			{
				ImU8String val15 = new ImU8String(2, 1);
				((ImU8String)(ref val15)).AppendLiteral("  ");
				((ImU8String)(ref val15)).AppendFormatted<string>(line);
				ImGui.TextColored(ref Dim, val15);
			}
			if (menu.ValueDump.Count > 0)
			{
				ImGui.TextColored(ref Dim, ImU8String.op_Implicit("  --- data values ---"));
				foreach (string line2 in menu.ValueDump)
				{
					ImU8String val16 = new ImU8String(2, 1);
					((ImU8String)(ref val16)).AppendLiteral("  ");
					((ImU8String)(ref val16)).AppendFormatted<string>(line2);
					ImGui.TextColored(ref Dim, val16);
				}
			}
			if (ImGui.SmallButton(ImU8String.op_Implicit("Copy window##copymenu")))
			{
				ImGui.SetClipboardText(ImU8String.op_Implicit($"addon: {menu.OpenAddonName}\ncurrentLocation: {menu.CurrentLocation}\n" + string.Join("\n", menu.NodeDump) + "\n\nvalues:\n" + string.Join("\n", menu.ValueDump)));
				SetStatus("Aethernet window contents copied.", Good);
			}
		}
		if (!ImGui.CollapsingHeader(ImU8String.op_Implicit("nearby objects (diagnostic)##nearby"), (ImGuiTreeNodeFlags)0))
		{
			return;
		}
		IReadOnlyList<string> nearby = plugin.AetheryteRegistry.NearbyDiagnostic;
		if (nearby.Count == 0)
		{
			ImGui.TextColored(ref Dim, ImU8String.op_Implicit("  nothing within 60y"));
			return;
		}
		foreach (string line3 in nearby)
		{
			ImU8String val17 = new ImU8String(2, 1);
			((ImU8String)(ref val17)).AppendLiteral("  ");
			((ImU8String)(ref val17)).AppendFormatted<string>(line3);
			ImGui.TextColored(ref Dim, val17);
		}
		if (ImGui.SmallButton(ImU8String.op_Implicit("Copy nearby##copynearby")))
		{
			ImGui.SetClipboardText(ImU8String.op_Implicit(string.Join("\n", nearby)));
			SetStatus("Nearby objects copied.", Good);
		}
	}

	private void DrawCriticalEncounters(NavSnapshot snapshot)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_020f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_026e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0308: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0403: Unknown result type (might be due to invalid IL or missing references)
		//IL_031f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0324: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0449: Unknown result type (might be due to invalid IL or missing references)
		//IL_0433: Unknown result type (might be due to invalid IL or missing references)
		//IL_046e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0473: Unknown result type (might be due to invalid IL or missing references)
		//IL_048f: Unknown result type (might be due to invalid IL or missing references)
		DynamicEventReadResult result = snapshot.DynamicEvents;
		ImGui.TextUnformatted(ImU8String.op_Implicit("Critical Encounters (DynamicEventContainer)"));
		if (!result.ContainerFound)
		{
			ImGui.TextColored(ref Bad, ImU8String.op_Implicit("GetInstance() returned null - no container in this zone."));
			return;
		}
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(52, 2);
		((ImU8String)(ref val)).AppendLiteral("Container found. CurrentEventId=");
		((ImU8String)(ref val)).AppendFormatted<ushort>(result.CurrentEventId);
		((ImU8String)(ref val)).AppendLiteral(", CurrentEventIndex=");
		((ImU8String)(ref val)).AppendFormatted<sbyte>(result.CurrentEventIndex);
		ImGui.TextColored(ref Good, val);
		if (!ImGui.BeginTable(ImU8String.op_Implicit("##ceslots"), 11, (ImGuiTableFlags)26560, default(Vector2), 0f))
		{
			return;
		}
		ImGui.TableSetupColumn(ImU8String.op_Implicit("#"), (ImGuiTableColumnFlags)0, 0f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Id"), (ImGuiTableColumnFlags)0, 0f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("State"), (ImGuiTableColumnFlags)0, 0f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Name"), (ImGuiTableColumnFlags)0, 0f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Marker position"), (ImGuiTableColumnFlags)0, 0f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Dist"), (ImGuiTableColumnFlags)0, 0f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Left"), (ImGuiTableColumnFlags)0, 0f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Staging"), (ImGuiTableColumnFlags)0, 0f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Prog"), (ImGuiTableColumnFlags)0, 0f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Route"), (ImGuiTableColumnFlags)0, 0f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Go"), (ImGuiTableColumnFlags)0, 0f, 0u);
		ImGui.TableHeadersRow();
		foreach (DynamicEventRaw slot in result.RawSlots)
		{
			bool num = slot.State == "Inactive";
			ImGui.TableNextRow();
			ImGui.TableNextColumn();
			Vector4 vector = (num ? Dim : Good);
			ImGui.TextColored(ref vector, ImU8String.op_Implicit(slot.Slot.ToString()));
			ImGui.TableNextColumn();
			ImGui.TextUnformatted(ImU8String.op_Implicit(slot.DynamicEventId.ToString()));
			ImGui.TableNextColumn();
			ImGui.TextUnformatted(ImU8String.op_Implicit(slot.State));
			ImGui.TableNextColumn();
			ImGui.TextUnformatted(ImU8String.op_Implicit(string.IsNullOrEmpty(slot.Name) ? "-" : slot.Name));
			ImGui.TableNextColumn();
			ImGui.TextUnformatted(ImU8String.op_Implicit(Format(slot.MarkerPosition)));
			ImGui.TableNextColumn();
			ImGui.TextUnformatted(ImU8String.op_Implicit(snapshot.HasPlayer ? Vector3.Distance(snapshot.PlayerPosition, slot.MarkerPosition).ToString("F1") : "-"));
			ImGui.TableNextColumn();
			ImGui.TextUnformatted(ImU8String.op_Implicit(slot.SecondsLeft.ToString()));
			ImGui.TableNextColumn();
			vector = ((slot.StagingSecondsLeft > 0) ? Good : Dim);
			ImGui.TextColored(ref vector, ImU8String.op_Implicit(slot.StagingSecondsLeft.ToString()));
			if (ImGui.IsItemHovered())
			{
				ImU8String tooltip = new ImU8String(48, 5);
				((ImU8String)(ref tooltip)).AppendLiteral("start=");
				((ImU8String)(ref tooltip)).AppendFormatted<int>(slot.StartTimestamp);
				((ImU8String)(ref tooltip)).AppendLiteral(" (now=");
				((ImU8String)(ref tooltip)).AppendFormatted<long>(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
				((ImU8String)(ref tooltip)).AppendLiteral(")\n");
				((ImU8String)(ref tooltip)).AppendLiteral("registration=");
				((ImU8String)(ref tooltip)).AppendFormatted<uint>(slot.SecondsRegistrationTime);
				((ImU8String)(ref tooltip)).AppendLiteral("s warmup=");
				((ImU8String)(ref tooltip)).AppendFormatted<uint>(slot.SecondsWarmupTime);
				((ImU8String)(ref tooltip)).AppendLiteral("s ");
				((ImU8String)(ref tooltip)).AppendLiteral("duration=");
				((ImU8String)(ref tooltip)).AppendFormatted<uint>(slot.SecondsDuration);
				((ImU8String)(ref tooltip)).AppendLiteral("s");
				ImGui.SetTooltip(tooltip);
			}
			ImGui.TableNextColumn();
			ImU8String val2 = new ImU8String(1, 1);
			((ImU8String)(ref val2)).AppendFormatted<byte>(slot.Progress);
			((ImU8String)(ref val2)).AppendLiteral("%");
			ImGui.TextUnformatted(val2);
			ImGui.TableNextColumn();
			if (plugin.Router.IsReachable(slot.MarkerPosition))
			{
				ImGui.TextColored(ref Good, ImU8String.op_Implicit("ok"));
			}
			else
			{
				ImGui.TextColored(ref Warn, ImU8String.op_Implicit("off-mesh"));
			}
			ImGui.TableNextColumn();
			if (slot.MarkerPosition != Vector3.Zero)
			{
				ImU8String val3 = new ImU8String(6, 1);
				((ImU8String)(ref val3)).AppendLiteral("Go##ce");
				((ImU8String)(ref val3)).AppendFormatted<int>(slot.Slot);
				if (ImGui.Button(val3, default(Vector2)))
				{
					Go(slot.MarkerPosition, (slot.MarkerRadius > 1f) ? slot.MarkerRadius : 15f, slot.Name);
				}
			}
		}
		ImGui.EndTable();
	}

	private void DrawFates(NavSnapshot snapshot)
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_020d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0212: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(20, 1);
		((ImU8String)(ref val)).AppendLiteral("FATEs (IFateTable): ");
		((ImU8String)(ref val)).AppendFormatted<int>(snapshot.Fates.Count);
		ImGui.TextUnformatted(val);
		if (snapshot.Fates.Count == 0)
		{
			ImGui.TextColored(ref Dim, ImU8String.op_Implicit("None active."));
		}
		else
		{
			if (!ImGui.BeginTable(ImU8String.op_Implicit("##fates"), 7, (ImGuiTableFlags)26560, default(Vector2), 0f))
			{
				return;
			}
			ImGui.TableSetupColumn(ImU8String.op_Implicit("Id"), (ImGuiTableColumnFlags)0, 0f, 0u);
			ImGui.TableSetupColumn(ImU8String.op_Implicit("Name"), (ImGuiTableColumnFlags)0, 0f, 0u);
			ImGui.TableSetupColumn(ImU8String.op_Implicit("State"), (ImGuiTableColumnFlags)0, 0f, 0u);
			ImGui.TableSetupColumn(ImU8String.op_Implicit("Position"), (ImGuiTableColumnFlags)0, 0f, 0u);
			ImGui.TableSetupColumn(ImU8String.op_Implicit("Dist"), (ImGuiTableColumnFlags)0, 0f, 0u);
			ImGui.TableSetupColumn(ImU8String.op_Implicit("Prog"), (ImGuiTableColumnFlags)0, 0f, 0u);
			ImGui.TableSetupColumn(ImU8String.op_Implicit("Go"), (ImGuiTableColumnFlags)0, 0f, 0u);
			ImGui.TableHeadersRow();
			foreach (NavTarget fate in snapshot.Fates)
			{
				ImGui.TableNextRow();
				ImGui.TableNextColumn();
				ImGui.TextUnformatted(ImU8String.op_Implicit(fate.Id.ToString()));
				ImGui.TableNextColumn();
				ImGui.TextUnformatted(ImU8String.op_Implicit(fate.Name));
				ImGui.TableNextColumn();
				ImGui.TextUnformatted(ImU8String.op_Implicit(fate.StateLabel));
				ImGui.TableNextColumn();
				ImGui.TextUnformatted(ImU8String.op_Implicit(Format(fate.Position)));
				ImGui.TableNextColumn();
				ImGui.TextUnformatted(ImU8String.op_Implicit(snapshot.HasPlayer ? Vector3.Distance(snapshot.PlayerPosition, fate.Position).ToString("F1") : "-"));
				ImGui.TableNextColumn();
				ImU8String val2 = new ImU8String(1, 1);
				((ImU8String)(ref val2)).AppendFormatted<byte>(fate.Progress);
				((ImU8String)(ref val2)).AppendLiteral("%");
				ImGui.TextUnformatted(val2);
				ImGui.TableNextColumn();
				ImU8String val3 = new ImU8String(8, 1);
				((ImU8String)(ref val3)).AppendLiteral("Go##fate");
				((ImU8String)(ref val3)).AppendFormatted<uint>(fate.Id);
				if (ImGui.Button(val3, default(Vector2)))
				{
					Go(fate.Position, MathF.Max(fate.Radius, 5f), fate.Name);
				}
			}
			ImGui.EndTable();
		}
	}

	private void DrawFooter(NavSnapshot snapshot)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		if (ImGui.Button(ImU8String.op_Implicit("Copy full dump"), default(Vector2)))
		{
			ImGui.SetClipboardText(ImU8String.op_Implicit(BuildDump(snapshot)));
			SetStatus("Dump copied to clipboard.", Good);
		}
		if (!string.IsNullOrEmpty(statusMessage))
		{
			ImGui.TextColored(ref statusColor, ImU8String.op_Implicit(statusMessage));
		}
	}

	private void Go(Vector3 destination, float range, string label)
	{
		if (!plugin.MovementDriver.UsingHook && !KeyboardInput.IsGameFocused)
		{
			SetStatus("The game window needs focus before EchoNav can send movement keys.", Warn);
			return;
		}
		TravelPlan plan = plugin.PlanTravel(destination);
		plugin.Journey.Start(plan, range, label, plugin.PlanRoute);
		SetStatus(plan.UsesReturn ? $"Going to {label} via Occult Return{((plan.ToShard != null) ? (" -> " + plan.ToShard.AethernetName) : string.Empty)}." : (plan.UsesTeleport ? $"Going to {label} via {plan.FromShard.AethernetName} -> {plan.ToShard.AethernetName}." : ((plan.Route.Count > 1) ? $"Walking to {label} via {plan.Route.Count - 1} corner(s)." : $"Walking straight to {label} at {Format(destination)}.")), Good);
	}

	private void SetStatus(string message, Vector4 color)
	{
		statusMessage = message;
		statusColor = color;
	}

	private static string Format(Vector3 v)
	{
		return $"{v.X:F1}, {v.Y:F1}, {v.Z:F1}";
	}

	private string BuildDump(NavSnapshot snapshot)
	{
		MovementDriver driver = plugin.MovementDriver;
		StringBuilder sb = new StringBuilder();
		sb.AppendLine("=== EchoNav debug dump ===");
		StringBuilder stringBuilder = sb;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(11, 1, stringBuilder);
		handler.AppendLiteral("Territory: ");
		handler.AppendFormatted(snapshot.TerritoryType);
		stringBuilder2.AppendLine(ref handler);
		stringBuilder = sb;
		StringBuilder stringBuilder3 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(100, 10, stringBuilder);
		handler.AppendLiteral("Driver: ");
		handler.AppendFormatted(driver.Status);
		handler.AppendLiteral(" camera=");
		handler.AppendFormatted(driver.CameraHeading, "F3");
		handler.AppendLiteral(" relBearing=");
		handler.AppendFormatted(driver.LastRelativeBearing, "F3");
		handler.AppendLiteral(" ");
		handler.AppendLiteral("combo=");
		handler.AppendFormatted(driver.CurrentCombo);
		handler.AppendLiteral(" dist=");
		handler.AppendFormatted(driver.LastDistance, "F1");
		handler.AppendLiteral(" ");
		handler.AppendLiteral("calibrated=");
		handler.AppendFormatted(driver.IsCalibrated);
		handler.AppendLiteral(" usingHook=");
		handler.AppendFormatted(driver.UsingHook);
		handler.AppendLiteral(" lateralPositive=");
		handler.AppendFormatted(driver.LateralProbePositive);
		handler.AppendLiteral(" ");
		handler.AppendLiteral("moveMode=");
		handler.AppendFormatted(driver.ObservedMoveMode);
		handler.AppendLiteral(" ");
		handler.AppendLiteral("focused=");
		handler.AppendFormatted(KeyboardInput.IsGameFocused);
		stringBuilder3.AppendLine(ref handler);
		stringBuilder = sb;
		StringBuilder stringBuilder4 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(8, 1, stringBuilder);
		handler.AppendLiteral("Player: ");
		handler.AppendFormatted(snapshot.HasPlayer ? Format(snapshot.PlayerPosition) : "(not loaded)");
		stringBuilder4.AppendLine(ref handler);
		sb.AppendLine();
		DynamicEventReadResult result = snapshot.DynamicEvents;
		stringBuilder = sb;
		StringBuilder stringBuilder5 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(31, 1, stringBuilder);
		handler.AppendLiteral("--- DynamicEventContainer: ");
		handler.AppendFormatted(result.ContainerFound ? "FOUND" : "NULL");
		handler.AppendLiteral(" ---");
		stringBuilder5.AppendLine(ref handler);
		if (result.ContainerFound)
		{
			stringBuilder = sb;
			StringBuilder stringBuilder6 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(34, 2, stringBuilder);
			handler.AppendLiteral("CurrentEventId=");
			handler.AppendFormatted(result.CurrentEventId);
			handler.AppendLiteral(" CurrentEventIndex=");
			handler.AppendFormatted(result.CurrentEventIndex);
			stringBuilder6.AppendLine(ref handler);
			foreach (DynamicEventRaw slot in result.RawSlots)
			{
				stringBuilder = sb;
				StringBuilder stringBuilder7 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(162, 19, stringBuilder);
				handler.AppendLiteral("[");
				handler.AppendFormatted(slot.Slot, 2);
				handler.AppendLiteral("] id=");
				handler.AppendFormatted(slot.DynamicEventId);
				handler.AppendLiteral(" state=");
				handler.AppendFormatted(slot.State);
				handler.AppendLiteral(" type=");
				handler.AppendFormatted(slot.EventType);
				handler.AppendLiteral(" ");
				handler.AppendLiteral("name=\"");
				handler.AppendFormatted(slot.Name);
				handler.AppendLiteral("\" pos=(");
				handler.AppendFormatted(Format(slot.MarkerPosition));
				handler.AppendLiteral(") icon=");
				handler.AppendFormatted(slot.MarkerIconId);
				handler.AppendLiteral(" ");
				handler.AppendLiteral("radius=");
				handler.AppendFormatted(slot.MarkerRadius, "F1");
				handler.AppendLiteral(" markerTerritory=");
				handler.AppendFormatted(slot.MarkerTerritoryTypeId);
				handler.AppendLiteral(" markerMap=");
				handler.AppendFormatted(slot.MarkerMapId);
				handler.AppendLiteral(" ");
				handler.AppendLiteral("secondsLeft=");
				handler.AppendFormatted(slot.SecondsLeft);
				handler.AppendLiteral(" staging=");
				handler.AppendFormatted(slot.StagingSecondsLeft);
				handler.AppendLiteral(" ");
				handler.AppendLiteral("start=");
				handler.AppendFormatted(slot.StartTimestamp);
				handler.AppendLiteral(" registration=");
				handler.AppendFormatted(slot.SecondsRegistrationTime);
				handler.AppendLiteral(" ");
				handler.AppendLiteral("warmup=");
				handler.AppendFormatted(slot.SecondsWarmupTime);
				handler.AppendLiteral(" duration=");
				handler.AppendFormatted(slot.SecondsDuration);
				handler.AppendLiteral(" ");
				handler.AppendLiteral("progress=");
				handler.AppendFormatted(slot.Progress);
				handler.AppendLiteral(" ");
				handler.AppendLiteral("participants=");
				handler.AppendFormatted(slot.Participants);
				handler.AppendLiteral("/");
				handler.AppendFormatted(slot.MaxParticipants);
				stringBuilder7.AppendLine(ref handler);
			}
		}
		sb.AppendLine();
		stringBuilder = sb;
		StringBuilder stringBuilder8 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(20, 1, stringBuilder);
		handler.AppendLiteral("--- FATE table: ");
		handler.AppendFormatted(snapshot.Fates.Count);
		handler.AppendLiteral(" ---");
		stringBuilder8.AppendLine(ref handler);
		foreach (NavTarget fate in snapshot.Fates)
		{
			stringBuilder = sb;
			StringBuilder stringBuilder9 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(72, 9, stringBuilder);
			handler.AppendLiteral("id=");
			handler.AppendFormatted(fate.Id);
			handler.AppendLiteral(" name=\"");
			handler.AppendFormatted(fate.Name);
			handler.AppendLiteral("\" state=");
			handler.AppendFormatted(fate.StateLabel);
			handler.AppendLiteral(" pos=(");
			handler.AppendFormatted(Format(fate.Position));
			handler.AppendLiteral(") ");
			handler.AppendLiteral("radius=");
			handler.AppendFormatted(fate.Radius, "F1");
			handler.AppendLiteral(" progress=");
			handler.AppendFormatted(fate.Progress);
			handler.AppendLiteral(" level=");
			handler.AppendFormatted(fate.Level);
			handler.AppendLiteral(" mapIcon=");
			handler.AppendFormatted(fate.MapIconId);
			handler.AppendLiteral(" ");
			handler.AppendLiteral("secondsLeft=");
			handler.AppendFormatted(fate.SecondsRemaining);
			stringBuilder9.AppendLine(ref handler);
		}
		return sb.ToString();
	}
}
