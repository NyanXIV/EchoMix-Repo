using System;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.Interop;
using FFXIVClientStructs.STD;

namespace EchoNav.Game;

public sealed class InstanceReader
{
	private uint lastTerritory;

	public long DirectorStart { get; private set; }

	public int DirectorCount { get; private set; }

	public string Source { get; private set; } = "not read";

	public int Changes { get; private set; }

	public uint PublicInstanceId { get; private set; }

	public void Tick(uint territory)
	{
		if (territory != lastTerritory)
		{
			lastTerritory = territory;
			DirectorStart = 0L;
			Changes = 0;
		}
		PublicInstanceId = ReadPublicInstance();
		(long Start, int Count, string Source) tuple = ReadDirector();
		long start = tuple.Start;
		int count = tuple.Count;
		string source = tuple.Source;
		DirectorCount = count;
		Source = source;
		if (start != DirectorStart)
		{
			if (DirectorStart != 0L)
			{
				Changes++;
			}
			DirectorStart = start;
		}
	}

	private unsafe static (long Start, int Count, string Source) ReadDirector()
	{
		try
		{
			EventFramework* framework = EventFramework.Instance();
			if (framework == null)
			{
				return (Start: 0L, Count: 0, Source: "no event framework");
			}
			ref StdVector<Pointer<Director>> list = ref ((DirectorModule)(&((EventFramework)framework).DirectorModule)).DirectorList;
			int count = (int)list.LongCount;
			long oldest = 0L;
			for (int i = 0; i < count; i++)
			{
				Director* director = list[i].Value;
				if (director != null)
				{
					long start = ((Director)director).DirectorStartTimestamp;
					if (start > 0 && (oldest == 0L || start < oldest))
					{
						oldest = start;
					}
				}
			}
			if (oldest > 0)
			{
				return (Start: oldest, Count: count, Source: "oldest director");
			}
			PublicContentDirector* publicContent = ((EventFramework)framework).GetPublicContentDirector();
			if (publicContent != null && ((PublicContentDirector)publicContent).DirectorStartTimestamp > 0)
			{
				return (Start: ((PublicContentDirector)publicContent).DirectorStartTimestamp, Count: count, Source: "public");
			}
			ContentDirector* active = ((DirectorModule)(&((EventFramework)framework).DirectorModule)).ActiveContentDirector;
			if (active != null && ((ContentDirector)active).DirectorStartTimestamp > 0)
			{
				return (Start: ((ContentDirector)active).DirectorStartTimestamp, Count: count, Source: "active");
			}
			return (Start: 0L, Count: count, Source: "none");
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, "[EchoNav] Could not read the content director", Array.Empty<object>());
			return (Start: 0L, Count: 0, Source: "threw");
		}
	}

	private unsafe static uint ReadPublicInstance()
	{
		try
		{
			UIState* state = UIState.Instance();
			return (state != null) ? ((PublicInstance)(&((UIState)state).PublicInstance)).InstanceId : 0u;
		}
		catch
		{
			return 0u;
		}
	}
}
