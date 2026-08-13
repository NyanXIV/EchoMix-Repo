using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim;
using EchoSim.Sim.Engine;

namespace EchoSim.Game;

public static class MeldOptimiser
{
	private const double GcdTolerance = 0.0005;

	private const double TierReward = 1000.0;

	public static double DamageIndex(PlayerStats stats, AutoCritProfile profile = default(AutoCritProfile))
	{
		return GearMath.DamageIndex(stats, profile);
	}

	private static List<SolverSlot> DescribeSlots(IReadOnlyDictionary<string, uint> selection)
	{
		List<SolverSlot> slots = new List<SolverSlot>();
		foreach (KeyValuePair<string, uint> item in selection)
		{
			item.Deconstruct(out var key, out var value);
			string label = key;
			GearPiece piece = GearCatalog.ById(value);
			if ((object)piece != null)
			{
				Dictionary<SubStat, int> baseStats = new Dictionary<SubStat, int>();
				Dictionary<SubStat, int> caps = new Dictionary<SubStat, int>();
				SubStat[] values = Enum.GetValues<SubStat>();
				foreach (SubStat stat in values)
				{
					baseStats[stat] = piece.StatFor(stat);
					caps[stat] = (piece.Caps.TryGetValue(stat, out var cap) ? cap : 0);
				}
				int sockets = ((!piece.IsCustomisableRelic) ? piece.MateriaSlots : 0);
				slots.Add(new SolverSlot(label, sockets, baseStats, caps));
			}
		}
		return slots;
	}

	public static Dictionary<string, List<int>> Optimise(IReadOnlyDictionary<string, uint> selection, RelicAllocation? relic, Func<StatPreset, PlayerStats> toStats, IReadOnlyDictionary<SubStat, int>? inferredRelicStats = null, double? targetGcd = null, AutoCritProfile profile = default(AutoCritProfile))
	{
		IReadOnlyList<MateriaOption> catalogue = MateriaCatalog.All();
		if (catalogue.Count == 0)
		{
			return new Dictionary<string, List<int>>();
		}
		List<SolverSlot> slots = DescribeSlots(selection);
		List<SolverMateria> options = catalogue.Select((MateriaOption o) => new SolverMateria(o.Encoded, o.Stat, o.Value)).ToList();
		LevelStats level = LevelStats.Lv100;
		StatPreset fixedPreset = GearCatalog.ToStatPreset(selection, 110, "fixed", null, relic, inferredRelicStats);
		return MeldSolver.Solve(slots, options, Evaluate);
		double Evaluate(IReadOnlyDictionary<SubStat, int> gearTotals)
		{
			StatPreset preset = new StatPreset
			{
				Name = "candidate",
				WeaponDamage = fixedPreset.WeaponDamage,
				WeaponDelay = fixedPreset.WeaponDelay,
				MainStat = fixedPreset.MainStat,
				Crit = RelicAndBase(SubStat.Crit) + gearTotals.GetValueOrDefault(SubStat.Crit),
				Determination = RelicAndBase(SubStat.Determination) + gearTotals.GetValueOrDefault(SubStat.Determination),
				DirectHit = RelicAndBase(SubStat.DirectHit) + gearTotals.GetValueOrDefault(SubStat.DirectHit),
				SkillSpeed = RelicAndBase(SubStat.Speed) + gearTotals.GetValueOrDefault(SubStat.Speed),
				Tenacity = RelicAndBase(SubStat.Tenacity) + gearTotals.GetValueOrDefault(SubStat.Tenacity)
			};
			PlayerStats stats = toStats(preset);
			double damage = GearMath.DamageIndex(stats, profile);
			if (!targetGcd.HasValue)
			{
				return damage;
			}
			double target = targetGcd.GetValueOrDefault();
			bool reached = stats.Gcd <= target + 0.0005;
			return damage + (reached ? 1000.0 : 0.0);
		}
		int RelicAndBase(SubStat stat)
		{
			int inferred;
			int fromRelic = ((inferredRelicStats != null && inferredRelicStats.TryGetValue(stat, out inferred)) ? inferred : (relic?.ValueFor(stat) ?? 0));
			return GearMath.BaseFor(stat, level) + fromRelic;
		}
	}

	public static RelicAllocation OptimiseRelic(IReadOnlyDictionary<string, uint> selection, IReadOnlyDictionary<string, List<int>> melds, Func<StatPreset, PlayerStats> toStats, CombatRole role, AutoCritProfile profile = default(AutoCritProfile))
	{
		SubStat[] candidates = role.RelicSubstats().ToArray();
		RelicAllocation best = new RelicAllocation();
		double bestScore = double.NegativeInfinity;
		SubStat[] array = candidates;
		foreach (SubStat majorA in array)
		{
			SubStat[] array2 = candidates;
			foreach (SubStat majorB in array2)
			{
				SubStat[] array3 = candidates;
				foreach (SubStat minor in array3)
				{
					RelicAllocation allocation = new RelicAllocation
					{
						MajorA = (int)majorA,
						MajorB = (int)majorB,
						Minor = (int)minor
					};
					if (allocation.IsDistinct)
					{
						StatPreset preset = GearCatalog.ToStatPreset(selection, 110, "candidate", melds, allocation);
						double score = DamageIndex(toStats(preset), profile);
						if (score > bestScore)
						{
							bestScore = score;
							best = allocation;
						}
					}
				}
			}
		}
		return best;
	}
}
