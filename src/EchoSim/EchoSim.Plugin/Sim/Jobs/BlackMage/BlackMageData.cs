using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.BlackMage;

public static class BlackMageData
{
	public const double FlareStarFalloff = 0.65;

	public const double FoulFalloff = 0.25;

	public const double FlareFalloff = 0.3;

	public const int FlareAstralSouls = 3;

	public const int FlareMinimumMp = 800;

	public const double FlareCostWithHearts = 2.0 / 3.0;

	public static readonly int AreaFirePhaseMp = (int)Math.Round(2399.9999999999995);

	public const int MaxMp = 10000;

	public const int MaxElementStacks = 3;

	public const int MaxUmbralHearts = 3;

	public const int AstralSoulsForFlareStar = 6;

	public const int MaxPolyglot = 3;

	public const double PolyglotInterval = 30.0;

	public const double ElementDuration = 15.0;

	public static readonly double[] AstralFireOnFire = new double[4] { 1.0, 1.6, 1.6, 1.8 };

	public const double UmbralIceOnFire = 0.7;

	public const double Enochian = 1.27;

	public const double AnyElementOnIce = 1.0;

	public const double MpTickInterval = 3.0;

	public static readonly int[] UmbralIceMpPerTick = new int[4] { 200, 3200, 4700, 6200 };

	public const int AstralFireMpPerTick = 0;

	public const int DespairMinimumMp = 800;

	public const int LeyLinesHastePercent = 15;

	public const double LeyLinesDuration = 30.0;

	public const double ThunderheadDuration = 30.0;

	public const double FirestarterDuration = 30.0;

	public const double SwiftcastDuration = 10.0;

	public const double TriplecastDuration = 15.0;

	public const int TriplecastCharges = 3;

	public const int HighThunderDotPotency = 60;

	public const double HighThunderDotDuration = 30.0;

	public const double DotTickInterval = 3.0;

	public static readonly IReadOnlyDictionary<string, Aspect> Aspects = new Dictionary<string, Aspect>
	{
		["Fire III"] = Aspect.Fire,
		["Fire IV"] = Aspect.Fire,
		["Despair"] = Aspect.Fire,
		["Flare Star"] = Aspect.Fire,
		["Flare"] = Aspect.Fire,
		["Blizzard III"] = Aspect.Ice,
		["Blizzard IV"] = Aspect.Ice,
		["Freeze"] = Aspect.Ice
	};

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Fire III"] = new ActionDef
		{
			Name = "Fire III",
			Kind = ActionKind.Gcd,
			Potency = 290,
			CastTime = 3.5
		},
		["Fire IV"] = new ActionDef
		{
			Name = "Fire IV",
			Kind = ActionKind.Gcd,
			Potency = 300,
			CastTime = 2.0
		},
		["Despair"] = new ActionDef
		{
			Name = "Despair",
			Kind = ActionKind.Gcd,
			Potency = 350
		},
		["Flare Star"] = new ActionDef
		{
			Name = "Flare Star",
			MaxTargets = 8,
			Falloff = 0.65,
			Kind = ActionKind.Gcd,
			Potency = 500,
			CastTime = 2.0
		},
		["Flare"] = new ActionDef
		{
			Name = "Flare",
			Kind = ActionKind.Gcd,
			Potency = 240,
			MaxTargets = 8,
			Falloff = 0.3,
			CastTime = 2.0
		},
		["Freeze"] = new ActionDef
		{
			Name = "Freeze",
			Kind = ActionKind.Gcd,
			Potency = 120,
			MaxTargets = 8,
			CastTime = 2.0
		},
		["Blizzard III"] = new ActionDef
		{
			Name = "Blizzard III",
			Kind = ActionKind.Gcd,
			Potency = 290,
			CastTime = 3.5
		},
		["Blizzard IV"] = new ActionDef
		{
			Name = "Blizzard IV",
			Kind = ActionKind.Gcd,
			Potency = 300,
			CastTime = 2.0
		},
		["Paradox"] = new ActionDef
		{
			Name = "Paradox",
			Kind = ActionKind.Gcd,
			Potency = 540
		},
		["Xenoglossy"] = new ActionDef
		{
			Name = "Xenoglossy",
			Kind = ActionKind.Gcd,
			Potency = 890
		},
		["Foul"] = new ActionDef
		{
			Name = "Foul",
			Kind = ActionKind.Gcd,
			Potency = 600,
			MaxTargets = 8,
			Falloff = 0.25
		},
		["High Thunder"] = new ActionDef
		{
			Name = "High Thunder",
			Kind = ActionKind.Gcd,
			Potency = 150
		},
		["High Thunder II"] = new ActionDef
		{
			Name = "High Thunder II",
			Kind = ActionKind.Gcd,
			Potency = 100,
			MaxTargets = 8
		},
		["Transpose"] = new ActionDef
		{
			Name = "Transpose",
			Kind = ActionKind.OffGcd,
			Cooldown = 5.0
		},
		["Manafont"] = new ActionDef
		{
			Name = "Manafont",
			Kind = ActionKind.OffGcd,
			Cooldown = 120.0
		},
		["Amplifier"] = new ActionDef
		{
			Name = "Amplifier",
			Kind = ActionKind.OffGcd,
			Cooldown = 120.0
		},
		["Ley Lines"] = new ActionDef
		{
			Name = "Ley Lines",
			Kind = ActionKind.OffGcd,
			Cooldown = 120.0,
			MaxCharges = 2
		},
		["Triplecast"] = new ActionDef
		{
			Name = "Triplecast",
			Kind = ActionKind.OffGcd,
			Cooldown = 60.0,
			MaxCharges = 2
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

	public static Aspect AspectOf(string name)
	{
		return Aspects.GetValueOrDefault(name, Aspect.None);
	}

	public static ActionDef Get(string name)
	{
		return Actions[name];
	}
}
