using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dalamud.Game;
using EchoSim.Sim;
using EchoSim.Sim.Engine;
using EchoSim.Sim.Jobs;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoSim.Game;

public static class GearCatalog
{
	private sealed class Pinned : IDisposable
	{
		public void Dispose()
		{
			pinned = false;
		}
	}

	private const uint ParamStr = 1u;

	private const uint ParamDex = 2u;

	private const uint ParamInt = 4u;

	private const uint ParamMind = 5u;

	private const uint ParamPiety = 6u;

	private const uint ParamTenacity = 19u;

	private const uint ParamDirectHit = 22u;

	private const uint ParamCrit = 27u;

	private const uint ParamDetermination = 44u;

	private const uint ParamSkillSpeed = 45u;

	private const uint ParamSpellSpeed = 46u;

	private static MainAttribute activeAttribute = JobRegistry.Default.CreateSim().MainAttribute;

	private const int CurrentTierSpread = 40;

	private static Dictionary<GearSlot, List<GearPiece>>? cache;

	private static Task? building;

	private static uint buildingFor;

	private static readonly object BuildGate = new object();

	private static bool pinned;

	private static Dictionary<uint, GearPiece?> byId = new Dictionary<uint, GearPiece>();

	private static MainAttribute ActiveAttribute => activeAttribute;

	private static uint MainStatParam => ActiveAttribute switch
	{
		MainAttribute.Dexterity => 2u, 
		MainAttribute.Intelligence => 4u, 
		MainAttribute.Mind => 5u, 
		_ => 1u, 
	};

	public static string MainStatLabel => ActiveAttribute switch
	{
		MainAttribute.Dexterity => "DEX", 
		MainAttribute.Intelligence => "INT", 
		MainAttribute.Mind => "MND", 
		_ => "STR", 
	};

	public static uint SpeedParam
	{
		get
		{
			if (!ActiveAttribute.UsesSpellSpeed())
			{
				return 45u;
			}
			return 46u;
		}
	}

	public static string SpeedStatLabel
	{
		get
		{
			if (!ActiveAttribute.UsesSpellSpeed())
			{
				return "SKS";
			}
			return "SPS";
		}
	}

	public static string MainStatName => ActiveAttribute switch
	{
		MainAttribute.Dexterity => "Dexterity", 
		MainAttribute.Intelligence => "Intelligence", 
		MainAttribute.Mind => "Mind", 
		_ => "Strength", 
	};

	public static string SpeedStatName
	{
		get
		{
			if (!ActiveAttribute.UsesSpellSpeed())
			{
				return "Skill Speed";
			}
			return "Spell Speed";
		}
	}

	public static uint ActiveJob { get; private set; } = 30u;

	private static (uint Param, SubStat Stat)[] SubStatParams => new(uint, SubStat)[6]
	{
		(27u, SubStat.Crit),
		(44u, SubStat.Determination),
		(22u, SubStat.DirectHit),
		(SpeedParam, SubStat.Speed),
		(19u, SubStat.Tenacity),
		(6u, SubStat.Piety)
	};

	public static string StatLabel(SubStat stat)
	{
		if (stat != SubStat.Speed)
		{
			return FoodDef.Label(stat);
		}
		if (!ActiveAttribute.UsesSpellSpeed())
		{
			return "SkS";
		}
		return "SpS";
	}

	public static void SetJob(uint classJobId, bool warm = true, bool force = false)
	{
		if ((!pinned || force) && classJobId != ActiveJob && classJobId != 0)
		{
			ActiveJob = classJobId;
			activeAttribute = JobRegistry.ForOrDefault(classJobId).CreateSim().MainAttribute;
			cache = null;
			byId = new Dictionary<uint, GearPiece>();
			if (warm)
			{
				Warm();
			}
		}
	}

	private static bool CanEquip(ClassJobCategory category, uint classJobId)
	{
		return classJobId switch
		{
			20u => ((ClassJobCategory)(ref category)).MNK, 
			22u => ((ClassJobCategory)(ref category)).DRG, 
			30u => ((ClassJobCategory)(ref category)).NIN, 
			34u => ((ClassJobCategory)(ref category)).SAM, 
			39u => ((ClassJobCategory)(ref category)).RPR, 
			41u => ((ClassJobCategory)(ref category)).VPR, 
			23u => ((ClassJobCategory)(ref category)).BRD, 
			31u => ((ClassJobCategory)(ref category)).MCH, 
			38u => ((ClassJobCategory)(ref category)).DNC, 
			25u => ((ClassJobCategory)(ref category)).BLM, 
			27u => ((ClassJobCategory)(ref category)).SMN, 
			35u => ((ClassJobCategory)(ref category)).RDM, 
			42u => ((ClassJobCategory)(ref category)).PCT, 
			24u => ((ClassJobCategory)(ref category)).WHM, 
			28u => ((ClassJobCategory)(ref category)).SCH, 
			33u => ((ClassJobCategory)(ref category)).AST, 
			40u => ((ClassJobCategory)(ref category)).SGE, 
			19u => ((ClassJobCategory)(ref category)).PLD, 
			21u => ((ClassJobCategory)(ref category)).WAR, 
			32u => ((ClassJobCategory)(ref category)).DRK, 
			37u => ((ClassJobCategory)(ref category)).GNB, 
			_ => !JobRegistry.IsImplemented(classJobId) && ((ClassJobCategory)(ref category)).NIN, 
		};
	}

	public static void BuildNow()
	{
		lock (BuildGate)
		{
			uint job = ActiveJob;
			try
			{
				building?.Wait(TimeSpan.FromSeconds(60L));
			}
			catch (Exception ex)
			{
				Plugin.Log.Warning(ex, "EchoSim: waiting for a gear catalogue rebuild failed; building again.", Array.Empty<object>());
			}
			if (cache == null || buildingFor != job)
			{
				buildingFor = job;
				(Dictionary<GearSlot, List<GearPiece>>, Dictionary<uint, GearPiece>) built = Build();
				if (buildingFor == job)
				{
					byId = built.Item2;
					(cache, _) = built;
				}
			}
		}
	}

	public static IDisposable Pin()
	{
		pinned = true;
		return new Pinned();
	}

	public static void Warm()
	{
		if (cache == null)
		{
			uint job = ActiveJob;
			buildingFor = job;
			Task task = building;
			building = ((task != null && !task.IsCompleted) ? building.ContinueWith(delegate
			{
				BuildAndPublish(job);
			}) : Task.Run(delegate
			{
				BuildAndPublish(job);
			}));
		}
	}

	private static void BuildAndPublish(uint job)
	{
		try
		{
			(Dictionary<GearSlot, List<GearPiece>>, Dictionary<uint, GearPiece>) built = Build();
			if (buildingFor == job)
			{
				byId = built.Item2;
				(cache, _) = built;
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "EchoSim: could not build the gear catalogue", Array.Empty<object>());
		}
	}

	public static IReadOnlyList<GearPiece> For(GearSlot slot)
	{
		if (cache == null)
		{
			Warm();
			return Array.Empty<GearPiece>();
		}
		return cache.GetValueOrDefault(slot, new List<GearPiece>());
	}

	public static GearPiece? ById(uint itemId)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		if (itemId == 0)
		{
			return null;
		}
		if (cache == null)
		{
			Warm();
		}
		if (byId.TryGetValue(itemId, out GearPiece cached))
		{
			return cached;
		}
		GearPiece resolved = null;
		try
		{
			Item item = default(Item);
			if (Plugin.DataManager.GetExcelSheet<Item>((ClientLanguage?)null, (string)null).TryGetRow(itemId, ref item))
			{
				resolved = Extract(item, (int)((Item)(ref item)).LevelItem.RowId);
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, $"Could not read item {itemId}", Array.Empty<object>());
		}
		byId[itemId] = resolved;
		return resolved;
	}

	private static (Dictionary<GearSlot, List<GearPiece>> Slots, Dictionary<uint, GearPiece?> ById) Build()
	{
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		Dictionary<uint, GearPiece> resolved = new Dictionary<uint, GearPiece>();
		Dictionary<GearSlot, List<GearPiece>> result = new Dictionary<GearSlot, List<GearPiece>>();
		GearSlot[] values = Enum.GetValues<GearSlot>();
		foreach (GearSlot slot in values)
		{
			result[slot] = new List<GearPiece>();
		}
		try
		{
			List<(int, List<GearSlot>, GearPiece)> candidates = new List<(int, List<GearSlot>, GearPiece)>();
			Enumerator<Item> enumerator = Plugin.DataManager.GetExcelSheet<Item>((ClientLanguage?)null, (string)null).GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					Item item = enumerator.Current;
					if (((Item)(ref item)).LevelEquip == 100 && ((Item)(ref item)).ClassJobCategory.IsValid && CanEquip(((Item)(ref item)).ClassJobCategory.Value, ActiveJob) && ((Item)(ref item)).EquipSlotCategory.IsValid)
					{
						List<GearSlot> slots = SlotsFor(((Item)(ref item)).EquipSlotCategory.Value);
						if (slots.Count != 0)
						{
							int itemLevel = (int)((Item)(ref item)).LevelItem.RowId;
							candidates.Add((itemLevel, slots, Extract(item, itemLevel)));
						}
					}
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
			}
			int maxItemLevel = ((candidates.Count > 0) ? candidates.Max<(int, List<GearSlot>, GearPiece)>(((int ItemLevel, List<GearSlot> Slots, GearPiece Piece) c) => c.ItemLevel) : 0);
			int cutoff = maxItemLevel - 40;
			foreach (var (itemLevel2, slots2, piece) in candidates)
			{
				if (itemLevel2 < cutoff)
				{
					continue;
				}
				resolved[piece.ItemId] = piece;
				foreach (GearSlot slot2 in slots2)
				{
					result[slot2].Add(piece);
				}
			}
			Plugin.Log.Information($"EchoSim: gear catalogue - top item level {maxItemLevel}, including i{cutoff} and above.", Array.Empty<object>());
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "Could not build the gear catalogue", Array.Empty<object>());
		}
		foreach (KeyValuePair<GearSlot, List<GearPiece>> item2 in result)
		{
			item2.Deconstruct(out var key, out var value);
			GearSlot slot3 = key;
			List<GearPiece> list = value;
			result[slot3] = (from p in list
				orderby p.ItemLevel descending, p.Name
				select p).ToList();
		}
		Plugin.Log.Information($"EchoSim: gear catalogue built, {result.Sum((KeyValuePair<GearSlot, List<GearPiece>> kv) => kv.Value.Count)} entries.", Array.Empty<object>());
		return (Slots: result, ById: resolved);
	}

	private static List<GearSlot> SlotsFor(EquipSlotCategory category)
	{
		List<GearSlot> slots = new List<GearSlot>();
		if (((EquipSlotCategory)(ref category)).MainHand == 1)
		{
			slots.Add(GearSlot.Weapon);
		}
		if (((EquipSlotCategory)(ref category)).OffHand == 1)
		{
			slots.Add(GearSlot.OffHand);
		}
		if (((EquipSlotCategory)(ref category)).Head == 1)
		{
			slots.Add(GearSlot.Head);
		}
		if (((EquipSlotCategory)(ref category)).Body == 1)
		{
			slots.Add(GearSlot.Body);
		}
		if (((EquipSlotCategory)(ref category)).Gloves == 1)
		{
			slots.Add(GearSlot.Hands);
		}
		if (((EquipSlotCategory)(ref category)).Legs == 1)
		{
			slots.Add(GearSlot.Legs);
		}
		if (((EquipSlotCategory)(ref category)).Feet == 1)
		{
			slots.Add(GearSlot.Feet);
		}
		if (((EquipSlotCategory)(ref category)).Ears == 1)
		{
			slots.Add(GearSlot.Ears);
		}
		if (((EquipSlotCategory)(ref category)).Neck == 1)
		{
			slots.Add(GearSlot.Neck);
		}
		if (((EquipSlotCategory)(ref category)).Wrists == 1)
		{
			slots.Add(GearSlot.Wrists);
		}
		if (((EquipSlotCategory)(ref category)).FingerL == 1 || ((EquipSlotCategory)(ref category)).FingerR == 1)
		{
			slots.Add(GearSlot.RingL);
			slots.Add(GearSlot.RingR);
		}
		return slots;
	}

	private static ushort SlotPercent(BaseParam param, EquipSlotCategory cat)
	{
		if (((EquipSlotCategory)(ref cat)).MainHand == 1)
		{
			if (((EquipSlotCategory)(ref cat)).OffHand != -1)
			{
				return ((BaseParam)(ref param)).OneHandWeaponPercent;
			}
			return ((BaseParam)(ref param)).TwoHandWeaponPercent;
		}
		if (((EquipSlotCategory)(ref cat)).OffHand == 1)
		{
			return ((BaseParam)(ref param)).OffHandPercent;
		}
		if (((EquipSlotCategory)(ref cat)).Head == 1)
		{
			return ((BaseParam)(ref param)).HeadPercent;
		}
		if (((EquipSlotCategory)(ref cat)).Body == 1)
		{
			return ((BaseParam)(ref param)).ChestPercent;
		}
		if (((EquipSlotCategory)(ref cat)).Gloves == 1)
		{
			return ((BaseParam)(ref param)).HandsPercent;
		}
		if (((EquipSlotCategory)(ref cat)).Legs == 1)
		{
			return ((BaseParam)(ref param)).LegsPercent;
		}
		if (((EquipSlotCategory)(ref cat)).Feet == 1)
		{
			return ((BaseParam)(ref param)).FeetPercent;
		}
		if (((EquipSlotCategory)(ref cat)).Ears == 1)
		{
			return ((BaseParam)(ref param)).EarringPercent;
		}
		if (((EquipSlotCategory)(ref cat)).Neck == 1)
		{
			return ((BaseParam)(ref param)).NecklacePercent;
		}
		if (((EquipSlotCategory)(ref cat)).Wrists == 1)
		{
			return ((BaseParam)(ref param)).BraceletPercent;
		}
		if (((EquipSlotCategory)(ref cat)).FingerL == 1 || ((EquipSlotCategory)(ref cat)).FingerR == 1)
		{
			return ((BaseParam)(ref param)).RingPercent;
		}
		return 0;
	}

	private static Dictionary<SubStat, int> BuildCaps(Item item, int itemLevel)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		Dictionary<SubStat, int> caps = new Dictionary<SubStat, int>();
		try
		{
			if (!((Item)(ref item)).EquipSlotCategory.IsValid)
			{
				return caps;
			}
			EquipSlotCategory category = ((Item)(ref item)).EquipSlotCategory.Value;
			ExcelSheet<BaseParam> paramSheet = Plugin.DataManager.GetExcelSheet<BaseParam>((ClientLanguage?)null, (string)null);
			ItemLevel levelRow = default(ItemLevel);
			if (!Plugin.DataManager.GetExcelSheet<ItemLevel>((ClientLanguage?)null, (string)null).TryGetRow((uint)itemLevel, ref levelRow))
			{
				return caps;
			}
			(uint, SubStat)[] subStatParams = SubStatParams;
			BaseParam param = default(BaseParam);
			for (int i = 0; i < subStatParams.Length; i++)
			{
				var (paramId, stat) = subStatParams[i];
				if (paramSheet.TryGetRow(paramId, ref param))
				{
					int cap = GearMath.SubstatCap(paramId switch
					{
						19u => ((ItemLevel)(ref levelRow)).Tenacity, 
						22u => ((ItemLevel)(ref levelRow)).DirectHitRate, 
						27u => ((ItemLevel)(ref levelRow)).CriticalHit, 
						44u => ((ItemLevel)(ref levelRow)).Determination, 
						45u => ((ItemLevel)(ref levelRow)).SkillSpeed, 
						46u => ((ItemLevel)(ref levelRow)).SpellSpeed, 
						6u => ((ItemLevel)(ref levelRow)).Piety, 
						_ => 0, 
					}, SlotPercent(param, category));
					if (cap > 0)
					{
						caps[stat] = cap;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, $"Could not compute stat caps for item {((Item)(ref item)).RowId}", Array.Empty<object>());
		}
		return caps;
	}

	private static RelicSlot? ScaleFor(EquipSlotCategory category)
	{
		if (((EquipSlotCategory)(ref category)).MainHand == 1)
		{
			return (((EquipSlotCategory)(ref category)).OffHand != -1) ? RelicSlot.OneHand : RelicSlot.TwoHand;
		}
		if (((EquipSlotCategory)(ref category)).OffHand != 1)
		{
			return null;
		}
		return RelicSlot.OffHand;
	}

	private static GearPiece Extract(Item item, int itemLevel)
	{
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		Dictionary<uint, int> stats = new Dictionary<uint, int>();
		for (int i = 0; i < ((Item)(ref item)).BaseParam.Count; i++)
		{
			uint param = ((Item)(ref item)).BaseParam[i].RowId;
			if (param != 0)
			{
				stats[param] = stats.GetValueOrDefault(param) + ((Item)(ref item)).BaseParamValue[i];
			}
		}
		for (int j = 0; j < ((Item)(ref item)).BaseParamSpecial.Count; j++)
		{
			uint param2 = ((Item)(ref item)).BaseParamSpecial[j].RowId;
			if (param2 != 0)
			{
				stats[param2] = stats.GetValueOrDefault(param2) + ((Item)(ref item)).BaseParamValueSpecial[j];
			}
		}
		uint rowId = ((Item)(ref item)).RowId;
		ReadOnlySeString name = ((Item)(ref item)).Name;
		return new GearPiece(rowId, ((ReadOnlySeString)(ref name)).ExtractText(), ((Item)(ref item)).Icon, itemLevel, ((Item)(ref item)).MateriaSlotCount, ((Item)(ref item)).DamagePhys, (double)(int)((Item)(ref item)).Delayms / 1000.0, stats.GetValueOrDefault(MainStatParam), stats.GetValueOrDefault(27u), stats.GetValueOrDefault(44u), stats.GetValueOrDefault(22u), stats.GetValueOrDefault(SpeedParam), stats.GetValueOrDefault(19u), ((Item)(ref item)).IsUnique, ((Item)(ref item)).IsAdvancedMeldingPermitted, stats.GetValueOrDefault(6u))
		{
			Caps = BuildCaps(item, itemLevel),
			RelicScale = (((Item)(ref item)).EquipSlotCategory.IsValid ? ScaleFor(((Item)(ref item)).EquipSlotCategory.Value) : ((RelicSlot?)null))
		};
	}

	public static Dictionary<string, uint> BestAvailable(bool wantsSpeed = false)
	{
		Dictionary<string, uint> selection = new Dictionary<string, uint>();
		GearSlot[] values = Enum.GetValues<GearSlot>();
		foreach (GearSlot slot in values)
		{
			IReadOnlyList<GearPiece> options = For(slot);
			if (options.Count == 0)
			{
				continue;
			}
			List<GearPiece> ordered = options.OrderByDescending((GearPiece p) => p.Score(wantsSpeed)).ToList();
			GearPiece best = ordered[0];
			if (slot == GearSlot.RingR && selection.TryGetValue(Label(GearSlot.RingL), out var leftRing) && best.ItemId == leftRing && best.IsUnique)
			{
				best = ordered.FirstOrDefault((GearPiece p) => p.ItemId != leftRing) ?? best;
			}
			selection[Label(slot)] = best.ItemId;
		}
		return selection;
	}

	public static StatPreset ToStatPreset(IReadOnlyDictionary<string, uint> selection, int jobMainStatModifier, string name, IReadOnlyDictionary<string, List<int>>? melds = null, RelicAllocation? relic = null, IReadOnlyDictionary<SubStat, int>? inferredRelicStats = null)
	{
		LevelStats level = LevelStats.Lv100;
		StatPreset preset = new StatPreset
		{
			Name = name,
			MainStat = (int)Math.Floor((double)(level.BaseMainStat * jobMainStatModifier) / 100.0),
			Crit = level.BaseSubStat,
			Determination = level.BaseMainStat,
			DirectHit = level.BaseSubStat,
			SkillSpeed = level.BaseSubStat,
			Tenacity = level.BaseSubStat,
			Piety = level.BaseMainStat,
			WeaponDamage = 0,
			WeaponDelay = 2.56
		};
		string relicTotalSlot = (from kv in selection
			where ById(kv.Value)?.IsCustomisableRelic ?? false
			orderby (ById(kv.Value).RelicScale == RelicSlot.OffHand) ? 1 : 0
			select kv.Key).FirstOrDefault();
		foreach (KeyValuePair<string, uint> item in selection)
		{
			item.Deconstruct(out var key, out var value);
			string slotName = key;
			GearPiece piece = ById(value);
			if ((object)piece == null)
			{
				continue;
			}
			preset.MainStat += piece.MainStat;
			SubStat[] values = Enum.GetValues<SubStat>();
			foreach (SubStat stat in values)
			{
				int baseStat = piece.StatFor(stat);
				int meldTotal = MeldTotal(melds, slotName, stat);
				int c;
				int cap = (piece.Caps.TryGetValue(stat, out c) ? c : 0);
				int effective = GearMath.EffectiveSubstat(baseStat, meldTotal, cap);
				if (piece.IsCustomisableRelic)
				{
					if (inferredRelicStats != null && inferredRelicStats.TryGetValue(stat, out var inferred))
					{
						if (slotName == relicTotalSlot)
						{
							effective += inferred;
						}
					}
					else if (relic != null)
					{
						effective += relic.ValueFor(stat, piece.RelicScale.GetValueOrDefault());
					}
				}
				switch (stat)
				{
				case SubStat.Crit:
					preset.Crit += effective;
					break;
				case SubStat.Determination:
					preset.Determination += effective;
					break;
				case SubStat.DirectHit:
					preset.DirectHit += effective;
					break;
				case SubStat.Speed:
					preset.SkillSpeed += effective;
					break;
				case SubStat.Piety:
					preset.Piety += effective;
					break;
				default:
					preset.Tenacity += effective;
					break;
				}
			}
			if (piece.WeaponDamage > 0)
			{
				preset.WeaponDamage = piece.WeaponDamage;
				preset.WeaponDelay = piece.WeaponDelay;
			}
		}
		return preset;
	}

	public static void LogCaps(IReadOnlyDictionary<string, uint> selection, IReadOnlyDictionary<string, List<int>> melds)
	{
		foreach (KeyValuePair<string, uint> item in selection)
		{
			item.Deconstruct(out var key, out var value);
			string slotName = key;
			GearPiece piece = ById(value);
			if ((object)piece == null)
			{
				continue;
			}
			List<string> parts = new List<string>();
			SubStat[] values = Enum.GetValues<SubStat>();
			foreach (SubStat stat in values)
			{
				int baseStat = piece.StatFor(stat);
				int meld = MeldTotal(melds, slotName, stat);
				if (baseStat != 0 || meld != 0)
				{
					int c;
					int cap = (piece.Caps.TryGetValue(stat, out c) ? c : 0);
					string over = ((cap > 0 && baseStat + meld > cap) ? "  <-- OVER CAP" : string.Empty);
					parts.Add($"{StatLabel(stat)} {baseStat}+{meld} cap {cap}{over}");
				}
			}
			Plugin.Log.Information($"EchoSim cap check | {slotName,-10} i{piece.ItemLevel} {piece.Name}: {string.Join("  |  ", parts)}", Array.Empty<object>());
		}
	}

	public static Dictionary<string, int> ModelCorrection(IReadOnlyDictionary<string, uint> selection, IReadOnlyDictionary<string, List<int>> melds, StatPreset actual, int jobMainStatModifier, IReadOnlyDictionary<SubStat, int>? inferredRelicStats = null)
	{
		StatPreset modelled = ToStatPreset(selection, jobMainStatModifier, "correction", melds, null, inferredRelicStats);
		Dictionary<string, int> correction = new Dictionary<string, int> { ["MainStat"] = actual.MainStat - modelled.MainStat };
		SubStat[] values = Enum.GetValues<SubStat>();
		for (int i = 0; i < values.Length; i++)
		{
			SubStat stat = values[i];
			int delta = actual.StatFor(stat) - modelled.StatFor(stat);
			if (delta != 0)
			{
				correction[stat.ToString()] = delta;
			}
		}
		return correction;
	}

	public static void ApplyCorrection(StatPreset preset, IReadOnlyDictionary<string, int> correction)
	{
		foreach (var (key, delta) in correction)
		{
			SubStat stat;
			if (key == "MainStat")
			{
				preset.MainStat += delta;
			}
			else if (SubStats.TryParse(key, out stat))
			{
				switch (stat)
				{
				case SubStat.Crit:
					preset.Crit += delta;
					break;
				case SubStat.Determination:
					preset.Determination += delta;
					break;
				case SubStat.DirectHit:
					preset.DirectHit += delta;
					break;
				case SubStat.Speed:
					preset.SkillSpeed += delta;
					break;
				case SubStat.Piety:
					preset.Piety += delta;
					break;
				default:
					preset.Tenacity += delta;
					break;
				}
			}
		}
	}

	public static Dictionary<SubStat, int> ModelError(IReadOnlyDictionary<string, uint> selection, IReadOnlyDictionary<string, List<int>> melds, StatPreset actual, int jobMainStatModifier, IReadOnlyDictionary<SubStat, int>? inferredRelicStats = null)
	{
		StatPreset modelled = ToStatPreset(selection, jobMainStatModifier, "model check", melds, null, inferredRelicStats);
		Dictionary<SubStat, int> error = new Dictionary<SubStat, int>();
		SubStat[] values = Enum.GetValues<SubStat>();
		foreach (SubStat stat in values)
		{
			int delta = modelled.StatFor(stat) - actual.StatFor(stat);
			if (delta != 0)
			{
				error[stat] = delta;
			}
		}
		return error;
	}

	public static Dictionary<SubStat, int> InferRelicSubstats(IReadOnlyDictionary<string, uint> selection, IReadOnlyDictionary<string, List<int>> melds, StatPreset actual)
	{
		Dictionary<SubStat, int> inferred = new Dictionary<SubStat, int>();
		LevelStats level = LevelStats.Lv100;
		SubStat[] values = Enum.GetValues<SubStat>();
		foreach (SubStat stat in values)
		{
			int accounted = GearMath.BaseFor(stat, level);
			foreach (KeyValuePair<string, uint> item in selection)
			{
				item.Deconstruct(out var key, out var value);
				string slotName = key;
				GearPiece piece = ById(value);
				if ((object)piece != null && !piece.IsCustomisableRelic)
				{
					int melded = piece.StatFor(stat) + MeldTotal(melds, slotName, stat);
					accounted += Math.Min(melded, piece.CapFor(stat));
				}
			}
			int remainder = actual.StatFor(stat) - accounted;
			if (remainder >= 20)
			{
				inferred[stat] = remainder;
			}
		}
		return inferred;
	}

	public static int MeldTotal(IReadOnlyDictionary<string, List<int>>? melds, string slotName, SubStat stat)
	{
		if (melds == null || !melds.TryGetValue(slotName, out List<int> encoded))
		{
			return 0;
		}
		int total = 0;
		foreach (int item in encoded)
		{
			MateriaOption? materiaOption = MateriaCatalog.Decode(item);
			if (materiaOption.HasValue)
			{
				MateriaOption option = materiaOption.GetValueOrDefault();
				if (option.Stat == stat)
				{
					total += option.Value;
				}
			}
		}
		return total;
	}

	public static string Label(GearSlot slot)
	{
		return slot switch
		{
			GearSlot.Weapon => "Weapon", 
			GearSlot.OffHand => "Shield", 
			GearSlot.Head => "Head", 
			GearSlot.Body => "Body", 
			GearSlot.Hands => "Hands", 
			GearSlot.Legs => "Legs", 
			GearSlot.Feet => "Feet", 
			GearSlot.Ears => "Earrings", 
			GearSlot.Neck => "Necklace", 
			GearSlot.Wrists => "Bracelets", 
			GearSlot.RingL => "Ring L", 
			_ => "Ring R", 
		};
	}
}
