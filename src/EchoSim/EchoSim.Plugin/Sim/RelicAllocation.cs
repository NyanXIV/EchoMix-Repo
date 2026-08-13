using System;
using System.Collections.Generic;
using System.Linq;

namespace EchoSim.Sim;

public sealed class RelicAllocation
{
	public int MajorA { get; set; } = -1;

	public int MajorB { get; set; } = -1;

	public int Minor { get; set; } = -1;

	public bool AnySet
	{
		get
		{
			if (MajorA < 0 && MajorB < 0)
			{
				return Minor >= 0;
			}
			return true;
		}
	}

	public bool IsComplete
	{
		get
		{
			if (MajorA >= 0 && MajorB >= 0)
			{
				return Minor >= 0;
			}
			return false;
		}
	}

	public bool IsDistinct
	{
		get
		{
			List<SubStat> set = (from e in Entries()
				select e.Stat).ToList();
			return set.Count == set.Distinct().Count();
		}
	}

	public static int MajorValue(RelicSlot slot)
	{
		return slot switch
		{
			RelicSlot.TwoHand => 447, 
			RelicSlot.OneHand => 319, 
			_ => 128, 
		};
	}

	public static int MinorValue(RelicSlot slot)
	{
		return slot switch
		{
			RelicSlot.TwoHand => 108, 
			RelicSlot.OneHand => 76, 
			_ => 32, 
		};
	}

	public int ValueFor(SubStat stat, RelicSlot slot = RelicSlot.TwoHand)
	{
		int value = 0;
		if (MajorA == (int)stat)
		{
			value += MajorValue(slot);
		}
		if (MajorB == (int)stat)
		{
			value += MajorValue(slot);
		}
		if (Minor == (int)stat)
		{
			value += MinorValue(slot);
		}
		return value;
	}

	public IEnumerable<(SubStat Stat, int Value)> Entries(RelicSlot slot = RelicSlot.TwoHand)
	{
		if (MajorA >= 0)
		{
			yield return (Stat: (SubStat)MajorA, Value: MajorValue(slot));
		}
		if (MajorB >= 0)
		{
			yield return (Stat: (SubStat)MajorB, Value: MajorValue(slot));
		}
		if (Minor >= 0)
		{
			yield return (Stat: (SubStat)Minor, Value: MinorValue(slot));
		}
	}

	public RelicAllocation Clone()
	{
		return new RelicAllocation
		{
			MajorA = MajorA,
			MajorB = MajorB,
			Minor = Minor
		};
	}

	public Dictionary<SubStat, int> ToSubstats(RelicSlot slot = RelicSlot.TwoHand)
	{
		Dictionary<SubStat, int> result = new Dictionary<SubStat, int>();
		foreach (var item in Entries(slot))
		{
			SubStat stat = item.Stat;
			int value = item.Value;
			result[stat] = result.GetValueOrDefault(stat) + value;
		}
		return result;
	}

	public static Dictionary<SubStat, int> Delta(IReadOnlyDictionary<SubStat, int>? from, IReadOnlyDictionary<SubStat, int>? to)
	{
		Dictionary<SubStat, int> result = new Dictionary<SubStat, int>();
		SubStat[] values = Enum.GetValues<SubStat>();
		foreach (SubStat stat in values)
		{
			int change = (to?.GetValueOrDefault(stat) ?? 0) - (from?.GetValueOrDefault(stat) ?? 0);
			if (change != 0)
			{
				result[stat] = change;
			}
		}
		return result;
	}

	public static string Describe(IReadOnlyDictionary<SubStat, int>? substats, Func<SubStat, string>? label = null)
	{
		if (substats == null || substats.Count == 0)
		{
			return string.Empty;
		}
		if (label == null)
		{
			label = FoodDef.Label;
		}
		return string.Join(", ", from kv in substats
			where kv.Value != 0
			orderby kv.Value descending, kv.Key
			select $"+{kv.Value} {label(kv.Key)}");
	}

	public void Clear()
	{
		MajorA = -1;
		MajorB = -1;
		Minor = -1;
	}
}
