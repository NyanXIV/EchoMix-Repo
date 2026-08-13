using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoGlam.Game;

public sealed class ItemCatalogue
{
	private readonly Dictionary<GlamSlot, List<GlamItem>> bySlot = new Dictionary<GlamSlot, List<GlamItem>>();

	private readonly Dictionary<uint, GlamItem> byId = new Dictionary<uint, GlamItem>();

	private readonly Dictionary<(GlamSlot Slot, ushort Model, ushort Type, byte Variant), GlamItem> byModel = new Dictionary<(GlamSlot, ushort, ushort, byte), GlamItem>();

	private readonly HashSet<(GlamSlot Slot, uint ItemId)> slotMembership = new HashSet<(GlamSlot, uint)>();

	private readonly Dictionary<uint, ulong> jobMaskCache = new Dictionary<uint, ulong>();

	public bool Ready { get; private set; }

	public int Count { get; private set; }

	public IReadOnlyList<GlamItem> ForSlot(GlamSlot slot)
	{
		if (!bySlot.TryGetValue(slot, out List<GlamItem> list))
		{
			return new List<GlamItem>();
		}
		return list;
	}

	public GlamItem Resolve(uint itemId)
	{
		if (itemId != 0)
		{
			if (!byId.TryGetValue(itemId, out GlamItem item))
			{
				return GlamItem.None;
			}
			return item;
		}
		return GlamItem.None;
	}

	public GlamItem? ResolveByModel(GlamSlot slot, ushort modelId, ushort modelType, byte variant)
	{
		if (!byModel.TryGetValue((slot, modelId, modelType, variant), out GlamItem item))
		{
			return null;
		}
		return item;
	}

	public bool FitsSlot(GlamSlot slot, uint itemId)
	{
		return slotMembership.Contains((slot, itemId));
	}

	public void Build()
	{
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		if (Ready)
		{
			return;
		}
		GlamSlot[] all = GlamSlots.All;
		foreach (GlamSlot slot in all)
		{
			bySlot[slot] = new List<GlamItem>();
		}
		try
		{
			Enumerator<Item> enumerator = Plugin.DataManager.GetExcelSheet<Item>((ClientLanguage?)null, (string)null).GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					Item item = enumerator.Current;
					if (!((Item)(ref item)).EquipSlotCategory.IsValid)
					{
						continue;
					}
					List<GlamSlot> slots = GlamSlots.SlotsFor(((Item)(ref item)).EquipSlotCategory.Value);
					if (slots.Count == 0)
					{
						continue;
					}
					ReadOnlySeString name = ((Item)(ref item)).Name;
					string name2 = ((ReadOnlySeString)(ref name)).ExtractText();
					if (string.IsNullOrWhiteSpace(name2))
					{
						continue;
					}
					GlamItem glam = Extract(item, name2, JobMaskFor(item));
					if (glam.ModelId == 0)
					{
						continue;
					}
					byId[glam.ItemId] = glam;
					foreach (GlamSlot slot2 in slots)
					{
						bySlot[slot2].Add(glam);
						slotMembership.Add((slot2, glam.ItemId));
					}
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
			}
			foreach (GlamSlot slot3 in bySlot.Keys.ToList())
			{
				bySlot[slot3] = bySlot[slot3].OrderBy<GlamItem, string>((GlamItem glamItem) => glamItem.Name, StringComparer.OrdinalIgnoreCase).ToList();
			}
			foreach (var (slot4, list2) in bySlot)
			{
				foreach (GlamItem item2 in list2)
				{
					byModel.TryAdd((slot4, item2.ModelId, item2.ModelType, item2.ModelVariant), item2);
				}
			}
			Count = byId.Count;
			Ready = true;
			Plugin.Log.Information($"[EchoGlam] Item catalogue built: {Count} wearable items.", Array.Empty<object>());
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "[EchoGlam] Could not build the item catalogue", Array.Empty<object>());
		}
	}

	private ulong JobMaskFor(Item item)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		if (!((Item)(ref item)).ClassJobCategory.IsValid)
		{
			return 0uL;
		}
		uint id = ((Item)(ref item)).ClassJobCategory.RowId;
		if (jobMaskCache.TryGetValue(id, out var cached))
		{
			return cached;
		}
		ulong mask = BuildJobMask(((Item)(ref item)).ClassJobCategory.Value);
		jobMaskCache[id] = mask;
		return mask;
	}

	private static ulong BuildJobMask(ClassJobCategory c)
	{
		ulong mask = 0uL;
		Set(((ClassJobCategory)(ref c)).GLA, 1);
		Set(((ClassJobCategory)(ref c)).PGL, 2);
		Set(((ClassJobCategory)(ref c)).MRD, 3);
		Set(((ClassJobCategory)(ref c)).LNC, 4);
		Set(((ClassJobCategory)(ref c)).ARC, 5);
		Set(((ClassJobCategory)(ref c)).CNJ, 6);
		Set(((ClassJobCategory)(ref c)).THM, 7);
		Set(((ClassJobCategory)(ref c)).CRP, 8);
		Set(((ClassJobCategory)(ref c)).BSM, 9);
		Set(((ClassJobCategory)(ref c)).ARM, 10);
		Set(((ClassJobCategory)(ref c)).GSM, 11);
		Set(((ClassJobCategory)(ref c)).LTW, 12);
		Set(((ClassJobCategory)(ref c)).WVR, 13);
		Set(((ClassJobCategory)(ref c)).ALC, 14);
		Set(((ClassJobCategory)(ref c)).CUL, 15);
		Set(((ClassJobCategory)(ref c)).MIN, 16);
		Set(((ClassJobCategory)(ref c)).BTN, 17);
		Set(((ClassJobCategory)(ref c)).FSH, 18);
		Set(((ClassJobCategory)(ref c)).PLD, 19);
		Set(((ClassJobCategory)(ref c)).MNK, 20);
		Set(((ClassJobCategory)(ref c)).WAR, 21);
		Set(((ClassJobCategory)(ref c)).DRG, 22);
		Set(((ClassJobCategory)(ref c)).BRD, 23);
		Set(((ClassJobCategory)(ref c)).WHM, 24);
		Set(((ClassJobCategory)(ref c)).BLM, 25);
		Set(((ClassJobCategory)(ref c)).ACN, 26);
		Set(((ClassJobCategory)(ref c)).SMN, 27);
		Set(((ClassJobCategory)(ref c)).SCH, 28);
		Set(((ClassJobCategory)(ref c)).ROG, 29);
		Set(((ClassJobCategory)(ref c)).NIN, 30);
		Set(((ClassJobCategory)(ref c)).MCH, 31);
		Set(((ClassJobCategory)(ref c)).DRK, 32);
		Set(((ClassJobCategory)(ref c)).AST, 33);
		Set(((ClassJobCategory)(ref c)).SAM, 34);
		Set(((ClassJobCategory)(ref c)).RDM, 35);
		Set(((ClassJobCategory)(ref c)).BLU, 36);
		Set(((ClassJobCategory)(ref c)).GNB, 37);
		Set(((ClassJobCategory)(ref c)).DNC, 38);
		Set(((ClassJobCategory)(ref c)).RPR, 39);
		Set(((ClassJobCategory)(ref c)).SGE, 40);
		Set(((ClassJobCategory)(ref c)).VPR, 41);
		Set(((ClassJobCategory)(ref c)).PCT, 42);
		return mask;
		void Set(bool allowed, int jobId)
		{
			if (allowed)
			{
				mask |= (ulong)(1L << jobId);
			}
		}
	}

	private static GlamItem Extract(Item item, string name, ulong jobMask)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		ulong main = ((Item)(ref item)).ModelMain;
		EquipSlotCategory value = ((Item)(ref item)).EquipSlotCategory.Value;
		int num;
		if (((EquipSlotCategory)(ref value)).MainHand != 1)
		{
			value = ((Item)(ref item)).EquipSlotCategory.Value;
			num = ((((EquipSlotCategory)(ref value)).OffHand == 1) ? 1 : 0);
		}
		else
		{
			num = 1;
		}
		ushort modelId = (ushort)(main & 0xFFFF);
		ushort modelType = (ushort)((num != 0) ? ((ushort)((main >> 16) & 0xFFFF)) : 0);
		byte variant = ((num != 0) ? ((byte)((main >> 32) & 0xFF)) : ((byte)((main >> 16) & 0xFF)));
		ulong num2 = ((num != 0) ? ((Item)(ref item)).ModelSub : 0);
		ushort subModelId = (ushort)(num2 & 0xFFFF);
		ushort subModelType = (ushort)((num2 >> 16) & 0xFFFF);
		byte subVariant = (byte)((num2 >> 32) & 0xFF);
		return new GlamItem(((Item)(ref item)).RowId, name, ((Item)(ref item)).Icon, modelId, modelType, variant, subModelId, subModelType, subVariant, (int)((Item)(ref item)).LevelItem.RowId, ((Item)(ref item)).DyeCount, (ushort)((Item)(ref item)).EquipRestriction.RowId, jobMask);
	}

	public static HashSet<ushort> AllowedRaceCategories(byte raceId, byte sex)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		HashSet<ushort> allowed = new HashSet<ushort>();
		try
		{
			Enumerator<EquipRaceCategory> enumerator = Plugin.DataManager.GetExcelSheet<EquipRaceCategory>((ClientLanguage?)null, (string)null).GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					EquipRaceCategory row = enumerator.Current;
					uint rowId = ((EquipRaceCategory)(ref row)).RowId;
					bool flag = ((rowId > 65535 || rowId == 0) ? true : false);
					if (!flag && Permits(row, raceId, sex))
					{
						allowed.Add((ushort)((EquipRaceCategory)(ref row)).RowId);
					}
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "[EchoGlam] Could not read equip race categories", Array.Empty<object>());
		}
		return allowed;
	}

	private static bool Permits(EquipRaceCategory row, byte raceId, byte sex)
	{
		if (raceId switch
		{
			1 => ((EquipRaceCategory)(ref row)).Hyur ? 1 : 0, 
			2 => ((EquipRaceCategory)(ref row)).Elezen ? 1 : 0, 
			3 => ((EquipRaceCategory)(ref row)).Lalafell ? 1 : 0, 
			4 => ((EquipRaceCategory)(ref row)).Miqote ? 1 : 0, 
			5 => ((EquipRaceCategory)(ref row)).Roegadyn ? 1 : 0, 
			6 => ((EquipRaceCategory)(ref row)).AuRa ? 1 : 0, 
			7 => ((EquipRaceCategory)(ref row)).Hrothgar ? 1 : 0, 
			8 => ((EquipRaceCategory)(ref row)).Viera ? 1 : 0, 
			_ => 1, 
		} == 0)
		{
			return false;
		}
		if (sex != 0)
		{
			return ((EquipRaceCategory)(ref row)).Female;
		}
		return ((EquipRaceCategory)(ref row)).Male;
	}
}
