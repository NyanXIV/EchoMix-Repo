using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Astrologian;

public sealed class AstrologianStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[2]
	{
		("-4.0s", "Earthly Star", "Placing it deals nothing, so it costs no global and the explosion twenty seconds later lands at +16s - inside the Divination that goes up on the third global. The Balance: \"-4s because that has become our bread and butter, but it can be anywhere from -4s -> ~ -19s.\""),
		("-2.1s", "Fall Malefic", "The only pre-pull cast. Lands as the fight starts, so Combust III goes up on the first global cooldown rather than a hard cast being spent getting there. The Balance times it \"-2.1s prepull due to how long it takes for Malefic to apply to the boss.\"")
	};

	public static readonly string[] OpenerSteps = new string[21]
	{
		"Earthly Star", "Fall Malefic", "Gemdraught", "Combust III", "Lightspeed", "Fall Malefic", "Fall Malefic", "Divination", "Fall Malefic", "Lord of Crowns",
		"Umbral Draw", "Fall Malefic", "Oracle", "Fall Malefic", "Stellar Detonation", "Fall Malefic", "Fall Malefic", "Fall Malefic", "Fall Malefic", "Combust III",
		"Fall Malefic"
	};

	private static readonly string[] Opener = new string[12]
	{
		"Combust III", "Fall Malefic", "Fall Malefic", "Fall Malefic", "Fall Malefic", "Fall Malefic", "Fall Malefic", "Fall Malefic", "Fall Malefic", "Fall Malefic",
		"Combust III", "Fall Malefic"
	};

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[5]
	{
		new PlannedWeave(0, "Lightspeed"),
		new PlannedWeave(2, "Divination"),
		new PlannedWeave(3, "Lord of Crowns"),
		new PlannedWeave(3, "Umbral Draw"),
		new PlannedWeave(4, "Oracle")
	};

	private bool areaChain;

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		areaChain = state.UseAreaRotation;
		openerIndex = 0;
		openerWeaveIndex = 0;
		potionIndex = 0;
		AstrologianState obj = (AstrologianState)state;
		obj.GiantDominanceAt = 6.0;
		obj.StarExpiresAt = 16.0;
		obj.Cooldown("Earthly Star").Use(-4.0);
		obj.LordReady = true;
		obj.NextDrawIsAstral = false;
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		AstrologianState ast = (AstrologianState)state;
		ActionDef ability = Weave(ast, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (ast.Time + 1E-09 < ast.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = AstrologianData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, ast))
			{
				return planned;
			}
			ast.Count("opener.skipped");
			ast.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(ast, job);
	}

	private ActionDef NextGcd(AstrologianState ast, IJobSim job)
	{
		if (ast.DotExpiresAt <= ast.Time + 2.5)
		{
			ActionDef combust = First(ast, job, "Combust III");
			if (combust != null)
			{
				return combust;
			}
		}
		if (Ready(ast, job, "Macrocosmos"))
		{
			return AstrologianData.Get("Macrocosmos");
		}
		return AstrologianData.Get(areaChain ? "Gravity II" : "Fall Malefic");
	}

	private ActionDef? Weave(AstrologianState ast, IJobSim job, PlayerStats stats)
	{
		if (openerIndex == 0 && potionIndex < potionTimes.Count && ast.Time + 1E-09 >= potionTimes[potionIndex] && ast.Cooldown("Gemdraught").ChargesAt(ast.Time) > 0)
		{
			potionIndex++;
			return AstrologianData.Get("Gemdraught");
		}
		if (!WeavePlanner.CanWeave(ast, stats))
		{
			return null;
		}
		if (potionIndex < potionTimes.Count && ast.Time + 1E-09 >= potionTimes[potionIndex] && ast.Cooldown("Gemdraught").ChargesAt(ast.Time) > 0)
		{
			potionIndex++;
			return AstrologianData.Get("Gemdraught");
		}
		if (openerWeaveIndex < OpenerWeaves.Length)
		{
			PlannedWeave planned = OpenerWeaves[openerWeaveIndex];
			if (openerIndex > planned.AfterGcd + 1)
			{
				openerWeaveIndex++;
			}
			else
			{
				if (openerIndex > planned.AfterGcd && Ready(ast, job, planned.Action))
				{
					openerWeaveIndex++;
					return AstrologianData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		if (Ready(ast, job, "Divination"))
		{
			return AstrologianData.Get("Divination");
		}
		if (Ready(ast, job, "Oracle"))
		{
			return AstrologianData.Get("Oracle");
		}
		if (Ready(ast, job, "Stellar Detonation") && (ast.Time + 2.5 >= ast.StarExpiresAt || ast.Cooldown("Earthly Star").ChargesAt(ast.Time) > 0))
		{
			return AstrologianData.Get("Stellar Detonation");
		}
		if (Ready(ast, job, "Earthly Star"))
		{
			return AstrologianData.Get("Earthly Star");
		}
		if (Ready(ast, job, "Astral Draw"))
		{
			return AstrologianData.Get("Astral Draw");
		}
		if (Ready(ast, job, "Umbral Draw"))
		{
			return AstrologianData.Get("Umbral Draw");
		}
		if (Ready(ast, job, "Lord of Crowns") && !HoldLordForDivination(ast))
		{
			return AstrologianData.Get("Lord of Crowns");
		}
		return null;
	}

	private static bool HoldLordForDivination(AstrologianState ast)
	{
		if (!ast.LordReady)
		{
			return false;
		}
		if (ast.HasStatus("Divination"))
		{
			return false;
		}
		double num = ast.Cooldown("Divination").ReadyAt(ast.Time) - ast.Time;
		double nextDraw = ast.Cooldown("Astral Draw").ReadyAt(ast.Time);
		double untilAstral = (ast.NextDrawIsAstral ? nextDraw : (nextDraw + 55.0)) - ast.Time;
		return num < untilAstral;
	}

	private static ActionDef? First(AstrologianState ast, IJobSim job, params string[] names)
	{
		for (int i = 0; i < names.Length; i++)
		{
			ActionDef action = AstrologianData.Get(names[i]);
			if (job.CanUse(action, ast))
			{
				return action;
			}
		}
		return null;
	}

	private static bool Ready(AstrologianState ast, IJobSim job, string name)
	{
		ActionDef action = AstrologianData.Get(name);
		double at = Math.Max(ast.Time, ast.AnimationLockUntil);
		if (!ast.HasCooldown(name) || ast.Cooldown(name).ChargesAt(at) > 0)
		{
			return job.CanUse(action, ast);
		}
		return false;
	}
}
