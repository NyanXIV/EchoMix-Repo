using System;
using System.Collections.Generic;
using System.Linq;

namespace EchoSim.Sim;

public static class PotionTimings
{
	public static bool TryParse(string input, double fightDuration, out List<double> times, out string error)
	{
		times = new List<double>();
		error = string.Empty;
		if (string.IsNullOrWhiteSpace(input))
		{
			return true;
		}
		string[] array = input.Split(new char[3] { ',', ';', '/' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		foreach (string token in array)
		{
			if (!TryParseOne(token, out var seconds))
			{
				error = "Couldn't read \"" + token + "\". Use minutes, like 0, 5, 10:30.";
				return false;
			}
			times.Add(seconds);
		}
		times.Sort();
		for (int j = 1; j < times.Count; j++)
		{
			double gap = times[j] - times[j - 1];
			if (gap < 269.999999)
			{
				error = $"{Format(times[j - 1])} and {Format(times[j])} are {gap:F0}s apart - Gemdraughts share a {270.0:F0}s recast.";
				return false;
			}
		}
		int past = times.Count((double t) => t >= fightDuration);
		if (past > 0)
		{
			error = $"{past} timing(s) fall after the fight ends and will be ignored.";
		}
		return true;
	}

	private static bool TryParseOne(string token, out double seconds)
	{
		seconds = 0.0;
		int colon = token.IndexOf(':');
		if (colon < 0)
		{
			if (!double.TryParse(token, out var minutes) || minutes < 0.0)
			{
				return false;
			}
			seconds = minutes * 60.0;
			return true;
		}
		if (!int.TryParse(token.Substring(0, colon), out var m) || m < 0)
		{
			return false;
		}
		int s;
		bool flag = !int.TryParse(token.Substring(colon + 1), out s);
		if (!flag)
		{
			bool flag2 = ((s < 0 || s >= 60) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			return false;
		}
		seconds = m * 60 + s;
		return true;
	}

	public static string Format(double seconds)
	{
		return $"{(int)seconds / 60}:{(int)seconds % 60:00}";
	}

	public static string Format(IReadOnlyList<double> times)
	{
		return string.Join(", ", times.Select(Format));
	}
}
