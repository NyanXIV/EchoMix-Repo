using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.WhiteMage;

public static class WhiteMageData
{
	public const double MiseryFalloff = 0.5;

	public const double Glare4Falloff = 0.4;

	public const double LilyInterval = 20.0;

	public const int MaxLilies = 3;

	public const int LiliesPerBloom = 3;

	public const int DiaTickPotency = 85;

	public const int DiaTicks = 10;

	public const double DiaDuration = 30.0;

	public const double DiaRefreshLead = 2.5;

	public const int PresenceOfMindHaste = 20;

	public const double PresenceOfMindDuration = 15.0;

	public const int SacredSightStacks = 3;

	public const double SacredSightDuration = 30.0;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Holy III"] = new ActionDef
		{
			Name = "Holy III",
			Kind = ActionKind.Gcd,
			Potency = 150,
			CastTime = 1.5,
			MaxTargets = 8
		},
		["Glare III"] = new ActionDef
		{
			Name = "Glare III",
			Kind = ActionKind.Gcd,
			Potency = 350,
			CastTime = 1.5
		},
		["Glare IV"] = new ActionDef
		{
			Name = "Glare IV",
			MaxTargets = 8,
			Falloff = 0.4,
			Kind = ActionKind.Gcd,
			Potency = 640
		},
		["Dia"] = new ActionDef
		{
			Name = "Dia",
			Kind = ActionKind.Gcd,
			Potency = 85
		},
		["Afflatus Misery"] = new ActionDef
		{
			Name = "Afflatus Misery",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.Gcd,
			Potency = 1400
		},
		["Afflatus Rapture"] = new ActionDef
		{
			Name = "Afflatus Rapture",
			Kind = ActionKind.Gcd,
			Potency = 0
		},
		["Assize"] = new ActionDef
		{
			Name = "Assize",
			MaxTargets = 8,
			Kind = ActionKind.OffGcd,
			Potency = 400,
			Cooldown = 40.0
		},
		["Presence of Mind"] = new ActionDef
		{
			Name = "Presence of Mind",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 120.0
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
