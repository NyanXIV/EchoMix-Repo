using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Sage;

public static class SageData
{
	public const double SageFalloff = 0.5;

	public const double PneumaFalloff = 0.4;

	public const int EukrasianDosisTickPotency = 90;

	public const int EukrasianDosisTicks = 10;

	public const double EukrasianDosisDuration = 30.0;

	public const double EukrasiaStatusDuration = 30.0;

	public const double PrePullEukrasiaLead = 5.0;

	public const double DotRefreshLead = 1.0;

	public const double EukrasiaRecast = 1.0;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Dyskrasia II"] = new ActionDef
		{
			Name = "Dyskrasia II",
			Kind = ActionKind.Gcd,
			Potency = 170,
			MaxTargets = 8
		},
		["Dosis III"] = new ActionDef
		{
			Name = "Dosis III",
			Kind = ActionKind.Gcd,
			Potency = 380,
			CastTime = 1.5
		},
		["Eukrasia"] = new ActionDef
		{
			Name = "Eukrasia",
			Kind = ActionKind.Gcd,
			Potency = 0,
			BaseRecast = 1.0
		},
		["Eukrasian Dosis III"] = new ActionDef
		{
			Name = "Eukrasian Dosis III",
			Kind = ActionKind.Gcd,
			Potency = 0
		},
		["Phlegma III"] = new ActionDef
		{
			Name = "Phlegma III",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.Gcd,
			Potency = 690,
			Cooldown = 40.0,
			MaxCharges = 2
		},
		["Toxikon II"] = new ActionDef
		{
			Name = "Toxikon II",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.Gcd,
			Potency = 380
		},
		["Pneuma"] = new ActionDef
		{
			Name = "Pneuma",
			MaxTargets = 8,
			Falloff = 0.4,
			Kind = ActionKind.Gcd,
			Potency = 380,
			CastTime = 1.5,
			Cooldown = 120.0
		},
		["Psyche"] = new ActionDef
		{
			Name = "Psyche",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.OffGcd,
			Potency = 690,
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
}
