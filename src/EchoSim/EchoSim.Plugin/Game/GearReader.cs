using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Dalamud.Game;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using EchoSim.Sim;
using EchoSim.Sim.Engine;
using EchoSim.Sim.Jobs;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using Lumina.Excel.Sheets;

namespace EchoSim.Game;

public static class GearReader
{
	private const int ParamStrength = 1;

	private const int ParamDexterity = 2;

	private const int ParamIntelligence = 4;

	private const int ParamMind = 5;

	private const int ParamTenacity = 19;

	private const int ParamDirectHit = 22;

	private const int ParamCriticalHit = 27;

	private const int ParamDetermination = 44;

	private const int ParamSkillSpeed = 45;

	private const int ParamSpellSpeed = 46;

	private static readonly (int Index, GearSlot Slot)[] SlotLayout = new(int, GearSlot)[11]
	{
		(0, GearSlot.Weapon),
		(2, GearSlot.Head),
		(3, GearSlot.Body),
		(4, GearSlot.Hands),
		(6, GearSlot.Legs),
		(7, GearSlot.Feet),
		(8, GearSlot.Ears),
		(9, GearSlot.Neck),
		(10, GearSlot.Wrists),
		(11, GearSlot.RingL),
		(12, GearSlot.RingR)
	};

	private static readonly InventoryType[] SearchContainers;

	public unsafe static bool TryRead(out StatPreset preset, out string error)
	{
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		preset = JobRegistry.ForOrDefault(GearCatalog.ActiveJob).ReferenceGear();
		error = string.Empty;
		IPlayerCharacter local = Plugin.ObjectTable.LocalPlayer;
		if (local == null)
		{
			error = "Not logged in.";
			return false;
		}
		uint currentJob = ((ICharacter)local).ClassJob.RowId;
		if (currentJob != GearCatalog.ActiveJob)
		{
			string selected = JobRegistry.For(GearCatalog.ActiveJob)?.Name ?? "the selected job";
			string actual = JobList.ById(currentJob)?.Name ?? "another job";
			error = $"Wrong job: you're on {actual}, EchoSim is set to {selected}.";
			return false;
		}
		PlayerState* playerState = PlayerState.Instance();
		if (playerState == null)
		{
			error = "Player state unavailable.";
			return false;
		}
		Span<int> attributes = ((PlayerState)playerState).Attributes;
		preset = new StatPreset
		{
			Name = $"{((IGameObject)local).Name} - live gear",
			MainStat = attributes[MainStatParam(GearCatalog.ActiveJob)],
			Crit = attributes[27],
			Determination = attributes[44],
			DirectHit = attributes[22],
			SkillSpeed = attributes[SpeedParam(GearCatalog.ActiveJob)],
			Tenacity = attributes[19],
			WeaponDamage = 0,
			WeaponDelay = 2.56
		};
		if (TryReadWeapon(out var weaponDamage, out var delay))
		{
			preset.WeaponDamage = weaponDamage;
			preset.WeaponDelay = delay;
		}
		else
		{
			error = "Read substats, but couldn't read the equipped weapon - check Weapon Damage by hand.";
			preset.WeaponDamage = JobRegistry.ForOrDefault(GearCatalog.ActiveJob).ReferenceGear().WeaponDamage;
		}
		return true;
	}

	private static int MainStatParam(uint classJobId)
	{
		return AttributeOf(classJobId) switch
		{
			MainAttribute.Dexterity => 2, 
			MainAttribute.Intelligence => 4, 
			MainAttribute.Mind => 5, 
			_ => 1, 
		};
	}

	private static int SpeedParam(uint classJobId)
	{
		if (!AttributeOf(classJobId).UsesSpellSpeed())
		{
			return 45;
		}
		return 46;
	}

	private static MainAttribute AttributeOf(uint classJobId)
	{
		return JobRegistry.ForOrDefault(classJobId).CreateSim().MainAttribute;
	}

	public unsafe static Dictionary<SubStat, int> ReadRelicSubstats()
	{
		Dictionary<SubStat, int> result = new Dictionary<SubStat, int>();
		try
		{
			InventoryManager* inventory = InventoryManager.Instance();
			InventoryContainer* equipped = ((inventory == null) ? null : ((InventoryManager)inventory).GetInventoryContainer((InventoryType)1000));
			if (equipped == null || ((InventoryContainer)equipped).Size == 0)
			{
				return result;
			}
			for (int index = 0; index < 2 && index < ((InventoryContainer)equipped).Size; index++)
			{
				InventoryItem* item = ((InventoryContainer)equipped).GetInventorySlot(index);
				if (item == null || ((InventoryItem)item).ItemId == 0)
				{
					continue;
				}
				GearPiece gearPiece = GearCatalog.ById(((InventoryItem)item).ItemId);
				if ((object)gearPiece == null || !gearPiece.IsCustomisableRelic)
				{
					continue;
				}
				byte count = ((InventoryItem)item).GetMateriaCount();
				for (byte i = 0; i < count; i++)
				{
					ushort materiaId = ((InventoryItem)item).GetMateriaId(i);
					if (materiaId != 0 && !MateriaCatalog.FromEquipped(materiaId, ((InventoryItem)item).GetMateriaGrade(i)).HasValue)
					{
						(SubStat, int)? tuple = MateriaCatalog.RelicSubstat(materiaId, ((InventoryItem)item).GetMateriaGrade(i));
						if (tuple.HasValue)
						{
							(SubStat, int) substat = tuple.GetValueOrDefault();
							result[substat.Item1] = result.GetValueOrDefault(substat.Item1) + substat.Item2;
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "Could not read the relic's substats", Array.Empty<object>());
		}
		return result;
	}

	public unsafe static Dictionary<string, List<int>> ReadEquippedMelds()
	{
		Dictionary<string, List<int>> melds = new Dictionary<string, List<int>>();
		try
		{
			InventoryManager* inventory = InventoryManager.Instance();
			InventoryContainer* equipped = ((inventory == null) ? null : ((InventoryManager)inventory).GetInventoryContainer((InventoryType)1000));
			if (equipped == null)
			{
				return melds;
			}
			(int, GearSlot)[] slotLayout = SlotLayout;
			for (int i = 0; i < slotLayout.Length; i++)
			{
				var (index, slot) = slotLayout[i];
				if (index >= ((InventoryContainer)equipped).Size)
				{
					continue;
				}
				InventoryItem* item = ((InventoryContainer)equipped).GetInventorySlot(index);
				if (item == null || ((InventoryItem)item).ItemId == 0)
				{
					continue;
				}
				List<int> list = new List<int>();
				byte count = ((InventoryItem)item).GetMateriaCount();
				int unresolved = 0;
				bool isRelic = GearCatalog.ById(((InventoryItem)item).ItemId)?.IsCustomisableRelic ?? false;
				for (byte i2 = 0; i2 < count; i2++)
				{
					ushort materiaId = ((InventoryItem)item).GetMateriaId(i2);
					if (materiaId != 0)
					{
						byte grade = ((InventoryItem)item).GetMateriaGrade(i2);
						MateriaOption? materiaOption = MateriaCatalog.FromEquipped(materiaId, grade);
						if (materiaOption.HasValue)
						{
							list.Add(materiaOption.GetValueOrDefault().Encoded);
						}
						else if (isRelic)
						{
							(SubStat, int)? substat = MateriaCatalog.RelicSubstat(materiaId, grade);
							IPluginLog log = Plugin.Log;
							string obj = $"EchoSim: {GearCatalog.Label(slot)} relic substat slot {i2} - ";
							object obj2;
							if (substat.HasValue)
							{
								(SubStat, int) s = substat.GetValueOrDefault();
								obj2 = $"{s.Item1} +{s.Item2}.";
							}
							else
							{
								obj2 = $"id {materiaId}, grade {grade} could not be read. {MateriaCatalog.WhyUnresolved(materiaId, grade)}";
							}
							log.Information(obj + (string?)obj2, Array.Empty<object>());
						}
						else
						{
							unresolved++;
							Plugin.Log.Warning($"EchoSim: {GearCatalog.Label(slot)} carries materia id {materiaId} grade {grade}, which didn't resolve. {MateriaCatalog.WhyUnresolved(materiaId, grade)}", Array.Empty<object>());
						}
					}
				}
				Plugin.Log.Information($"EchoSim: {GearCatalog.Label(slot)} item {((InventoryItem)item).ItemId} - {count} materia slot(s) reported, {list.Count} resolved, {unresolved} unresolved.", Array.Empty<object>());
				if (list.Count > 0)
				{
					melds[GearCatalog.Label(slot)] = list;
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "Could not read equipped materia", Array.Empty<object>());
		}
		return melds;
	}

	public unsafe static List<int>? FindMeldsForItem(uint itemId)
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		if (itemId == 0)
		{
			return null;
		}
		try
		{
			InventoryManager* inventory = InventoryManager.Instance();
			if (inventory == null)
			{
				return null;
			}
			InventoryType[] searchContainers = SearchContainers;
			foreach (InventoryType containerType in searchContainers)
			{
				InventoryContainer* container = ((InventoryManager)inventory).GetInventoryContainer(containerType);
				if (container == null || !((InventoryContainer)container).IsLoaded)
				{
					continue;
				}
				for (int j = 0; j < ((InventoryContainer)container).Size; j++)
				{
					InventoryItem* item = ((InventoryContainer)container).GetInventorySlot(j);
					if (item == null || ((InventoryItem)item).ItemId != itemId)
					{
						continue;
					}
					List<int> melds = new List<int>();
					byte count = ((InventoryItem)item).GetMateriaCount();
					for (byte m = 0; m < count; m++)
					{
						ushort materiaId = ((InventoryItem)item).GetMateriaId(m);
						if (materiaId != 0)
						{
							MateriaOption? materiaOption = MateriaCatalog.FromEquipped(materiaId, ((InventoryItem)item).GetMateriaGrade(m));
							if (materiaOption.HasValue)
							{
								melds.Add(materiaOption.GetValueOrDefault().Encoded);
							}
						}
					}
					return melds;
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, $"Could not search for item {itemId}", Array.Empty<object>());
		}
		return null;
	}

	public unsafe static Dictionary<string, uint> ReadEquippedSelection()
	{
		Dictionary<string, uint> selection = new Dictionary<string, uint>();
		try
		{
			InventoryManager* inventory = InventoryManager.Instance();
			InventoryContainer* equipped = ((inventory == null) ? null : ((InventoryManager)inventory).GetInventoryContainer((InventoryType)1000));
			if (equipped == null)
			{
				return selection;
			}
			(int, GearSlot)[] slotLayout = SlotLayout;
			for (int i = 0; i < slotLayout.Length; i++)
			{
				var (index, slot) = slotLayout[i];
				if (index < ((InventoryContainer)equipped).Size)
				{
					InventoryItem* item = ((InventoryContainer)equipped).GetInventorySlot(index);
					if (item != null && ((InventoryItem)item).ItemId != 0)
					{
						selection[GearCatalog.Label(slot)] = ((InventoryItem)item).ItemId;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "Could not read equipped gear", Array.Empty<object>());
		}
		return selection;
	}

	private unsafe static bool TryReadWeapon(out int weaponDamage, out double delaySeconds)
	{
		weaponDamage = 0;
		delaySeconds = 2.56;
		InventoryManager* inventory = InventoryManager.Instance();
		if (inventory == null)
		{
			return false;
		}
		InventoryContainer* equipped = ((InventoryManager)inventory).GetInventoryContainer((InventoryType)1000);
		if (equipped == null || ((InventoryContainer)equipped).Size == 0)
		{
			return false;
		}
		InventoryItem* mainHand = ((InventoryContainer)equipped).GetInventorySlot(0);
		if (mainHand == null || ((InventoryItem)mainHand).ItemId == 0)
		{
			return false;
		}
		Item item = default(Item);
		if (!Plugin.DataManager.GetExcelSheet<Item>((ClientLanguage?)null, (string)null).TryGetRow(((InventoryItem)mainHand).ItemId, ref item))
		{
			return false;
		}
		weaponDamage = ((Item)(ref item)).DamagePhys;
		delaySeconds = (double)(int)((Item)(ref item)).Delayms / 1000.0;
		return weaponDamage > 0;
	}

	static GearReader()
	{
		InventoryType[] array = new InventoryType[15];
		RuntimeHelpers.InitializeArray(array, (RuntimeFieldHandle)/*OpCode not supported: LdMemberToken*/);
		SearchContainers = (InventoryType[])(object)array;
	}
}
