using System;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.System.String;

namespace EchoNav.Game;

public sealed class DynamicEventReader
{
	private const byte ForkedTowerEventType = 4;

	private const long PlausibleSlackSeconds = 120L;

	private const long FallbackStagingWindowSeconds = 900L;

	private static readonly int RegistrationOffset = OffsetOf("SecondsRegistrationTime");

	private static readonly int WarmupOffset = OffsetOf("SecondsWarmupTime");

	private static int OffsetOf(string field)
	{
		int num = typeof(DynamicEvent).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)?.GetCustomAttribute<FieldOffsetAttribute>()?.Value ?? (-1);
		if (num < 0)
		{
			Plugin.Log.Warning("[EchoNav] DynamicEvent." + field + " not found - staging countdowns fall back to a default window", Array.Empty<object>());
		}
		return num;
	}

	private unsafe static uint ReadUInt(ref DynamicEvent ev, int offset)
	{
		if (offset >= 0)
		{
			return *(uint*)((byte*)Unsafe.AsPointer(in ev) + offset);
		}
		return 0u;
	}

	private static long StagingSecondsLeft(ref DynamicEvent ev)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Invalid comparison between Unknown and I4
		DynamicEventState state = ev.State;
		if (state - 1 > 1)
		{
			return 0L;
		}
		if (ev.StartTimestamp <= 0)
		{
			return 0L;
		}
		long remaining = ev.StartTimestamp - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		if (remaining <= 0)
		{
			return 0L;
		}
		long window = (long)ReadUInt(ref ev, RegistrationOffset) + (long)ReadUInt(ref ev, WarmupOffset);
		if (window <= 0)
		{
			window = 900L;
		}
		if (remaining > window + 120)
		{
			return 0L;
		}
		return remaining;
	}

	private static string LabelForEventType(byte eventType)
	{
		return eventType switch
		{
			1 => "Critical Encounter", 
			4 => "Forked Tower", 
			_ => "Encounter", 
		};
	}

	public unsafe DynamicEventReadResult Read(uint currentTerritory)
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Invalid comparison between Unknown and I4
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_0190: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_0279: Unknown result type (might be due to invalid IL or missing references)
		DynamicEventContainer* container = DynamicEventContainer.GetInstance();
		if (container == null)
		{
			return DynamicEventReadResult.NotFound;
		}
		List<NavTarget> targets = new List<NavTarget>();
		List<DynamicEventRaw> raw = new List<DynamicEventRaw>();
		Span<DynamicEvent> events = ((DynamicEventContainer)container).Events;
		for (int i = 0; i < events.Length; i++)
		{
			ref DynamicEvent ev = ref events[i];
			MapMarkerData marker = ev.MapMarker;
			string name = ((object)Unsafe.As<Utf8String, Utf8String>(ref ev.Name)/*cast due to constrained. prefix*/).ToString();
			long staging = StagingSecondsLeft(ref ev);
			raw.Add(new DynamicEventRaw
			{
				StartTimestamp = ev.StartTimestamp,
				SecondsRegistrationTime = ReadUInt(ref ev, RegistrationOffset),
				SecondsWarmupTime = ReadUInt(ref ev, WarmupOffset),
				SecondsDuration = ev.SecondsDuration,
				StagingSecondsLeft = staging,
				Slot = i,
				DynamicEventId = ev.DynamicEventId,
				State = ((object)Unsafe.As<DynamicEventState, DynamicEventState>(ref ev.State)/*cast due to constrained. prefix*/).ToString(),
				EventType = ev.EventType,
				Name = name,
				MarkerPosition = marker.Position,
				MarkerIconId = marker.IconId,
				MarkerRadius = marker.Radius,
				MarkerTerritoryTypeId = marker.TerritoryTypeId,
				MarkerMapId = marker.MapId,
				SecondsLeft = ev.SecondsLeft,
				Progress = ev.Progress,
				Participants = ev.Participants,
				MaxParticipants = ev.MaxParticipants
			});
			if (!string.IsNullOrEmpty(name) && !(marker.Position == Vector3.Zero) && (marker.TerritoryTypeId == 0 || marker.TerritoryTypeId == currentTerritory))
			{
				bool dormant = (int)ev.State == 0;
				targets.Add(new NavTarget
				{
					Kind = NavTargetKind.CriticalEncounter,
					Id = ev.DynamicEventId,
					Name = name,
					TypeLabel = LabelForEventType(ev.EventType),
					IsForkedTower = (ev.EventType == 4),
					IsDormant = dormant,
					Position = marker.Position,
					Radius = ((marker.Radius > 1f) ? marker.Radius : 15f),
					Progress = ev.Progress,
					SecondsRemaining = ((staging > 0) ? staging : ev.SecondsLeft),
					IsStaging = (staging > 0),
					StateLabel = ((object)Unsafe.As<DynamicEventState, DynamicEventState>(ref ev.State)/*cast due to constrained. prefix*/).ToString(),
					IsEngageable = !dormant,
					MapIconId = marker.IconId,
					Participants = ev.Participants,
					MaxParticipants = ev.MaxParticipants
				});
			}
		}
		return new DynamicEventReadResult
		{
			ContainerFound = true,
			CurrentEventId = ((DynamicEventContainer)container).CurrentEventId,
			CurrentEventIndex = ((DynamicEventContainer)container).CurrentEventIndex,
			Targets = targets,
			RawSlots = raw
		};
	}
}
