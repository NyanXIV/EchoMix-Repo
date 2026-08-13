using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.Inventory;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace EchoGlam.Game;

public sealed class Wardrobe
{
	private readonly ItemCatalogue catalogue;

	private readonly Dictionary<GlamSlot, GlamEntry> desired = new Dictionary<GlamSlot, GlamEntry>();

	private readonly Dictionary<GlamSlot, EquipmentModelId> baseline = new Dictionary<GlamSlot, EquipmentModelId>();

	private readonly Dictionary<GlamSlot, WeaponModelId> weaponBaseline = new Dictionary<GlamSlot, WeaponModelId>();

	private CustomizeSet? desiredAppearance;

	private CustomizeSet? appearanceBaseline;

	private long lastRedrawTick;

	private const long RedrawCooldownMs = 500L;

	private WeaponModelId? offHandFollow;

	public bool Active
	{
		get
		{
			if (desired.Count <= 0)
			{
				return desiredAppearance != null;
			}
			return true;
		}
	}

	public bool HasAppearanceOverride => desiredAppearance != null;

	public CustomizeSet? CurrentAppearance => desiredAppearance?.Clone();

	public IReadOnlyDictionary<GlamSlot, GlamEntry> Current => desired;

	public Wardrobe(ItemCatalogue catalogue)
	{
		this.catalogue = catalogue;
	}

	public GlamEntry? EntryFor(GlamSlot slot)
	{
		if (!desired.TryGetValue(slot, out var e))
		{
			return null;
		}
		return e;
	}

	public void Set(GlamSlot slot, uint itemId, byte stain0 = 0, byte stain1 = 0)
	{
		desired[slot] = new GlamEntry(itemId, stain0, stain1);
		Apply();
	}

	public void SetDye(GlamSlot slot, byte stain0, byte stain1)
	{
		if (desired.TryGetValue(slot, out var entry))
		{
			desired[slot] = entry with
			{
				Stain0 = stain0,
				Stain1 = stain1
			};
			Apply();
		}
	}

	public void Clear(GlamSlot slot)
	{
		if (desired.Remove(slot))
		{
			RestoreSlot(slot);
		}
	}

	public void SetAppearance(CustomizeSet set)
	{
		if (Appearance.LayoutTrusted)
		{
			desiredAppearance = set.Clone();
			Apply();
		}
	}

	public unsafe void ClearAppearance()
	{
		if (desiredAppearance != null)
		{
			desiredAppearance = null;
			Character* character = LocalCharacter();
			if (character != null && appearanceBaseline != null)
			{
				Appearance.Write(character, appearanceBaseline);
				Redraw(character);
			}
		}
	}

	public void RevertAll()
	{
		foreach (GlamSlot slot in new List<GlamSlot>(desired.Keys))
		{
			RestoreSlot(slot);
		}
		WeaponModelId? val = offHandFollow;
		if (val.HasValue)
		{
			RestoreSlot(GlamSlot.OffHand);
			offHandFollow = null;
		}
		desired.Clear();
		ClearAppearance();
	}

	public void Wear(IReadOnlyDictionary<GlamSlot, GlamEntry> look)
	{
		foreach (GlamSlot slot in new List<GlamSlot>(desired.Keys))
		{
			if (!look.ContainsKey(slot))
			{
				RestoreSlot(slot);
			}
		}
		desired.Clear();
		foreach (var (slot2, entry) in look)
		{
			desired[slot2] = entry;
		}
		Apply();
	}

	public unsafe Dictionary<GlamSlot, GlamEntry> CaptureWorn()
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Expected I4, but got Unknown
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		Dictionary<GlamSlot, GlamEntry> look = new Dictionary<GlamSlot, GlamEntry>();
		Character* character = LocalCharacter();
		if (character == null)
		{
			return look;
		}
		DrawDataContainer* draw = &((Character)character).DrawData;
		GlamSlot[] armour = GlamSlots.Armour;
		foreach (GlamSlot slot in armour)
		{
			EquipmentModelId model = ((DrawDataContainer)draw).EquipmentModelIds[(int)slot.ToEquipmentSlot()];
			if (model.Id != 0)
			{
				GlamItem equipped = EquippedMatching(slot, model.Id, 0, model.Variant);
				GlamItem item = equipped ?? catalogue.ResolveByModel(slot, model.Id, 0, model.Variant);
				if ((object)item != null)
				{
					GlamItem found = item;
					look[slot] = new GlamEntry(found.ItemId, model.Stain0, model.Stain1);
				}
			}
		}
		armour = new GlamSlot[2]
		{
			GlamSlot.MainHand,
			GlamSlot.OffHand
		};
		foreach (GlamSlot slot2 in armour)
		{
			WeaponModelId model2 = ((DrawDataContainer)draw).Weapon(slot2.ToWeaponSlot()).ModelId;
			if (model2.Id != 0)
			{
				GlamItem item2 = EquippedMatching(slot2, model2.Id, model2.Type, (byte)model2.Variant) ?? catalogue.ResolveByModel(slot2, model2.Id, model2.Type, (byte)model2.Variant);
				if ((object)item2 != null)
				{
					GlamItem found2 = item2;
					look[slot2] = new GlamEntry(found2.ItemId, model2.Stain0, 0);
				}
			}
		}
		return look;
	}

	private GlamItem? EquippedMatching(GlamSlot slot, ushort modelId, ushort modelType, byte variant)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		ReadOnlySpan<GameInventoryItem> inventoryItems = Plugin.GameInventory.GetInventoryItems((GameInventoryType)1000);
		for (int i = 0; i < inventoryItems.Length; i++)
		{
			GameInventoryItem equipped = inventoryItems[i];
			if (((GameInventoryItem)(ref equipped)).ItemId != 0)
			{
				uint itemId = ((((GameInventoryItem)(ref equipped)).GlamourId != 0) ? ((GameInventoryItem)(ref equipped)).GlamourId : ((GameInventoryItem)(ref equipped)).ItemId) % 1000000;
				GlamItem item = catalogue.Resolve(itemId);
				if (!item.IsNone && catalogue.FitsSlot(slot, item.ItemId) && item.ModelId == modelId && item.ModelType == modelType && item.ModelVariant == variant)
				{
					return item;
				}
			}
		}
		return null;
	}

	public unsafe void Tick()
	{
		Character* character = LocalCharacter();
		if (character != null)
		{
			Appearance.VerifyLayout(character);
			DropUnusableWeapons();
			FollowMainHandWithOffHand();
			CaptureBaselines(character);
			if (Active)
			{
				ApplyTo(character);
			}
		}
	}

	private static uint CurrentJob()
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
		if (localPlayer == null)
		{
			return 0u;
		}
		return ((ICharacter)localPlayer).ClassJob.RowId;
	}

	public static bool JobCanUse(GlamItem item, uint job)
	{
		if (job != 0 && !item.IsNone)
		{
			return item.UsableBy(job);
		}
		return true;
	}

	private void DropUnusableWeapons()
	{
		if (!catalogue.Ready)
		{
			return;
		}
		uint job = CurrentJob();
		if (job == 0)
		{
			return;
		}
		GlamSlot[] array = new GlamSlot[2]
		{
			GlamSlot.MainHand,
			GlamSlot.OffHand
		};
		foreach (GlamSlot slot in array)
		{
			if (desired.TryGetValue(slot, out var entry) && !JobCanUse(catalogue.Resolve(entry.ItemId), job))
			{
				desired.Remove(slot);
				weaponBaseline.Remove(slot);
			}
		}
	}

	private WeaponModelId? OffHandFollow()
	{
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		if (desired.ContainsKey(GlamSlot.OffHand))
		{
			return null;
		}
		if (!desired.TryGetValue(GlamSlot.MainHand, out var main))
		{
			return null;
		}
		GlamItem item = catalogue.Resolve(main.ItemId);
		if (item.IsNone)
		{
			return default(WeaponModelId);
		}
		if (!item.HasPairedOffHand)
		{
			return null;
		}
		return new WeaponModelId
		{
			Id = item.SubModelId,
			Type = item.SubModelType,
			Variant = item.SubModelVariant,
			Stain0 = main.Stain0
		};
	}

	private void FollowMainHandWithOffHand()
	{
		WeaponModelId? follow = OffHandFollow();
		WeaponModelId? val = offHandFollow;
		if (val.HasValue && !follow.HasValue)
		{
			RestoreSlot(GlamSlot.OffHand);
		}
		offHandFollow = follow;
	}

	private unsafe void Apply()
	{
		Character* character = LocalCharacter();
		if (character != null)
		{
			ApplyTo(character);
		}
	}

	private unsafe void CaptureBaselines(Character* character)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Expected I4, but got Unknown
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		DrawDataContainer* draw = &((Character)character).DrawData;
		GlamSlot[] armour = GlamSlots.Armour;
		foreach (GlamSlot slot in armour)
		{
			if (!desired.ContainsKey(slot))
			{
				baseline[slot] = ((DrawDataContainer)draw).EquipmentModelIds[(int)slot.ToEquipmentSlot()];
			}
		}
		armour = new GlamSlot[2]
		{
			GlamSlot.MainHand,
			GlamSlot.OffHand
		};
		foreach (GlamSlot slot2 in armour)
		{
			if (desired.ContainsKey(slot2))
			{
				continue;
			}
			if (slot2 == GlamSlot.OffHand)
			{
				WeaponModelId? val = offHandFollow;
				if (val.HasValue)
				{
					continue;
				}
			}
			weaponBaseline[slot2] = ((DrawDataContainer)draw).Weapon(slot2.ToWeaponSlot()).ModelId;
		}
		if (desiredAppearance == null)
		{
			appearanceBaseline = Appearance.Read(character);
		}
	}

	private unsafe void ApplyTo(Character* character)
	{
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		DrawDataContainer* draw = &((Character)character).DrawData;
		foreach (KeyValuePair<GlamSlot, GlamEntry> item2 in desired)
		{
			item2.Deconstruct(out var key, out var value);
			GlamSlot slot = key;
			GlamEntry entry = value;
			GlamItem item = catalogue.Resolve(entry.ItemId);
			if (slot.IsWeapon())
			{
				ApplyWeapon(draw, slot, item, entry);
			}
			else
			{
				ApplyArmour(draw, slot, item, entry);
			}
		}
		WeaponModelId? val = offHandFollow;
		if (val.HasValue)
		{
			WeaponModelId off = val.GetValueOrDefault();
			ApplyWeaponModel(draw, GlamSlot.OffHand, off);
		}
		ApplyAppearance(character);
	}

	private unsafe void ApplyArmour(DrawDataContainer* draw, GlamSlot slot, GlamItem item, GlamEntry entry)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Expected I4, but got Unknown
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		EquipmentSlot target = slot.ToEquipmentSlot();
		EquipmentModelId current = ((DrawDataContainer)draw).EquipmentModelIds[(int)target];
		EquipmentModelId wanted = new EquipmentModelId
		{
			Id = item.ModelId,
			Variant = item.ModelVariant,
			Stain0 = entry.Stain0,
			Stain1 = entry.Stain1
		};
		if (current.Id != wanted.Id || current.Variant != wanted.Variant || current.Stain0 != wanted.Stain0 || current.Stain1 != wanted.Stain1)
		{
			((DrawDataContainer)draw).LoadEquipment(target, &wanted, true);
		}
	}

	private unsafe static void ApplyWeapon(DrawDataContainer* draw, GlamSlot slot, GlamItem item, GlamEntry entry)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		ApplyWeaponModel(draw, slot, new WeaponModelId
		{
			Id = item.ModelId,
			Type = item.ModelType,
			Variant = item.ModelVariant,
			Stain0 = entry.Stain0
		});
	}

	private unsafe static void ApplyWeaponModel(DrawDataContainer* draw, GlamSlot slot, WeaponModelId wanted)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		WeaponSlot target = slot.ToWeaponSlot();
		WeaponModelId current = ((DrawDataContainer)draw).Weapon(target).ModelId;
		if (current.Id != wanted.Id || current.Type != wanted.Type || current.Variant != wanted.Variant || current.Stain0 != wanted.Stain0)
		{
			((DrawDataContainer)draw).LoadWeapon(target, wanted, (byte)0, (byte)0, (byte)0, (byte)0, false);
		}
	}

	private unsafe void ApplyAppearance(Character* character)
	{
		if (desiredAppearance != null && Appearance.LayoutTrusted && !Appearance.Read(character).SameAs(desiredAppearance))
		{
			long now = Environment.TickCount64;
			if (now - lastRedrawTick >= 500)
			{
				lastRedrawTick = now;
				Appearance.Write(character, desiredAppearance);
				Redraw(character);
			}
		}
	}

	private unsafe void RestoreSlot(GlamSlot slot)
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		Character* character = LocalCharacter();
		if (character == null)
		{
			return;
		}
		DrawDataContainer* draw = &((Character)character).DrawData;
		EquipmentModelId model;
		if (slot.IsWeapon())
		{
			if (weaponBaseline.TryGetValue(slot, out var weapon))
			{
				((DrawDataContainer)draw).LoadWeapon(slot.ToWeaponSlot(), weapon, (byte)0, (byte)0, (byte)0, (byte)0, false);
			}
		}
		else if (baseline.TryGetValue(slot, out model))
		{
			((DrawDataContainer)draw).LoadEquipment(slot.ToEquipmentSlot(), &model, true);
		}
	}

	private unsafe static void Redraw(Character* character)
	{
		((GameObject)(&((Character)character).GameObject)).DisableDraw();
		((GameObject)(&((Character)character).GameObject)).EnableDraw();
	}

	private unsafe static Character* LocalCharacter()
	{
		IPlayerCharacter player = Plugin.ObjectTable.LocalPlayer;
		if (player != null)
		{
			return (Character*)((IGameObject)player).Address;
		}
		return null;
	}
}
