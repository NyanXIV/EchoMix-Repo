using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Paladin;

public sealed class PaladinStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[1] { ("-1.75s", "Holy Spirit", "The one hard cast in the rotation, and it costs nothing before the pull. Lands as the fight starts so the first global cooldown is a Fast Blade rather than a cast bar. Both guides say 1.75 rather than the bare 1.5s cast time - Icy Veins: \"start casting Holy Spirit around 1.75 seconds before the pull to get the global cooldown running early\", and The Balance's graphic labels the same slot -1.75.") };

	public static readonly string[] OpenerSteps = new string[21]
	{
		"Holy Spirit", "Fast Blade", "Gemdraught", "Riot Blade", "Royal Authority", "Fight or Flight", "Imperator", "Expiacion", "Confiteor", "Circle of Scorn",
		"Intervene", "Intervene", "Blade of Faith", "Blade of Truth", "Blade of Valor", "Blade of Honor", "Goring Blade", "Atonement", "Supplication", "Sepulchre",
		"Holy Spirit"
	};

	private static readonly string[] Opener = new string[3] { "Fast Blade", "Riot Blade", "Royal Authority" };

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[2]
	{
		new PlannedWeave(2, "Fight or Flight"),
		new PlannedWeave(2, "Imperator")
	};

	private bool areaChain;

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		areaChain = state.UseAreaRotation;
		openerIndex = 0;
		openerWeaveIndex = 0;
		potionIndex = 0;
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		PaladinState pld = (PaladinState)state;
		ActionDef ability = Weave(pld, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (pld.Time + 1E-09 < pld.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = PaladinData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, pld))
			{
				return planned;
			}
			pld.Count("opener.skipped");
			pld.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(pld, job);
	}

	private ActionDef NextGcd(PaladinState pld, IJobSim job)
	{
		ActionDef chain = First(pld, job, "Blade of Valor", "Blade of Truth", "Blade of Faith");
		if (chain != null)
		{
			return chain;
		}
		ActionDef confiteor = First(pld, job, "Confiteor");
		if (confiteor != null)
		{
			return confiteor;
		}
		ActionDef goring = First(pld, job, "Goring Blade");
		if (goring != null)
		{
			return goring;
		}
		bool procsOutstanding = pld.HasStatus("Atonement Ready") || pld.HasStatus("Supplication Ready") || pld.HasStatus("Sepulchre Ready") || pld.HasStatus("Divine Might");
		if (pld.HasStatus("Fight or Flight"))
		{
			ActionDef buffed = First(pld, job, "Sepulchre", "Supplication", "Atonement");
			if (buffed != null)
			{
				return buffed;
			}
			ActionDef buffedHoly = First(pld, job, "Holy Spirit");
			if (buffedHoly != null)
			{
				return TargetChoice.Best(job, pld, buffedHoly, PaladinData.Get("Holy Circle"));
			}
		}
		ActionDef riot = First(pld, job, "Riot Blade");
		if (riot != null)
		{
			return riot;
		}
		if (!procsOutstanding)
		{
			ActionDef royal = First(pld, job, "Royal Authority");
			if (royal != null)
			{
				return royal;
			}
		}
		if (!areaChain && procsOutstanding && First(pld, job, "Riot Blade", "Royal Authority") == null)
		{
			return PaladinData.Get("Fast Blade");
		}
		ActionDef atonement = First(pld, job, "Sepulchre", "Supplication", "Atonement");
		if (atonement != null)
		{
			return atonement;
		}
		ActionDef holy = First(pld, job, "Holy Spirit");
		if (holy != null)
		{
			return TargetChoice.Best(job, pld, holy, PaladinData.Get("Holy Circle"));
		}
		ActionDef stalled = First(pld, job, "Royal Authority");
		if (stalled != null)
		{
			return stalled;
		}
		if (areaChain)
		{
			return PaladinData.Get(pld.IsComboReady(PaladinData.Get("Prominence")) ? "Prominence" : "Total Eclipse");
		}
		return PaladinData.Get("Fast Blade");
	}

	private ActionDef? Weave(PaladinState pld, IJobSim job, PlayerStats stats)
	{
		if (!WeavePlanner.CanWeave(pld, stats))
		{
			return null;
		}
		if (potionIndex < potionTimes.Count && pld.Time + 1E-09 >= potionTimes[potionIndex] && pld.Cooldown("Gemdraught").ChargesAt(pld.Time) > 0)
		{
			potionIndex++;
			return PaladinData.Get("Gemdraught");
		}
		if (openerWeaveIndex < OpenerWeaves.Length)
		{
			PlannedWeave planned = OpenerWeaves[openerWeaveIndex];
			if (openerIndex > planned.AfterGcd && Ready(pld, job, planned.Action))
			{
				openerWeaveIndex++;
				return PaladinData.Get(planned.Action);
			}
			if (openerIndex <= planned.AfterGcd)
			{
				return null;
			}
		}
		if (Ready(pld, job, "Fight or Flight"))
		{
			return PaladinData.Get("Fight or Flight");
		}
		if (pld.HasStatus("Fight or Flight") && Ready(pld, job, "Imperator"))
		{
			return PaladinData.Get("Imperator");
		}
		if (Ready(pld, job, "Blade of Honor"))
		{
			return PaladinData.Get("Blade of Honor");
		}
		if (WeavePlanner.FitsWithoutClipping(pld))
		{
			if (Ready(pld, job, "Expiacion"))
			{
				return PaladinData.Get("Expiacion");
			}
			if (Ready(pld, job, "Circle of Scorn"))
			{
				return PaladinData.Get("Circle of Scorn");
			}
		}
		if (pld.HasStatus("Fight or Flight") && WeavePlanner.FitsWithoutClipping(pld) && Ready(pld, job, "Intervene"))
		{
			return PaladinData.Get("Intervene");
		}
		return null;
	}

	private static ActionDef? First(PaladinState pld, IJobSim job, params string[] names)
	{
		for (int i = 0; i < names.Length; i++)
		{
			ActionDef action = PaladinData.Get(names[i]);
			if (job.CanUse(action, pld))
			{
				return action;
			}
		}
		return null;
	}

	private static bool Ready(PaladinState pld, IJobSim job, string name)
	{
		ActionDef action = PaladinData.Get(name);
		double earliest = Math.Max(pld.Time, pld.AnimationLockUntil);
		if (!pld.HasCooldown(name) || pld.Cooldown(name).ChargesAt(earliest) > 0)
		{
			return job.CanUse(action, pld);
		}
		return false;
	}
}
