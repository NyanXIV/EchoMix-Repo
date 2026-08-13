using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Ninja;

public static class NinjaData
{
	public const int MaxNinki = 100;

	public const int MaxKazematoi = 5;

	public const int MaxRaijuStacks = 3;

	public const int SpenderCost = 50;

	public const int BunshinShadowPotency = 160;

	public const int BunshinAreaShadowPotency = 80;

	public const int KazematoiBonus = 100;

	public const double PetPotencyMultiplier = 0.92;

	public const double KassatsuMulti = 1.3;

	public const double KunaisBaneMulti = 1.1;

	public const double DokumoriMulti = 1.05;

	public const double TenChiJinRecast = 1.0;

	public const double MudraRecast = 20.0;

	public const int MudraMaxCharges = 2;

	public static readonly HashSet<string> PetActions = new HashSet<string> { "Phantom Kamaitachi", "Bunshin" };

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Spinning Edge"] = new ActionDef
		{
			Name = "Spinning Edge",
			Kind = ActionKind.Gcd,
			Potency = 300,
			IsComboStarter = true
		},
		["Gust Slash"] = new ActionDef
		{
			Name = "Gust Slash",
			Kind = ActionKind.Gcd,
			Potency = 240,
			ComboPotency = 400,
			ComboFrom = "Spinning Edge"
		},
		["Aeolian Edge"] = new ActionDef
		{
			Name = "Aeolian Edge",
			PositionalBonus = 60,
			Kind = ActionKind.Gcd,
			Potency = 280,
			ComboPotency = 460,
			ComboFrom = "Gust Slash"
		},
		["Armor Crush"] = new ActionDef
		{
			Name = "Armor Crush",
			PositionalBonus = 60,
			Kind = ActionKind.Gcd,
			Potency = 300,
			ComboPotency = 500,
			ComboFrom = "Gust Slash"
		},
		["Death Blossom"] = new ActionDef
		{
			Name = "Death Blossom",
			Kind = ActionKind.Gcd,
			Potency = 100,
			IsComboStarter = true,
			MaxTargets = 8
		},
		["Hakke Mujinsatsu"] = new ActionDef
		{
			Name = "Hakke Mujinsatsu",
			Kind = ActionKind.Gcd,
			Potency = 100,
			ComboPotency = 120,
			ComboFrom = "Death Blossom",
			MaxTargets = 8
		},
		["Katon"] = new ActionDef
		{
			Name = "Katon",
			Kind = ActionKind.Ninjutsu,
			Potency = 350,
			MudraCost = 2,
			SharesCooldownWith = new string[1] { "Mudra" },
			MaxTargets = 8
		},
		["Goka Mekkyaku"] = new ActionDef
		{
			Name = "Goka Mekkyaku",
			Kind = ActionKind.Ninjutsu,
			Potency = 850,
			MudraCost = 2,
			MaxTargets = 8
		},
		["Hellfrog Medium"] = new ActionDef
		{
			Name = "Hellfrog Medium",
			Kind = ActionKind.OffGcd,
			Potency = 250,
			Cooldown = 1.0,
			SharesCooldownWith = new string[1] { "Bhavacakra" },
			MaxTargets = 8
		},
		["Deathfrog Medium"] = new ActionDef
		{
			Name = "Deathfrog Medium",
			Kind = ActionKind.OffGcd,
			Potency = 400,
			Cooldown = 1.0,
			SharesCooldownWith = new string[1] { "Bhavacakra" },
			MaxTargets = 8
		},
		["Phantom Kamaitachi"] = new ActionDef
		{
			Name = "Phantom Kamaitachi",
			Kind = ActionKind.Gcd,
			Potency = 700,
			PreservesCombo = true,
			MaxTargets = 8
		},
		["Fleeting Raiju"] = new ActionDef
		{
			Name = "Fleeting Raiju",
			Kind = ActionKind.Gcd,
			Potency = 700,
			PreservesCombo = true
		},
		["Fuma Shuriken"] = new ActionDef
		{
			Name = "Fuma Shuriken",
			Kind = ActionKind.Ninjutsu,
			Potency = 500,
			MudraCost = 1,
			SharesCooldownWith = new string[1] { "Mudra" }
		},
		["Raiton"] = new ActionDef
		{
			Name = "Raiton",
			Kind = ActionKind.Ninjutsu,
			Potency = 740,
			MudraCost = 2,
			SharesCooldownWith = new string[1] { "Mudra" }
		},
		["Suiton"] = new ActionDef
		{
			Name = "Suiton",
			Kind = ActionKind.Ninjutsu,
			Potency = 580,
			MudraCost = 3,
			SharesCooldownWith = new string[1] { "Mudra" }
		},
		["Hyosho Ranryu"] = new ActionDef
		{
			Name = "Hyosho Ranryu",
			Kind = ActionKind.Ninjutsu,
			Potency = 1300,
			MudraCost = 2
		},
		["Fuma Shuriken (TCJ)"] = new ActionDef
		{
			Name = "Fuma Shuriken (TCJ)",
			Kind = ActionKind.Ninjutsu,
			Potency = 500,
			FixedRecast = 1.0
		},
		["Raiton (TCJ)"] = new ActionDef
		{
			Name = "Raiton (TCJ)",
			Kind = ActionKind.Ninjutsu,
			Potency = 740,
			FixedRecast = 1.0
		},
		["Suiton (TCJ)"] = new ActionDef
		{
			Name = "Suiton (TCJ)",
			Kind = ActionKind.Ninjutsu,
			Potency = 580,
			FixedRecast = 1.0
		},
		["Kassatsu"] = new ActionDef
		{
			Name = "Kassatsu",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 60.0
		},
		["Dokumori"] = new ActionDef
		{
			Name = "Dokumori",
			Kind = ActionKind.OffGcd,
			Potency = 400,
			Cooldown = 120.0,
			MaxTargets = 8
		},
		["Kunai's Bane"] = new ActionDef
		{
			Name = "Kunai's Bane",
			Kind = ActionKind.OffGcd,
			Potency = 700,
			Cooldown = 60.0,
			MaxTargets = 8
		},
		["Dream Within a Dream"] = new ActionDef
		{
			Name = "Dream Within a Dream",
			Kind = ActionKind.OffGcd,
			Potency = 180,
			Cooldown = 60.0
		},
		["Bhavacakra"] = new ActionDef
		{
			Name = "Bhavacakra",
			Kind = ActionKind.OffGcd,
			Potency = 400,
			Cooldown = 1.0
		},
		["Zesho Meppo"] = new ActionDef
		{
			Name = "Zesho Meppo",
			Kind = ActionKind.OffGcd,
			Potency = 700,
			Cooldown = 1.0,
			SharesCooldownWith = new string[1] { "Bhavacakra" }
		},
		["Ten Chi Jin"] = new ActionDef
		{
			Name = "Ten Chi Jin",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 120.0
		},
		["Tenri Jindo"] = new ActionDef
		{
			Name = "Tenri Jindo",
			Kind = ActionKind.OffGcd,
			Potency = 1100,
			Cooldown = 1.0,
			MaxTargets = 8
		},
		["Meisui"] = new ActionDef
		{
			Name = "Meisui",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 120.0
		},
		["Bunshin"] = new ActionDef
		{
			Name = "Bunshin",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 90.0
		},
		["Gemdraught"] = new ActionDef
		{
			Name = "Gemdraught",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 270.0
		}
	};

	public static ActionDef Get(string name)
	{
		return Actions[name];
	}
}
