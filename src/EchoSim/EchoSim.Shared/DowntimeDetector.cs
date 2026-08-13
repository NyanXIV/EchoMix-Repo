using System.Collections.Generic;
using System.Linq;

namespace EchoSim.Shared;

public static class DowntimeDetector
{
	public const double DefaultGapSeconds = 4.0;

	public static List<LogDowntime> Windows(IEnumerable<DamageHit> hits, double duration, double gapSeconds = 4.0)
	{
		List<LogDowntime> windows = new List<LogDowntime>();
		List<double> times = (from h in hits
			where h.Time >= 0.0 && h.Time <= duration
			select h.Time into t
			orderby t
			select t).ToList();
		for (int i = 1; i < times.Count; i++)
		{
			if (times[i] - times[i - 1] >= gapSeconds)
			{
				windows.Add(new LogDowntime
				{
					Start = times[i - 1],
					End = times[i]
				});
			}
		}
		return windows;
	}
}
