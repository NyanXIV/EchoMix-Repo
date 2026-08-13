using System.Collections.Generic;
using EchoMix.AudioHost.Audio;
using EchoMix.Shared;

namespace EchoMix.AudioHost.Playlists;

public sealed class DeckQueueManager
{
	private bool autoplayEnabledA = true;

	private bool autoplayEnabledB = true;

	public List<Track> QueueA { get; } = new List<Track>();

	public List<Track> QueueB { get; } = new List<Track>();

	private List<Track> QueueFor(DeckId id)
	{
		if (id != DeckId.A)
		{
			return QueueB;
		}
		return QueueA;
	}

	public bool IsAutoplayEnabled(DeckId id)
	{
		if (id != DeckId.A)
		{
			return autoplayEnabledB;
		}
		return autoplayEnabledA;
	}

	public void SetAutoplayEnabled(DeckId id, bool enabled)
	{
		if (id == DeckId.A)
		{
			autoplayEnabledA = enabled;
		}
		else
		{
			autoplayEnabledB = enabled;
		}
	}

	public void Assign(DeckId id, Track track)
	{
		QueueFor(id).Add(track);
	}

	public void RemoveAt(DeckId id, int index)
	{
		List<Track> queue = QueueFor(id);
		if (index >= 0 && index < queue.Count)
		{
			queue.RemoveAt(index);
		}
	}

	public bool Pump(DeckEngine deck, DeckId id)
	{
		if (deck.HasTrack && !deck.HasEnded)
		{
			return false;
		}
		List<Track> queue = QueueFor(id);
		if (queue.Count == 0)
		{
			if (deck.HasEnded)
			{
				deck.Unload();
				return true;
			}
			return false;
		}
		Track next = queue[0];
		queue.RemoveAt(0);
		deck.LoadTrack(next.FilePath, next.Title, next.Bpm, next.BeatGridOffsetSeconds);
		deck.Trim = next.Gain;
		if (IsAutoplayEnabled(id))
		{
			deck.Play();
		}
		return true;
	}
}
