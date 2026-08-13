using System;
using System.Collections.Generic;
using System.Linq;

namespace EchoSim.Sim.Validation;

public static class GearValidator
{
	public static List<Finding> Validate(GearSetup setup)
	{
		List<Finding> findings = new List<Finding>();
		if (setup.Slots.Count == 0 || setup.Slots.All((GearSlotSetup s) => s.IsEmpty))
		{
			findings.Add(new Finding(Severity.Info, "no-gear", "No gear selected yet - read your equipped set, or start from Current BIS."));
			return findings;
		}
		CheckSlotsFilled(setup, findings);
		CheckWeapon(setup, findings);
		CheckDuplicateUniques(setup, findings);
		CheckMeldCounts(setup, findings);
		CheckCapsArePossible(setup, findings);
		CheckOvercappedMelds(setup, findings);
		CheckWastedStats(setup, findings);
		CheckRelic(setup, findings);
		Summarise(setup, findings);
		return findings;
	}

	private static void CheckSlotsFilled(GearSetup setup, List<Finding> f)
	{
		List<string> empty = (from s in setup.Slots
			where s.IsEmpty
			select s.SlotName).ToList();
		if (empty.Count > 0)
		{
			f.Add(new Finding(Severity.Warning, "empty-slot", $"{empty.Count} slot(s) empty: {string.Join(", ", empty)}."));
		}
	}

	private static void CheckWeapon(GearSetup setup, List<Finding> f)
	{
		if ((object)setup.Slots.FirstOrDefault((GearSlotSetup s) => s.WeaponDamage > 0) == null)
		{
			f.Add(new Finding(Severity.Error, "no-weapon", "No weapon - weapon damage is the single largest term in the damage formula, so the result is meaningless without one."));
		}
	}

	private static void CheckDuplicateUniques(GearSetup setup, List<Finding> f)
	{
		foreach (IGrouping<uint, GearSlotSetup> group in from s in setup.Slots
			where !s.IsEmpty && s.IsUnique
			group s by s.ItemId into g
			where g.Count() > 1
			select g)
		{
			f.Add(new Finding(Severity.Error, "duplicate-unique", $"{group.First().ItemName} is unique but equipped in {group.Count()} slots ({string.Join(", ", group.Select((GearSlotSetup s) => s.SlotName))})."));
		}
	}

	private static void CheckMeldCounts(GearSetup setup, List<Finding> f)
	{
		foreach (GearSlotSetup slot in setup.Slots)
		{
			if (!slot.IsEmpty && slot.Melds.Count > slot.MeldCapacity)
			{
				f.Add(new Finding(Severity.Error, "too-many-melds", $"{slot.ItemName} has {slot.Melds.Count} materia but can hold only {slot.MeldCapacity}.", slot.SlotName));
			}
		}
	}

	private static void CheckCapsArePossible(GearSetup setup, List<Finding> f)
	{
		foreach (GearSlotSetup slot in setup.Slots)
		{
			if (slot.IsEmpty)
			{
				continue;
			}
			if (slot.MateriaSlots > 0 && slot.Caps.Count == 0)
			{
				f.Add(new Finding(Severity.Error, "no-caps", $"{slot.ItemName} offers {slot.MateriaSlots} materia slot(s) but EchoSim couldn't work out its stat caps. " + "Melds there would be treated as uncapped.", slot.SlotName));
			}
			SubStat[] values = Enum.GetValues<SubStat>();
			foreach (SubStat stat in values)
			{
				int onItem = slot.BaseStat(stat);
				int cap = slot.Cap(stat);
				if (onItem > 0 && cap > 0 && cap != int.MaxValue && onItem > cap)
				{
					f.Add(new Finding(Severity.Error, "impossible-cap", $"{slot.ItemName} has {onItem} {SpeedAware(setup, stat)} but EchoSim computed a cap of {cap}. " + "That can't be right - the cap maths is wrong, not your gear.", slot.SlotName));
				}
			}
		}
	}

	private static void CheckOvercappedMelds(GearSetup setup, List<Finding> f)
	{
		int totalWasted = 0;
		foreach (GearSlotSetup slot in setup.Slots)
		{
			if (slot.IsEmpty)
			{
				continue;
			}
			SubStat[] values = Enum.GetValues<SubStat>();
			foreach (SubStat stat in values)
			{
				int melded = slot.MeldedTotal(stat);
				if (melded != 0)
				{
					int combined = slot.BaseStat(stat) + melded;
					int cap = slot.Cap(stat);
					if (combined > cap)
					{
						int wasted = combined - cap;
						totalWasted += wasted;
						f.Add(new Finding(Severity.Warning, "overcapped-meld", $"{slot.ItemName} is over its {SpeedAware(setup, stat)} cap - {wasted} points of materia are doing nothing.", slot.SlotName));
					}
				}
			}
		}
		if (totalWasted > 0)
		{
			f.Add(new Finding(Severity.Info, "overcapped-meld", $"{totalWasted} total substat points lost to caps."));
		}
	}

	private static string SpeedAware(GearSetup setup, SubStat stat)
	{
		if (stat != SubStat.Speed)
		{
			return FoodDef.Label(stat);
		}
		return setup.SpeedStatLabel;
	}

	private static void CheckWastedStats(GearSetup setup, List<Finding> f)
	{
		foreach (SubStat stat in setup.UselessStats)
		{
			int count = setup.Slots.Sum((GearSlotSetup s) => s.Melds.Count((MeldInfo m) => m.Stat == stat));
			if (count > 0)
			{
				f.Add(new Finding(Severity.Warning, "useless-meld", $"{count} {Label(stat)} materia melded - it does nothing for {setup.JobName}."));
			}
		}
		foreach (SubStat stat2 in setup.AvoidedStats)
		{
			int count2 = setup.Slots.Sum((GearSlotSetup s) => s.Melds.Count((MeldInfo m) => m.Stat == stat2));
			if (count2 > 0)
			{
				f.Add((stat2 == SubStat.Speed) ? new Finding(Severity.Info, "avoided-meld", $"{count2} {Label(stat2)} materia melded. For pure damage {setup.JobName} ranks it last, " + "but a speed tier also buys cast-lock and cooldown alignment this simulation doesn't measure - so this is a note, not a mistake.") : new Finding(Severity.Warning, "avoided-meld", $"{count2} {Label(stat2)} materia melded - {setup.JobName} treats it as the lowest-value substat."));
			}
		}
		string Label(SubStat stat3)
		{
			return SpeedAware(setup, stat3);
		}
	}

	private static void CheckRelic(GearSetup setup, List<Finding> f)
	{
		List<GearSlotSetup> relics = setup.Slots.Where((GearSlotSetup s) => s.IsRelic && !s.IsEmpty).ToList();
		GearSlotSetup primary = relics.OrderByDescending((GearSlotSetup s) => s.RelicStats.Count).FirstOrDefault();
		foreach (GearSlotSetup slot in relics.Where((GearSlotSetup s) => s == primary))
		{
			if (slot.RelicStats.Count == 0)
			{
				f.Add(setup.StatsFromCharacterSheet ? new Finding(Severity.Info, "relic-not-readable", "Your relic's substats can't be read directly, but they're already included in the stats above.", slot.SlotName) : new Finding(Severity.Warning, "relic-unallocated", "Your relic has no substats chosen yet. Click the weapon to pick them - it's a large amount of free stat.", slot.SlotName));
				continue;
			}
			List<SubStat> stats = slot.RelicStats.Select((MeldInfo r) => r.Stat).ToList();
			if (stats.Count != stats.Distinct().Count())
			{
				f.Add(new Finding(Severity.Error, "relic-duplicate", "Your relic uses the same substat twice. The game only allows each one once.", slot.SlotName));
			}
			if (slot.RelicStats.Count < 3)
			{
				f.Add(new Finding(Severity.Warning, "relic-unallocated", $"Your relic has {slot.RelicStats.Count} of 3 substats chosen. Click the weapon to finish it.", slot.SlotName));
			}
			foreach (MeldInfo impossible in slot.RelicStats.Where((MeldInfo r) => setup.UnavailableStats.Contains(r.Stat)))
			{
				f.Add(new Finding(Severity.Error, "relic-unavailable", setup.JobName + " relics can't be given " + SpeedAware(setup, impossible.Stat) + " - the game won't offer it. Pick another stat, or these totals describe a weapon you can't build.", slot.SlotName));
			}
			foreach (MeldInfo wasted in slot.RelicStats.Where((MeldInfo r) => !setup.UnavailableStats.Contains(r.Stat) && setup.UselessStats.Contains(r.Stat)))
			{
				f.Add(new Finding(Severity.Warning, "relic-wasted", $"Your relic is using {SpeedAware(setup, wasted.Stat)}, which does nothing for {setup.JobName}.", slot.SlotName));
			}
			foreach (MeldInfo avoided in slot.RelicStats.Where((MeldInfo r) => !setup.UnavailableStats.Contains(r.Stat) && !setup.UselessStats.Contains(r.Stat) && setup.AvoidedStats.Contains(r.Stat)))
			{
				f.Add(new Finding(Severity.Info, "relic-avoided", $"Your relic puts its smallest allocation on {SpeedAware(setup, avoided.Stat)}. It is the least valuable of the stats {setup.JobName} relics can be given, " + "but it is not wasted.", slot.SlotName));
			}
		}
	}

	private static void Summarise(GearSetup setup, List<Finding> f)
	{
		int filled = setup.Slots.Count((GearSlotSetup s) => !s.IsEmpty);
		int melds = setup.Slots.Sum((GearSlotSetup s) => s.Melds.Count);
		int slotsAvailable = setup.Slots.Where((GearSlotSetup s) => !s.IsEmpty).Sum((GearSlotSetup s) => s.MateriaSlots);
		f.Add(new Finding(Severity.Info, "summary", $"{filled}/{setup.Slots.Count} slots filled, {melds}/{slotsAvailable} materia slots used."));
		if (melds < slotsAvailable)
		{
			f.Add(new Finding(Severity.Warning, "unused-slots", $"{slotsAvailable - melds} materia slot(s) left empty."));
		}
	}
}
