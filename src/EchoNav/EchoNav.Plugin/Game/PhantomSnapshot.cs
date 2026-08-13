using System;
using System.Collections.Generic;

namespace EchoNav.Game;

public sealed record PhantomSnapshot
{
	public bool Available { get; init; }

	public IReadOnlyList<byte> Levels { get; init; } = Array.Empty<byte>();

	public byte CurrentJob { get; init; }

	public uint KnowledgePoints { get; init; }

	public uint KnowledgeNeeded { get; init; }

	public byte KnowledgeLevel { get; init; }

	public IReadOnlyList<byte> UnknownBytes { get; init; } = Array.Empty<byte>();

	public static PhantomSnapshot Unavailable { get; } = new PhantomSnapshot();

	public byte LevelOf(int jobId)
	{
		if (jobId < 0 || jobId >= Levels.Count)
		{
			return 0;
		}
		return Levels[jobId];
	}
}
