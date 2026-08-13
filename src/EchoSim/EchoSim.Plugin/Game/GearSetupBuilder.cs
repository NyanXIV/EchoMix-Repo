using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim;
using EchoSim.Sim.Engine;
using EchoSim.Sim.Jobs;
using EchoSim.Sim.Validation;

namespace EchoSim.Game;

public static class GearSetupBuilder
{
	private const int SpeedFloor = 420;

	public static GearSetup Build(string jobName, IReadOnlyDictionary<string, uint> selection, IReadOnlyDictionary<string, List<int>> melds, RelicAllocation? relic = null, IReadOnlyDictionary<string, int>? inferredRelicStats = null)
	{
		List<GearSlotSetup> slots = new List<GearSlotSetup>();
		string relicTotalSlot = (from l in Enum.GetValues<GearSlot>().Select(GearCatalog.Label)
			where GearCatalog.ById(selection.GetValueOrDefault(l))?.IsCustomisableRelic ?? false
			orderby (GearCatalog.ById(selection.GetValueOrDefault(l)).RelicScale == RelicSlot.OffHand) ? 1 : 0
			select l).FirstOrDefault();
		GearSlot[] values = Enum.GetValues<GearSlot>();
		foreach (GearSlot slot in values)
		{
			if (slot == GearSlot.OffHand && GearCatalog.For(slot).Count == 0)
			{
				continue;
			}
			string label = GearCatalog.Label(slot);
			GearPiece piece = GearCatalog.ById(selection.GetValueOrDefault(label));
			if ((object)piece == null)
			{
				slots.Add(new GearSlotSetup
				{
					SlotName = label
				});
				continue;
			}
			List<MeldInfo> meldInfos = new List<MeldInfo>();
			if (melds.TryGetValue(label, out List<int> encoded))
			{
				foreach (int e in encoded)
				{
					MateriaOption? materiaOption = MateriaCatalog.Decode(e);
					if (materiaOption.HasValue)
					{
						MateriaOption option = materiaOption.GetValueOrDefault();
						meldInfos.Add(new MeldInfo(option.Stat, option.Value, option.Name));
						continue;
					}
					materiaOption = MateriaCatalog.FromEquipped((ushort)MateriaOption.Decode(e).RowId, (byte)MateriaOption.Decode(e).Grade);
					if (materiaOption.HasValue)
					{
						MateriaOption equipped = materiaOption.GetValueOrDefault();
						meldInfos.Add(new MeldInfo(equipped.Stat, equipped.Value, equipped.Name));
					}
				}
			}
			slots.Add(new GearSlotSetup
			{
				SlotName = label,
				ItemId = piece.ItemId,
				ItemName = piece.Name,
				ItemLevel = piece.ItemLevel,
				IsUnique = piece.IsUnique,
				MateriaSlots = piece.MateriaSlots,
				MaxMelds = piece.MaxMelds,
				WeaponDamage = piece.WeaponDamage,
				Melds = meldInfos,
				IsRelic = piece.IsCustomisableRelic,
				RelicStats = ((!piece.IsCustomisableRelic) ? new List<MeldInfo>() : ((inferredRelicStats != null && inferredRelicStats.Count > 0) ? ((label == relicTotalSlot) ? (from kv in SubStats.Parse(inferredRelicStats)
					select new MeldInfo(kv.Key, kv.Value, "Relic")).ToList() : new List<MeldInfo>()) : ((meldInfos.Count > 0) ? meldInfos : (relic?.Entries(piece.RelicScale.GetValueOrDefault()) ?? Array.Empty<(SubStat, int)>()).Select(((SubStat Stat, int Value) tuple) => new MeldInfo(tuple.Stat, tuple.Value, "Relic")).ToList()))),
				BaseStats = new Dictionary<SubStat, int>
				{
					[SubStat.Crit] = piece.Crit,
					[SubStat.Determination] = piece.Determination,
					[SubStat.DirectHit] = piece.DirectHit,
					[SubStat.Speed] = piece.SkillSpeed,
					[SubStat.Tenacity] = piece.Tenacity
				},
				Caps = piece.Caps
			});
		}
		JobDefinition definition = JobRegistry.ForOrDefault(GearCatalog.ActiveJob);
		bool wantsSpeed = definition.ReferenceGear().SkillSpeed > 420;
		bool usesTenacity = definition.CreateSim().Role.UsesTenacity();
		bool usesPiety = definition.CreateSim().Role.UsesPiety();
		GearSetup gearSetup = new GearSetup(jobName, slots);
		SubStat[] array = (usesTenacity ? Array.Empty<SubStat>() : new SubStat[1] { SubStat.Tenacity });
		SubStat[] array2 = (usesPiety ? Array.Empty<SubStat>() : new SubStat[1] { SubStat.Piety });
		int num = 0;
		SubStat[] array3 = new SubStat[array.Length + array2.Length];
		ReadOnlySpan<SubStat> readOnlySpan = new ReadOnlySpan<SubStat>(array);
		readOnlySpan.CopyTo(new Span<SubStat>(array3).Slice(num, readOnlySpan.Length));
		num += readOnlySpan.Length;
		ReadOnlySpan<SubStat> readOnlySpan2 = new ReadOnlySpan<SubStat>(array2);
		readOnlySpan2.CopyTo(new Span<SubStat>(array3).Slice(num, readOnlySpan2.Length));
		num += readOnlySpan2.Length;
		gearSetup.UselessStats = [.. array3];
		List<SubStat> list = new List<SubStat>();
		list.AddRange(from stat in Enum.GetValues<SubStat>()
			where !definition.CreateSim().Role.GearCarries(stat)
			select stat);
		gearSetup.UnavailableStats = [.. list];
		IReadOnlyList<SubStat> avoidedStats;
		if (!wantsSpeed)
		{
			IReadOnlyList<SubStat> readOnlyList = [SubStat.Speed];
			avoidedStats = readOnlyList;
		}
		else
		{
			IReadOnlyList<SubStat> readOnlyList = Array.Empty<SubStat>();
			avoidedStats = readOnlyList;
		}
		gearSetup.AvoidedStats = avoidedStats;
		gearSetup.SpeedStatLabel = GearCatalog.SpeedStatLabel;
		return gearSetup;
	}
}
