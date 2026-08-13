using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim;
using EchoSim.Sim.Engine;
using EchoSim.Sim.Jobs;

namespace EchoSim.Game;

public static class GearDiff
{
	public static List<SlotDiff> Compare(IReadOnlyDictionary<string, uint> fromGear, IReadOnlyDictionary<string, List<int>> fromMelds, IReadOnlyDictionary<string, uint> toGear, IReadOnlyDictionary<string, List<int>> toMelds, IReadOnlyDictionary<SubStat, int>? fromRelic = null, IReadOnlyDictionary<SubStat, int>? toRelic = null)
	{
		List<SlotDiff> diffs = new List<SlotDiff>();
		string weaponLabel = GearCatalog.Label(GearSlot.Weapon);
		GearSlot[] values = Enum.GetValues<GearSlot>();
		for (int i = 0; i < values.Length; i++)
		{
			string label = GearCatalog.Label(values[i]);
			bool isWeapon = label == weaponLabel;
			diffs.Add(new SlotDiff
			{
				Slot = label,
				From = GearCatalog.ById(fromGear.GetValueOrDefault(label)),
				To = GearCatalog.ById(toGear.GetValueOrDefault(label)),
				FromMelds = Describe(fromMelds.GetValueOrDefault(label)),
				ToMelds = Describe(toMelds.GetValueOrDefault(label)),
				FromRelic = (isWeapon ? DescribeRelic(fromRelic) : string.Empty),
				ToRelic = (isWeapon ? DescribeRelic(toRelic) : string.Empty)
			});
		}
		return diffs;
	}

	public static string DescribeRelic(IReadOnlyDictionary<SubStat, int>? substats)
	{
		return RelicAllocation.Describe(substats, GearCatalog.StatLabel);
	}

	public static string Describe(IReadOnlyList<int>? melds)
	{
		if (melds == null || melds.Count == 0)
		{
			return string.Empty;
		}
		Dictionary<SubStat, int> counts = new Dictionary<SubStat, int>();
		foreach (int meld in melds)
		{
			MateriaOption? materiaOption = MateriaCatalog.Decode(meld);
			if (materiaOption.HasValue)
			{
				MateriaOption option = materiaOption.GetValueOrDefault();
				counts[option.Stat] = counts.GetValueOrDefault(option.Stat) + 1;
			}
		}
		return string.Join(", ", from kv in counts
			orderby kv.Key
			select $"{kv.Value}x {GearCatalog.StatLabel(kv.Key)}");
	}

	public static List<StatDiff> CompareStats(StatPreset from, StatPreset to)
	{
		CombatRole role = JobRegistry.ForOrDefault(GearCatalog.ActiveJob).CreateSim().Role;
		List<StatDiff> rows = new List<StatDiff>
		{
			new StatDiff("Weapon Damage", from.WeaponDamage, to.WeaponDamage),
			new StatDiff(GearCatalog.MainStatName, from.MainStat, to.MainStat),
			new StatDiff("Critical Hit", from.Crit, to.Crit),
			new StatDiff("Determination", from.Determination, to.Determination),
			new StatDiff("Direct Hit", from.DirectHit, to.DirectHit),
			new StatDiff(GearCatalog.SpeedStatName, from.SkillSpeed, to.SkillSpeed)
		};
		if (role.UsesTenacity())
		{
			rows.Add(new StatDiff("Tenacity", from.Tenacity, to.Tenacity));
		}
		if (role.UsesPiety())
		{
			rows.Add(new StatDiff("Piety", from.Piety, to.Piety));
		}
		return rows;
	}
}
