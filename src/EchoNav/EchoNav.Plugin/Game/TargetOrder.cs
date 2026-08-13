using System.Collections.Generic;
using System.Linq;

namespace EchoNav.Game;

public sealed class TargetOrder
{
	private readonly Dictionary<string, long> firstSeen = new Dictionary<string, long>();

	private long sequence;

	public void Observe(IEnumerable<NavTarget> live)
	{
		HashSet<string> present = new HashSet<string>();
		List<NavTarget> arrived = new List<NavTarget>();
		foreach (NavTarget target in live)
		{
			present.Add(target.Key);
			if (!firstSeen.ContainsKey(target.Key))
			{
				arrived.Add(target);
			}
		}
		foreach (NavTarget target2 in arrived.OrderByDescending((NavTarget t) => t.SecondsRemaining))
		{
			firstSeen[target2.Key] = ++sequence;
		}
		if (firstSeen.Count == present.Count)
		{
			return;
		}
		foreach (string key in firstSeen.Keys.Where((string item) => !present.Contains(item)).ToList())
		{
			firstSeen.Remove(key);
		}
	}

	public long RankOf(NavTarget target)
	{
		if (!firstSeen.TryGetValue(target.Key, out var rank))
		{
			return long.MaxValue;
		}
		return rank;
	}
}
