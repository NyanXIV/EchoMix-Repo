using System;
using System.Collections.Generic;
using System.Linq;

namespace EchoSim.Sim;

public static class MeldSolver
{
	public static Dictionary<string, List<int>> Solve(IReadOnlyList<SolverSlot> slots, IReadOnlyList<SolverMateria> options, Func<IReadOnlyDictionary<SubStat, int>, double> evaluate)
	{
		if (options.Count == 0)
		{
			return slots.ToDictionary((SolverSlot s) => s.Label, (SolverSlot s) => new List<int>());
		}
		Dictionary<int, SolverMateria> byId = options.ToDictionary((SolverMateria o) => o.Id);
		List<Dictionary<string, List<int>>> seeds = new List<Dictionary<string, List<int>>> { GreedyFill(slots, options, byId, evaluate) };
		foreach (SubStat stat in options.Select((SolverMateria o) => o.Stat).Distinct())
		{
			seeds.Add(UniformFill(slots, options, stat));
		}
		Dictionary<string, List<int>> best = null;
		double bestScore = double.NegativeInfinity;
		foreach (Dictionary<string, List<int>> seed in seeds)
		{
			Improve(slots, options, byId, evaluate, seed);
			double score = ScoreOf(seed);
			if (score > bestScore)
			{
				bestScore = score;
				best = seed;
			}
		}
		Dictionary<string, List<int>> assignment = best;
		foreach (string label in assignment.Keys.ToList())
		{
			assignment[label] = assignment[label].Where((int id) => id != 0).ToList();
		}
		return assignment;
		double ScoreOf(Dictionary<string, List<int>> a)
		{
			return evaluate(GearTotals(slots, a, byId));
		}
	}

	private static Dictionary<string, List<int>> UniformFill(IReadOnlyList<SolverSlot> slots, IReadOnlyList<SolverMateria> options, SubStat stat)
	{
		SolverMateria best = (from o in options
			where o.Stat == stat
			orderby o.Value descending
			select o).First();
		return slots.ToDictionary((SolverSlot s) => s.Label, (SolverSlot s) => Enumerable.Repeat(best.Id, s.MateriaSlots).ToList());
	}

	private static Dictionary<string, List<int>> GreedyFill(IReadOnlyList<SolverSlot> slots, IReadOnlyList<SolverMateria> options, IReadOnlyDictionary<int, SolverMateria> byId, Func<IReadOnlyDictionary<SubStat, int>, double> evaluate)
	{
		Dictionary<string, List<int>> assignment = slots.ToDictionary((SolverSlot solverSlot) => solverSlot.Label, (SolverSlot solverSlot) => Enumerable.Repeat(0, solverSlot.MateriaSlots).ToList());
		double current = Score();
		List<(string, int)> open = slots.SelectMany((SolverSlot solverSlot) => from i in Enumerable.Range(0, solverSlot.MateriaSlots)
			select (Label: solverSlot.Label, Index: i)).ToList();
		while (open.Count > 0)
		{
			double bestGain = 0.0;
			int bestSlot = -1;
			int bestOption = 0;
			for (int s = 0; s < open.Count; s++)
			{
				(string, int) tuple = open[s];
				string label = tuple.Item1;
				int index = tuple.Item2;
				int original = assignment[label][index];
				foreach (SolverMateria option in options)
				{
					assignment[label][index] = option.Id;
					double gain = Score() - current;
					assignment[label][index] = original;
					if (gain > bestGain)
					{
						bestGain = gain;
						bestSlot = s;
						bestOption = option.Id;
					}
				}
			}
			if (bestSlot < 0)
			{
				break;
			}
			(string, int) chosen = open[bestSlot];
			assignment[chosen.Item1][chosen.Item2] = bestOption;
			current = Score();
			open.RemoveAt(bestSlot);
		}
		return assignment;
		double Score()
		{
			return evaluate(GearTotals(slots, assignment, byId));
		}
	}

	private static void Improve(IReadOnlyList<SolverSlot> slots, IReadOnlyList<SolverMateria> options, IReadOnlyDictionary<int, SolverMateria> byId, Func<IReadOnlyDictionary<SubStat, int>, double> evaluate, Dictionary<string, List<int>> assignment)
	{
		for (int pass = 0; pass < 12; pass++)
		{
			bool improved = false;
			foreach (SolverSlot slot in slots)
			{
				List<int> list = assignment[slot.Label];
				for (int i = 0; i < list.Count; i++)
				{
					int original = list[i];
					int bestChoice = original;
					double bestScore = Score();
					foreach (int candidate in options.Select((SolverMateria o) => o.Id).Append(0))
					{
						if (candidate != original)
						{
							list[i] = candidate;
							double score = Score();
							if (score > bestScore)
							{
								bestScore = score;
								bestChoice = candidate;
							}
						}
					}
					list[i] = bestChoice;
					if (bestChoice != original)
					{
						improved = true;
					}
				}
			}
			if (!improved)
			{
				break;
			}
		}
		double Score()
		{
			return evaluate(GearTotals(slots, assignment, byId));
		}
	}

	public static Dictionary<SubStat, int> GearTotals(IReadOnlyList<SolverSlot> slots, IReadOnlyDictionary<string, List<int>> assignment, IReadOnlyDictionary<int, SolverMateria> byId)
	{
		Dictionary<SubStat, int> totals = new Dictionary<SubStat, int>();
		SubStat[] values = Enum.GetValues<SubStat>();
		foreach (SubStat stat in values)
		{
			totals[stat] = 0;
		}
		foreach (SolverSlot slot in slots)
		{
			Dictionary<SubStat, int> melded = new Dictionary<SubStat, int>();
			if (assignment.TryGetValue(slot.Label, out List<int> ids))
			{
				foreach (int id in ids)
				{
					if (id != 0 && byId.TryGetValue(id, out var materia))
					{
						melded[materia.Stat] = melded.GetValueOrDefault(materia.Stat) + materia.Value;
					}
				}
			}
			values = Enum.GetValues<SubStat>();
			foreach (SubStat stat2 in values)
			{
				totals[stat2] += GearMath.EffectiveSubstat(slot.BaseStat(stat2), melded.GetValueOrDefault(stat2), slot.Cap(stat2));
			}
		}
		return totals;
	}
}
