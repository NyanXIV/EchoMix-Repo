using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Bard;

public sealed class BardStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[13]
	{
		new PlannedWeave(-1, "Heartbreak Shot"),
		new PlannedWeave(0, "The Wanderer's Minuet"),
		new PlannedWeave(1, "Gemdraught"),
		new PlannedWeave(1, "Battle Voice"),
		new PlannedWeave(2, "Radiant Finale"),
		new PlannedWeave(2, "Raging Strikes"),
		new PlannedWeave(3, "Barrage"),
		new PlannedWeave(3, "Sidewinder"),
		new PlannedWeave(4, "Empyreal Arrow"),
		new PlannedWeave(4, "Heartbreak Shot"),
		new PlannedWeave(5, "Pitch Perfect"),
		new PlannedWeave(5, "Heartbreak Shot"),
		new PlannedWeave(6, "Heartbreak Shot")
	};

	private const bool OpenerPotionIsPlanned = true;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = Array.Empty<(string, string, string)>();

	public static readonly string[] OpenerSteps = new string[23]
	{
		"Heartbreak Shot", "Stormbite", "The Wanderer's Minuet", "Caustic Bite", "Gemdraught", "Battle Voice", "Burst Shot", "Radiant Finale", "Raging Strikes", "Burst Shot",
		"Barrage", "Sidewinder", "Refulgent Arrow", "Empyreal Arrow", "Heartbreak Shot", "Radiant Encore", "Pitch Perfect", "Heartbreak Shot", "Resonant Arrow", "Heartbreak Shot",
		"Refulgent Arrow", "Burst Shot", "Iron Jaws"
	};

	private static readonly string[] Opener = new string[7] { "Stormbite", "Caustic Bite", "Burst Shot", "Burst Shot", "Refulgent Arrow", "Radiant Encore", "Resonant Arrow" };

	private static readonly string[] GcdPriority = new string[5] { "Blast Arrow", "Radiant Encore", "Resonant Arrow", "Apex Arrow", "Refulgent Arrow" };

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		openerIndex = 0;
		openerWeaveIndex = 0;
		potionIndex = 0;
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		BardState brd = (BardState)state;
		ActionDef ability = Weave(brd, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (brd.Time + 1E-09 < brd.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = BardData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, brd))
			{
				return planned;
			}
			brd.Count("opener.skipped");
			brd.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(brd, job);
	}

	private ActionDef NextGcd(BardState brd, IJobSim job)
	{
		if (DotsNeedRefreshing(brd))
		{
			return BardData.Get("Iron Jaws");
		}
		if (brd.CausticExpiresAt <= 0.0)
		{
			return BardData.Get("Caustic Bite");
		}
		if (brd.StormExpiresAt <= 0.0)
		{
			return BardData.Get("Stormbite");
		}
		string[] gcdPriority = GcdPriority;
		foreach (string name in gcdPriority)
		{
			ActionDef action = BardData.Get(name);
			if ((!(name == "Apex Arrow") || ApexIsDue(brd)) && (!(name == "Radiant Encore") || brd.HasStatus("Raging Strikes") || !(brd.StatusRemaining("Radiant Encore Ready") > 6.0)) && job.CanUse(action, brd))
			{
				if (!(name == "Refulgent Arrow"))
				{
					return action;
				}
				return TargetChoice.Best(job, brd, action, BardData.Get("Shadowbite"));
			}
		}
		return TargetChoice.Best(job, brd, BardData.Get("Burst Shot"), BardData.Get("Ladonsbite"));
	}

	private static bool DotsNeedRefreshing(BardState brd)
	{
		if (brd.CausticExpiresAt <= 0.0 || brd.StormExpiresAt <= 0.0)
		{
			return false;
		}
		return Math.Min(brd.CausticExpiresAt, brd.StormExpiresAt) - brd.Time <= 2.5;
	}

	private static bool ApexIsDue(BardState brd)
	{
		if (brd.SoulVoice < 100)
		{
			if (brd.SoulVoice >= 80)
			{
				return brd.HasStatus("Raging Strikes");
			}
			return false;
		}
		return true;
	}

	private ActionDef? Weave(BardState brd, IJobSim job, PlayerStats stats)
	{
		if (openerWeaveIndex < OpenerWeaves.Length)
		{
			PlannedWeave pull = OpenerWeaves[openerWeaveIndex];
			if (pull.AfterGcd < 0 && openerIndex == 0)
			{
				openerWeaveIndex++;
				if (Ready(brd, pull.Action) && job.CanUse(BardData.Get(pull.Action), brd))
				{
					return BardData.Get(pull.Action);
				}
			}
		}
		if (!WeavePlanner.CanWeave(brd, stats))
		{
			return null;
		}
		if (openerWeaveIndex >= OpenerWeaves.Length && PotionDue(brd))
		{
			potionIndex++;
			return BardData.Get("Gemdraught");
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
				if (openerIndex > planned.AfterGcd && Ready(brd, planned.Action) && job.CanUse(BardData.Get(planned.Action), brd) && (planned.Action != "Gemdraught" || PotionDue(brd)))
				{
					openerWeaveIndex++;
					if (planned.Action == "Gemdraught")
					{
						potionIndex++;
					}
					return BardData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		ActionDef song = NextSong(brd);
		if (song != null)
		{
			return song;
		}
		string[] array = new string[4] { "Battle Voice", "Radiant Finale", "Raging Strikes", "Barrage" };
		foreach (string name in array)
		{
			if ((!(name == "Radiant Finale") || brd.CurrentSong == Song.Minuet) && Ready(brd, name) && job.CanUse(BardData.Get(name), brd))
			{
				return BardData.Get(name);
			}
		}
		if (brd.PitchPerfectStacks >= 3 && Ready(brd, "Pitch Perfect") && job.CanUse(BardData.Get("Pitch Perfect"), brd))
		{
			return BardData.Get("Pitch Perfect");
		}
		if (Ready(brd, "Empyreal Arrow"))
		{
			return BardData.Get("Empyreal Arrow");
		}
		if (Ready(brd, "Sidewinder"))
		{
			return BardData.Get("Sidewinder");
		}
		if (Ready(brd, "Pitch Perfect") && job.CanUse(BardData.Get("Pitch Perfect"), brd) && (brd.PitchPerfectStacks >= 3 || MinuetIsEnding(brd)))
		{
			return BardData.Get("Pitch Perfect");
		}
		if (Ready(brd, "Heartbreak Shot"))
		{
			return TargetChoice.Best(job, brd, BardData.Get("Heartbreak Shot"), BardData.Get("Rain of Death"));
		}
		return null;
	}

	private static ActionDef? NextSong(BardState brd)
	{
		double elapsed = brd.Time - brd.SongStartedAt;
		switch (brd.CurrentSong)
		{
		case Song.None:
		{
			string[] array = new string[3] { "The Wanderer's Minuet", "Mage's Ballad", "Army's Paeon" };
			foreach (string name in array)
			{
				if (Ready(brd, name))
				{
					return BardData.Get(name);
				}
			}
			return null;
		}
		case Song.Minuet:
			if (elapsed >= 43.0 && Ready(brd, "Mage's Ballad"))
			{
				return BardData.Get("Mage's Ballad");
			}
			break;
		case Song.Ballad:
			if (elapsed >= 41.0 && Ready(brd, "Army's Paeon"))
			{
				return BardData.Get("Army's Paeon");
			}
			break;
		case Song.Paeon:
			if (Ready(brd, "The Wanderer's Minuet"))
			{
				return BardData.Get("The Wanderer's Minuet");
			}
			break;
		}
		return null;
	}

	private static bool MinuetIsEnding(BardState brd)
	{
		if (brd.CurrentSong == Song.Minuet)
		{
			return brd.Time - brd.SongStartedAt >= 40.0;
		}
		return false;
	}

	private bool PotionDue(BardState brd)
	{
		if (potionIndex < potionTimes.Count && brd.Time + 1E-09 >= potionTimes[potionIndex])
		{
			return Ready(brd, "Gemdraught");
		}
		return false;
	}

	private static bool Ready(BardState brd, string name)
	{
		return brd.Cooldown(name).ChargesAt(Math.Max(brd.Time, brd.AnimationLockUntil)) > 0;
	}
}
