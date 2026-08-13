using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Summoner;

public static class SummonerData
{
	public const double SummonerFalloff = 0.5;

	public const double EgiAssaultFalloff = 0.6;

	public const double Ruin4Falloff = 0.6;

	public const double PetPotencyMultiplier = 0.775;

	public static readonly string[] DemiCycle = new string[4] { "Summon Solar Bahamut", "Summon Bahamut", "Summon Solar Bahamut", "Summon Phoenix" };

	public const int TranceCasts = 6;

	public const double TranceDuration = 15.0;

	public const int WavesPerTrance = 4;

	public const int LuxwavePotency = 180;

	public const int WyrmwavePotency = 150;

	public const int ScarletFlamePotency = 150;

	public static readonly string[] EgiCycle = new string[3] { "Summon Titan II", "Summon Garuda II", "Summon Ifrit II" };

	public const int GemshineCasts = 4;

	public const int AetherflowStacks = 2;

	public const double EnergyDrainCooldown = 60.0;

	public const double FavorDuration = 30.0;

	public const double FurtherRuinDuration = 60.0;

	public const double RubysGlimmerDuration = 30.0;

	public const double SearingLightDuration = 20.0;

	public const double SearingLightBonus = 1.05;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Ruin III"] = new ActionDef
		{
			Name = "Ruin III",
			Kind = ActionKind.Gcd,
			Potency = 400,
			CastTime = 1.5
		},
		["Ruin IV"] = new ActionDef
		{
			Name = "Ruin IV",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 520
		},
		["Summon Solar Bahamut"] = new ActionDef
		{
			Name = "Summon Solar Bahamut",
			Kind = ActionKind.Gcd,
			Cooldown = 60.0,
			SharesCooldownWith = new string[2] { "Summon Bahamut", "Summon Phoenix" }
		},
		["Summon Bahamut"] = new ActionDef
		{
			Name = "Summon Bahamut",
			Kind = ActionKind.Gcd,
			Cooldown = 60.0,
			SharesCooldownWith = new string[2] { "Summon Solar Bahamut", "Summon Phoenix" }
		},
		["Summon Phoenix"] = new ActionDef
		{
			Name = "Summon Phoenix",
			Kind = ActionKind.Gcd,
			Cooldown = 60.0,
			SharesCooldownWith = new string[2] { "Summon Solar Bahamut", "Summon Bahamut" }
		},
		["Umbral Impulse"] = new ActionDef
		{
			Name = "Umbral Impulse",
			Kind = ActionKind.Gcd,
			Potency = 640
		},
		["Astral Impulse"] = new ActionDef
		{
			Name = "Astral Impulse",
			Kind = ActionKind.Gcd,
			Potency = 500
		},
		["Fountain of Fire"] = new ActionDef
		{
			Name = "Fountain of Fire",
			Kind = ActionKind.Gcd,
			Potency = 580
		},
		["Sunflare"] = new ActionDef
		{
			Name = "Sunflare",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.OffGcd,
			Potency = 1000
		},
		["Deathflare"] = new ActionDef
		{
			Name = "Deathflare",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.OffGcd,
			Potency = 500
		},
		["Rekindle"] = new ActionDef
		{
			Name = "Rekindle",
			Kind = ActionKind.OffGcd,
			Potency = 0
		},
		["Enkindle Solar Bahamut"] = new ActionDef
		{
			Name = "Enkindle Solar Bahamut",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.OffGcd,
			Potency = 1500,
			Cooldown = 20.0
		},
		["Enkindle Bahamut"] = new ActionDef
		{
			Name = "Enkindle Bahamut",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.OffGcd,
			Potency = 1300,
			Cooldown = 20.0
		},
		["Enkindle Phoenix"] = new ActionDef
		{
			Name = "Enkindle Phoenix",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.OffGcd,
			Potency = 1300,
			Cooldown = 20.0
		},
		["Summon Ifrit II"] = new ActionDef
		{
			Name = "Summon Ifrit II",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.Gcd,
			Potency = 800
		},
		["Summon Titan II"] = new ActionDef
		{
			Name = "Summon Titan II",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.Gcd,
			Potency = 800
		},
		["Summon Garuda II"] = new ActionDef
		{
			Name = "Summon Garuda II",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.Gcd,
			Potency = 800
		},
		["Ruby Catastrophe"] = new ActionDef
		{
			Name = "Ruby Catastrophe",
			Kind = ActionKind.Gcd,
			Potency = 210,
			CastTime = 3.0,
			MaxTargets = 8
		},
		["Topaz Catastrophe"] = new ActionDef
		{
			Name = "Topaz Catastrophe",
			Kind = ActionKind.Gcd,
			Potency = 140,
			MaxTargets = 8
		},
		["Emerald Catastrophe"] = new ActionDef
		{
			Name = "Emerald Catastrophe",
			Kind = ActionKind.Gcd,
			Potency = 100,
			MaxTargets = 8
		},
		["Umbral Flare"] = new ActionDef
		{
			Name = "Umbral Flare",
			Kind = ActionKind.Gcd,
			Potency = 300,
			MaxTargets = 8
		},
		["Astral Flare"] = new ActionDef
		{
			Name = "Astral Flare",
			Kind = ActionKind.Gcd,
			Potency = 180,
			MaxTargets = 8
		},
		["Brand of Purgatory"] = new ActionDef
		{
			Name = "Brand of Purgatory",
			Kind = ActionKind.Gcd,
			Potency = 240,
			MaxTargets = 8
		},
		["Ruby Rite"] = new ActionDef
		{
			Name = "Ruby Rite",
			Kind = ActionKind.Gcd,
			Potency = 620,
			CastTime = 2.8,
			BaseRecast = 3.0
		},
		["Topaz Rite"] = new ActionDef
		{
			Name = "Topaz Rite",
			Kind = ActionKind.Gcd,
			Potency = 340
		},
		["Emerald Rite"] = new ActionDef
		{
			Name = "Emerald Rite",
			Kind = ActionKind.Gcd,
			Potency = 280,
			BaseRecast = 1.5
		},
		["Crimson Cyclone"] = new ActionDef
		{
			Name = "Crimson Cyclone",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 560
		},
		["Crimson Strike"] = new ActionDef
		{
			Name = "Crimson Strike",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 560
		},
		["Slipstream"] = new ActionDef
		{
			Name = "Slipstream",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 520,
			CastTime = 3.0,
			BaseRecast = 3.5
		},
		["Mountain Buster"] = new ActionDef
		{
			Name = "Mountain Buster",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.OffGcd,
			Potency = 160
		},
		["Energy Drain"] = new ActionDef
		{
			Name = "Energy Drain",
			Kind = ActionKind.OffGcd,
			Potency = 200,
			Cooldown = 60.0
		},
		["Necrotize"] = new ActionDef
		{
			Name = "Necrotize",
			Kind = ActionKind.OffGcd,
			Potency = 500
		},
		["Searing Light"] = new ActionDef
		{
			Name = "Searing Light",
			Kind = ActionKind.OffGcd,
			Cooldown = 120.0
		},
		["Searing Flash"] = new ActionDef
		{
			Name = "Searing Flash",
			MaxTargets = 8,
			Kind = ActionKind.OffGcd,
			Potency = 700
		},
		["Swiftcast"] = new ActionDef
		{
			Name = "Swiftcast",
			Kind = ActionKind.OffGcd,
			Cooldown = 60.0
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

	public static bool IsPetAction(string name)
	{
		switch (name)
		{
		case "Summon Ifrit II":
		case "Summon Titan II":
		case "Summon Garuda II":
		case "Enkindle Solar Bahamut":
		case "Enkindle Bahamut":
		case "Enkindle Phoenix":
			return true;
		default:
			return false;
		}
	}

	public static string AreaFillerFor(string demi)
	{
		if (!(demi == "Summon Solar Bahamut"))
		{
			if (demi == "Summon Bahamut")
			{
				return "Astral Flare";
			}
			return "Brand of Purgatory";
		}
		return "Umbral Flare";
	}

	public static string FillerFor(string demi)
	{
		if (!(demi == "Summon Solar Bahamut"))
		{
			if (demi == "Summon Bahamut")
			{
				return "Astral Impulse";
			}
			return "Fountain of Fire";
		}
		return "Umbral Impulse";
	}

	public static string EnkindleFor(string demi)
	{
		if (!(demi == "Summon Solar Bahamut"))
		{
			if (demi == "Summon Bahamut")
			{
				return "Enkindle Bahamut";
			}
			return "Enkindle Phoenix";
		}
		return "Enkindle Solar Bahamut";
	}

	public static string AstralFlowFor(string demi)
	{
		if (!(demi == "Summon Solar Bahamut"))
		{
			if (demi == "Summon Bahamut")
			{
				return "Deathflare";
			}
			return "Rekindle";
		}
		return "Sunflare";
	}

	public static (string Name, int Potency) WaveFor(string demi)
	{
		if (!(demi == "Summon Solar Bahamut"))
		{
			if (demi == "Summon Bahamut")
			{
				return (Name: "Wyrmwave", Potency: 150);
			}
			return (Name: "Scarlet Flame", Potency: 150);
		}
		return (Name: "Luxwave", Potency: 180);
	}

	public static string AreaGemshineFor(string egi)
	{
		if (!(egi == "Summon Ifrit II"))
		{
			if (egi == "Summon Titan II")
			{
				return "Topaz Catastrophe";
			}
			return "Emerald Catastrophe";
		}
		return "Ruby Catastrophe";
	}

	public static string GemshineFor(string egi)
	{
		if (!(egi == "Summon Ifrit II"))
		{
			if (egi == "Summon Titan II")
			{
				return "Topaz Rite";
			}
			return "Emerald Rite";
		}
		return "Ruby Rite";
	}
}
