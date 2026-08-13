using System;
using System.Collections.Generic;

namespace EchoSim.Sim;

public static class SubStats
{
	public static bool TryParse(string? name, out SubStat stat)
	{
		stat = SubStat.Crit;
		if (string.IsNullOrWhiteSpace(name))
		{
			return false;
		}
		if (name.Equals("SkillSpeed", StringComparison.OrdinalIgnoreCase) || name.Equals("SpellSpeed", StringComparison.OrdinalIgnoreCase))
		{
			stat = SubStat.Speed;
			return true;
		}
		return Enum.TryParse<SubStat>(name, ignoreCase: true, out stat);
	}

	public static Dictionary<SubStat, int> Parse(IReadOnlyDictionary<string, int>? stored)
	{
		Dictionary<SubStat, int> result = new Dictionary<SubStat, int>();
		if (stored == null)
		{
			return result;
		}
		foreach (var (name, value) in stored)
		{
			if (TryParse(name, out var stat))
			{
				result[stat] = result.GetValueOrDefault(stat) + value;
			}
		}
		return result;
	}
}
