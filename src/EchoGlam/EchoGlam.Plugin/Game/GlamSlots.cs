using System;
using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using Lumina.Excel.Sheets;

namespace EchoGlam.Game;

public static class GlamSlots
{
	public static readonly GlamSlot[] All = new GlamSlot[12]
	{
		GlamSlot.MainHand,
		GlamSlot.OffHand,
		GlamSlot.Head,
		GlamSlot.Body,
		GlamSlot.Hands,
		GlamSlot.Legs,
		GlamSlot.Feet,
		GlamSlot.Ears,
		GlamSlot.Neck,
		GlamSlot.Wrists,
		GlamSlot.RingR,
		GlamSlot.RingL
	};

	public static readonly GlamSlot[] Armour = new GlamSlot[10]
	{
		GlamSlot.Head,
		GlamSlot.Body,
		GlamSlot.Hands,
		GlamSlot.Legs,
		GlamSlot.Feet,
		GlamSlot.Ears,
		GlamSlot.Neck,
		GlamSlot.Wrists,
		GlamSlot.RingR,
		GlamSlot.RingL
	};

	public static bool IsWeapon(this GlamSlot slot)
	{
		if ((uint)slot <= 1u)
		{
			return true;
		}
		return false;
	}

	public static string Label(this GlamSlot slot)
	{
		return slot switch
		{
			GlamSlot.MainHand => "Main Hand", 
			GlamSlot.OffHand => "Off Hand", 
			GlamSlot.Head => "Head", 
			GlamSlot.Body => "Body", 
			GlamSlot.Hands => "Hands", 
			GlamSlot.Legs => "Legs", 
			GlamSlot.Feet => "Feet", 
			GlamSlot.Ears => "Earrings", 
			GlamSlot.Neck => "Necklace", 
			GlamSlot.Wrists => "Bracelets", 
			GlamSlot.RingR => "Ring (Right)", 
			GlamSlot.RingL => "Ring (Left)", 
			_ => slot.ToString(), 
		};
	}

	public static EquipmentSlot ToEquipmentSlot(this GlamSlot slot)
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		return (EquipmentSlot)(slot switch
		{
			GlamSlot.Head => 0, 
			GlamSlot.Body => 1, 
			GlamSlot.Hands => 2, 
			GlamSlot.Legs => 3, 
			GlamSlot.Feet => 4, 
			GlamSlot.Ears => 5, 
			GlamSlot.Neck => 6, 
			GlamSlot.Wrists => 7, 
			GlamSlot.RingR => 8, 
			GlamSlot.RingL => 9, 
			_ => throw new ArgumentOutOfRangeException("slot", slot, "Weapons are not equipment slots - use ToWeaponSlot."), 
		});
	}

	public static WeaponSlot ToWeaponSlot(this GlamSlot slot)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		return (WeaponSlot)(slot switch
		{
			GlamSlot.MainHand => 0, 
			GlamSlot.OffHand => 1, 
			_ => throw new ArgumentOutOfRangeException("slot", slot, "Only the two weapons are weapon slots."), 
		});
	}

	public static List<GlamSlot> SlotsFor(EquipSlotCategory category)
	{
		List<GlamSlot> slots = new List<GlamSlot>(2);
		if (((EquipSlotCategory)(ref category)).MainHand == 1)
		{
			slots.Add(GlamSlot.MainHand);
		}
		if (((EquipSlotCategory)(ref category)).OffHand == 1)
		{
			slots.Add(GlamSlot.OffHand);
		}
		if (((EquipSlotCategory)(ref category)).Head == 1)
		{
			slots.Add(GlamSlot.Head);
		}
		if (((EquipSlotCategory)(ref category)).Body == 1)
		{
			slots.Add(GlamSlot.Body);
		}
		if (((EquipSlotCategory)(ref category)).Gloves == 1)
		{
			slots.Add(GlamSlot.Hands);
		}
		if (((EquipSlotCategory)(ref category)).Legs == 1)
		{
			slots.Add(GlamSlot.Legs);
		}
		if (((EquipSlotCategory)(ref category)).Feet == 1)
		{
			slots.Add(GlamSlot.Feet);
		}
		if (((EquipSlotCategory)(ref category)).Ears == 1)
		{
			slots.Add(GlamSlot.Ears);
		}
		if (((EquipSlotCategory)(ref category)).Neck == 1)
		{
			slots.Add(GlamSlot.Neck);
		}
		if (((EquipSlotCategory)(ref category)).Wrists == 1)
		{
			slots.Add(GlamSlot.Wrists);
		}
		if (((EquipSlotCategory)(ref category)).FingerL == 1 || ((EquipSlotCategory)(ref category)).FingerR == 1)
		{
			slots.Add(GlamSlot.RingR);
			slots.Add(GlamSlot.RingL);
		}
		return slots;
	}
}
