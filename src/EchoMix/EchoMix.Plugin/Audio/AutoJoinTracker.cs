using System;
using System.Collections.Generic;
using EchoMix.Shared;

namespace EchoMix.Plugin.Audio;

public sealed class AutoJoinTracker
{
	private readonly ProximityTracker proximityTracker;

	private readonly Dictionary<string, float> manualLeaveCooldowns = new Dictionary<string, float>();

	private float scanAccumulator;

	private string? autoJoinedRoomCode;

	private float leaveGraceElapsedSeconds;

	private string? pendingJoinRoomCode;

	private float pendingJoinElapsedSeconds;

	private string? pendingSwitchRoomCode;

	private float pendingSwitchElapsedSeconds;

	private string? pendingSwitchTarget;

	public string? AutoJoinedRoomCode => autoJoinedRoomCode;

	public float AutoJoinedScore { get; private set; }

	public string? BestCandidateRoomCode { get; private set; }

	public float BestCandidateScore { get; private set; }

	public int TrackedCandidateCount { get; private set; }

	public string? PendingJoinRoomCode => pendingJoinRoomCode;

	public float JoinDwellRemainingSeconds
	{
		get
		{
			if (pendingJoinRoomCode == null)
			{
				return 0f;
			}
			return MathF.Max(0f, 2.5f - pendingJoinElapsedSeconds);
		}
	}

	public string? PendingSwitchRoomCode => pendingSwitchRoomCode;

	public float SwitchDwellRemainingSeconds
	{
		get
		{
			if (pendingSwitchRoomCode == null)
			{
				return 0f;
			}
			return MathF.Max(0f, 5f - pendingSwitchElapsedSeconds);
		}
	}

	public int SuppressedCandidateCount { get; private set; }

	public AutoJoinTracker(ProximityTracker proximityTracker)
	{
		this.proximityTracker = proximityTracker;
	}

	public AutoJoinDecision Tick(Configuration config, BroadcastStatusMessage broadcast, PublicShowsSnapshotMessage? publicShows, float deltaSeconds)
	{
		DecayManualLeaveCooldowns(deltaSeconds);
		if (!config.ListenerAutoJoinNearbyShows)
		{
			Reset();
			return AutoJoinDecision.None;
		}
		if (pendingSwitchTarget != null)
		{
			if (broadcast.IsListening)
			{
				return AutoJoinDecision.None;
			}
			string target = pendingSwitchTarget;
			pendingSwitchTarget = null;
			autoJoinedRoomCode = target;
			return AutoJoinDecision.Join(target);
		}
		if (autoJoinedRoomCode == null && broadcast.IsListening && broadcast.RoomCode != null && broadcast.IsProximityAudio)
		{
			autoJoinedRoomCode = broadcast.RoomCode;
		}
		if (autoJoinedRoomCode != null && (!broadcast.IsListening || broadcast.RoomCode != autoJoinedRoomCode))
		{
			Reset();
		}
		scanAccumulator += deltaSeconds;
		if (scanAccumulator < 0.5f)
		{
			return AutoJoinDecision.None;
		}
		scanAccumulator -= 0.5f;
		ScoreCandidates(publicShows);
		if (autoJoinedRoomCode != null)
		{
			return EvaluateSwitchOrLeave(broadcast);
		}
		return EvaluateJoin();
	}

	public void NotifyManualLeave(string roomCode)
	{
		manualLeaveCooldowns[roomCode] = 90f;
		if (autoJoinedRoomCode == roomCode)
		{
			Reset();
		}
	}

	private void ScoreCandidates(PublicShowsSnapshotMessage? publicShows)
	{
		BestCandidateRoomCode = null;
		BestCandidateScore = 0f;
		int trackedCount = 0;
		int suppressedCount = 0;
		if (publicShows != null)
		{
			foreach (PublicShowEntryDto show in publicShows.Shows)
			{
				if (!show.IsVenueShow || string.IsNullOrEmpty(show.HostCharacterName) || show.ProximityRange <= 0f || show.HasPassword)
				{
					continue;
				}
				if (manualLeaveCooldowns.ContainsKey(show.RoomCode))
				{
					suppressedCount++;
					continue;
				}
				trackedCount++;
				float score = proximityTracker.ComputeVolume(show.HostCharacterName, show.ProximityRange);
				if (score > BestCandidateScore)
				{
					BestCandidateScore = score;
					BestCandidateRoomCode = show.RoomCode;
				}
			}
		}
		TrackedCandidateCount = trackedCount;
		SuppressedCandidateCount = suppressedCount;
	}

	private AutoJoinDecision EvaluateJoin()
	{
		if (BestCandidateRoomCode == null || BestCandidateScore < 0.05f)
		{
			pendingJoinRoomCode = null;
			pendingJoinElapsedSeconds = 0f;
			return AutoJoinDecision.None;
		}
		if (pendingJoinRoomCode != BestCandidateRoomCode)
		{
			pendingJoinRoomCode = BestCandidateRoomCode;
			pendingJoinElapsedSeconds = 0f;
		}
		pendingJoinElapsedSeconds += 0.5f;
		if (pendingJoinElapsedSeconds < 2.5f)
		{
			return AutoJoinDecision.None;
		}
		string target = pendingJoinRoomCode;
		pendingJoinRoomCode = null;
		pendingJoinElapsedSeconds = 0f;
		autoJoinedRoomCode = target;
		return AutoJoinDecision.Join(target);
	}

	private AutoJoinDecision EvaluateSwitchOrLeave(BroadcastStatusMessage broadcast)
	{
		float joinedScore = (AutoJoinedScore = (broadcast.IsProximityAudio ? proximityTracker.ComputeVolume(broadcast.HostCharacterName, broadcast.ProximityRange) : 0f));
		if (joinedScore < 0.05f)
		{
			pendingSwitchRoomCode = null;
			pendingSwitchElapsedSeconds = 0f;
			leaveGraceElapsedSeconds += 0.5f;
			if (leaveGraceElapsedSeconds < 6f)
			{
				return AutoJoinDecision.None;
			}
			Reset();
			return AutoJoinDecision.Leave;
		}
		leaveGraceElapsedSeconds = 0f;
		string switchTarget = ((BestCandidateRoomCode != null && BestCandidateRoomCode != autoJoinedRoomCode && BestCandidateScore >= joinedScore * 1.2f) ? BestCandidateRoomCode : null);
		if (switchTarget == null)
		{
			pendingSwitchRoomCode = null;
			pendingSwitchElapsedSeconds = 0f;
			return AutoJoinDecision.None;
		}
		if (pendingSwitchRoomCode != switchTarget)
		{
			pendingSwitchRoomCode = switchTarget;
			pendingSwitchElapsedSeconds = 0f;
		}
		pendingSwitchElapsedSeconds += 0.5f;
		if (pendingSwitchElapsedSeconds < 5f)
		{
			return AutoJoinDecision.None;
		}
		pendingSwitchRoomCode = null;
		pendingSwitchElapsedSeconds = 0f;
		pendingSwitchTarget = switchTarget;
		autoJoinedRoomCode = null;
		return AutoJoinDecision.SwitchTo(switchTarget);
	}

	private void DecayManualLeaveCooldowns(float deltaSeconds)
	{
		if (manualLeaveCooldowns.Count == 0)
		{
			return;
		}
		List<string> expired = null;
		foreach (KeyValuePair<string, float> pair in manualLeaveCooldowns)
		{
			float remaining = pair.Value - deltaSeconds;
			if (remaining <= 0f)
			{
				(expired ?? (expired = new List<string>())).Add(pair.Key);
			}
			else
			{
				manualLeaveCooldowns[pair.Key] = remaining;
			}
		}
		if (expired == null)
		{
			return;
		}
		foreach (string key in expired)
		{
			manualLeaveCooldowns.Remove(key);
		}
	}

	private void Reset()
	{
		autoJoinedRoomCode = null;
		AutoJoinedScore = 0f;
		leaveGraceElapsedSeconds = 0f;
		pendingJoinRoomCode = null;
		pendingJoinElapsedSeconds = 0f;
		pendingSwitchRoomCode = null;
		pendingSwitchElapsedSeconds = 0f;
		pendingSwitchTarget = null;
	}
}
