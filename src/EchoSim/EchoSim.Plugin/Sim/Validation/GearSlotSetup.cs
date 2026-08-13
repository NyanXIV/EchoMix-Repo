using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;

namespace EchoSim.Sim.Validation;

public sealed record GearSlotSetup
{
	public required string SlotName { get; init; }

	public uint ItemId { get; init; }

	public string ItemName { get; init; } = "-";

	public int ItemLevel { get; init; }

	public bool IsUnique { get; init; }

	public int MateriaSlots { get; init; }

	public int MaxMelds { get; init; }

	public int MeldCapacity => Math.Max(MaxMelds, MateriaSlots);

	public int WeaponDamage { get; init; }

	public IReadOnlyList<MeldInfo> Melds { get; init; } = Array.Empty<MeldInfo>();

	public IReadOnlyList<MeldInfo> RelicStats { get; init; } = Array.Empty<MeldInfo>();

	public bool IsRelic { get; init; }

	public IReadOnlyDictionary<SubStat, int> BaseStats { get; init; } = new Dictionary<SubStat, int>();

	public IReadOnlyDictionary<SubStat, int> Caps { get; init; } = new Dictionary<SubStat, int>();

	public bool IsEmpty => ItemId == 0;

	public int BaseStat(SubStat stat)
	{
		return BaseStats.GetValueOrDefault(stat);
	}

	public int Cap(SubStat stat)
	{
		if (!Caps.TryGetValue(stat, out var cap))
		{
			return int.MaxValue;
		}
		return cap;
	}

	public int MeldedTotal(SubStat stat)
	{
		return Melds.Where((MeldInfo m) => m.Stat == stat).Sum((MeldInfo m) => m.Value);
	}

	[CompilerGenerated]
	[SetsRequiredMembers]
	private GearSlotSetup(GearSlotSetup original)
	{
		SlotName = original.SlotName;
		ItemId = original.ItemId;
		ItemName = original.ItemName;
		ItemLevel = original.ItemLevel;
		IsUnique = original.IsUnique;
		MateriaSlots = original.MateriaSlots;
		MaxMelds = original.MaxMelds;
		WeaponDamage = original.WeaponDamage;
		Melds = original.Melds;
		RelicStats = original.RelicStats;
		IsRelic = original.IsRelic;
		BaseStats = original.BaseStats;
		Caps = original.Caps;
	}
}
