using System.Collections.Generic;

namespace EchoSim.Sim;

public sealed record SolverSlot(string Label, int MateriaSlots, IReadOnlyDictionary<SubStat, int> BaseStats, IReadOnlyDictionary<SubStat, int> Caps)
{
	public int BaseStat(SubStat stat)
	{
		return BaseStats.GetValueOrDefault(stat);
	}

	public int Cap(SubStat stat)
	{
		return Caps.GetValueOrDefault(stat);
	}
}
