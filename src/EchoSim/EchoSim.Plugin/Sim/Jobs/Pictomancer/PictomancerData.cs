using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Pictomancer;

public static class PictomancerData
{
	public const double PictomancerFalloff = 0.7;

	public const double PaintFalloff = 0.65;

	public const double RainbowDripFalloff = 0.85;

	public const int SubtractivePaletteCost = 50;

	public const int PaletteGaugePerWater = 25;

	public const int MaxPaletteGauge = 100;

	public const int SubtractivePaletteStacks = 3;

	public const int MaxWhitePaint = 5;

	public const int HammerTimeStacks = 3;

	public const int HyperphantasiaStacks = 5;

	public const double AetherhuesDuration = 30.0;

	public const double SubtractiveSpectrumDuration = 30.0;

	public const double HammerTimeDuration = 30.0;

	public const double HyperphantasiaDuration = 30.0;

	public const double RainbowBrightDuration = 30.0;

	public const double StarstruckDuration = 20.0;

	public const double StarryMuseDuration = 20.0;

	public const double StarryMuseBonus = 1.05;

	public const double InspirationHaste = 25.0;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Fire in Red"] = new ActionDef
		{
			Name = "Fire in Red",
			Kind = ActionKind.Gcd,
			Potency = 490,
			CastTime = 1.5
		},
		["Aero in Green"] = new ActionDef
		{
			Name = "Aero in Green",
			Kind = ActionKind.Gcd,
			Potency = 530,
			CastTime = 1.5
		},
		["Water in Blue"] = new ActionDef
		{
			Name = "Water in Blue",
			Kind = ActionKind.Gcd,
			Potency = 570,
			CastTime = 1.5
		},
		["Blizzard in Cyan"] = new ActionDef
		{
			Name = "Blizzard in Cyan",
			Kind = ActionKind.Gcd,
			Potency = 860,
			CastTime = 2.3,
			BaseRecast = 3.3
		},
		["Stone in Yellow"] = new ActionDef
		{
			Name = "Stone in Yellow",
			Kind = ActionKind.Gcd,
			Potency = 900,
			CastTime = 2.3,
			BaseRecast = 3.3
		},
		["Thunder in Magenta"] = new ActionDef
		{
			Name = "Thunder in Magenta",
			Kind = ActionKind.Gcd,
			Potency = 940,
			CastTime = 2.3,
			BaseRecast = 3.3
		},
		["Fire II in Red"] = new ActionDef
		{
			Name = "Fire II in Red",
			Kind = ActionKind.Gcd,
			Potency = 180,
			CastTime = 1.5,
			MaxTargets = 8
		},
		["Aero II in Green"] = new ActionDef
		{
			Name = "Aero II in Green",
			Kind = ActionKind.Gcd,
			Potency = 200,
			CastTime = 1.5,
			MaxTargets = 8
		},
		["Water II in Blue"] = new ActionDef
		{
			Name = "Water II in Blue",
			Kind = ActionKind.Gcd,
			Potency = 220,
			CastTime = 1.5,
			MaxTargets = 8
		},
		["Blizzard II in Cyan"] = new ActionDef
		{
			Name = "Blizzard II in Cyan",
			Kind = ActionKind.Gcd,
			Potency = 360,
			CastTime = 2.3,
			BaseRecast = 3.3,
			MaxTargets = 8
		},
		["Stone II in Yellow"] = new ActionDef
		{
			Name = "Stone II in Yellow",
			Kind = ActionKind.Gcd,
			Potency = 380,
			CastTime = 2.3,
			BaseRecast = 3.3,
			MaxTargets = 8
		},
		["Thunder II in Magenta"] = new ActionDef
		{
			Name = "Thunder II in Magenta",
			Kind = ActionKind.Gcd,
			Potency = 400,
			CastTime = 2.3,
			BaseRecast = 3.3,
			MaxTargets = 8
		},
		["Comet in Black"] = new ActionDef
		{
			Name = "Comet in Black",
			MaxTargets = 8,
			Falloff = 0.65,
			Kind = ActionKind.Gcd,
			Potency = 940,
			BaseRecast = 3.3
		},
		["Holy in White"] = new ActionDef
		{
			Name = "Holy in White",
			MaxTargets = 8,
			Falloff = 0.65,
			Kind = ActionKind.Gcd,
			Potency = 570
		},
		["Hammer Stamp"] = new ActionDef
		{
			Name = "Hammer Stamp",
			MaxTargets = 8,
			Falloff = 0.7,
			Kind = ActionKind.Gcd,
			Potency = 560
		},
		["Hammer Brush"] = new ActionDef
		{
			Name = "Hammer Brush",
			MaxTargets = 8,
			Falloff = 0.7,
			Kind = ActionKind.Gcd,
			Potency = 580
		},
		["Polishing Hammer"] = new ActionDef
		{
			Name = "Polishing Hammer",
			MaxTargets = 8,
			Falloff = 0.7,
			Kind = ActionKind.Gcd,
			Potency = 600
		},
		["Rainbow Drip"] = new ActionDef
		{
			Name = "Rainbow Drip",
			MaxTargets = 8,
			Falloff = 0.85,
			Kind = ActionKind.Gcd,
			Potency = 1000,
			CastTime = 4.0
		},
		["Star Prism"] = new ActionDef
		{
			Name = "Star Prism",
			MaxTargets = 8,
			Falloff = 0.7,
			Kind = ActionKind.Gcd,
			Potency = 1100
		},
		["Creature Motif"] = new ActionDef
		{
			Name = "Creature Motif",
			Kind = ActionKind.Gcd,
			CastTime = 3.0,
			FixedRecast = 4.0
		},
		["Weapon Motif"] = new ActionDef
		{
			Name = "Weapon Motif",
			Kind = ActionKind.Gcd,
			CastTime = 3.0,
			FixedRecast = 4.0
		},
		["Landscape Motif"] = new ActionDef
		{
			Name = "Landscape Motif",
			Kind = ActionKind.Gcd,
			CastTime = 3.0,
			FixedRecast = 4.0
		},
		["Living Muse"] = new ActionDef
		{
			Name = "Living Muse",
			MaxTargets = 8,
			Falloff = 0.7,
			Kind = ActionKind.OffGcd,
			Potency = 800,
			Cooldown = 40.0,
			MaxCharges = 3,
			LogAliases = new string[4] { "Pom Muse", "Winged Muse", "Clawed Muse", "Fanged Muse" }
		},
		["Striking Muse"] = new ActionDef
		{
			Name = "Striking Muse",
			Kind = ActionKind.OffGcd,
			Cooldown = 60.0,
			MaxCharges = 2
		},
		["Starry Muse"] = new ActionDef
		{
			Name = "Starry Muse",
			Kind = ActionKind.OffGcd,
			Cooldown = 120.0
		},
		["Mog of the Ages"] = new ActionDef
		{
			Name = "Mog of the Ages",
			MaxTargets = 8,
			Falloff = 0.7,
			Kind = ActionKind.OffGcd,
			Potency = 1000,
			Cooldown = 30.0
		},
		["Retribution of the Madeen"] = new ActionDef
		{
			Name = "Retribution of the Madeen",
			MaxTargets = 8,
			Falloff = 0.7,
			Kind = ActionKind.OffGcd,
			Potency = 1100,
			Cooldown = 30.0
		},
		["Subtractive Palette"] = new ActionDef
		{
			Name = "Subtractive Palette",
			Kind = ActionKind.OffGcd,
			Cooldown = 1.0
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

	public static readonly string[] AetherhueCycle = new string[3] { "Fire in Red", "Aero in Green", "Water in Blue" };

	public static readonly string[] SubtractiveCycle = new string[3] { "Blizzard in Cyan", "Stone in Yellow", "Thunder in Magenta" };

	public static readonly string[] HammerChain = new string[3] { "Hammer Stamp", "Hammer Brush", "Polishing Hammer" };

	public static readonly string[] AreaAetherhueCycle = new string[3] { "Fire II in Red", "Aero II in Green", "Water II in Blue" };

	public static readonly string[] AreaSubtractiveCycle = new string[3] { "Blizzard II in Cyan", "Stone II in Yellow", "Thunder II in Magenta" };

	public static ActionDef Get(string name)
	{
		return Actions[name];
	}

	public static string? AreaTwin(string name)
	{
		int index = Array.IndexOf(AetherhueCycle, name);
		if (index >= 0)
		{
			return AreaAetherhueCycle[index];
		}
		index = Array.IndexOf(SubtractiveCycle, name);
		if (index < 0)
		{
			return null;
		}
		return AreaSubtractiveCycle[index];
	}

	public static bool SpendsHyperphantasia(string name)
	{
		if (Actions.TryGetValue(name, out ActionDef action) && action.Kind == ActionKind.Gcd)
		{
			return action.Potency > 0;
		}
		return false;
	}
}
