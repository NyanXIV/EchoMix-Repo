using System;
using System.Collections.Generic;

namespace EchoSim.Sim;

public static class PartyBuffs
{
	public static readonly IReadOnlyDictionary<uint, RaidBuff[]> ByJob = new Dictionary<uint, RaidBuff[]>
	{
		[20u] = new RaidBuff[1]
		{
			new RaidBuff("Brotherhood", 1.05)
		},
		[22u] = new RaidBuff[1]
		{
			new RaidBuff("Battle Litany", 1.0, 0.1)
		},
		[30u] = new RaidBuff[1]
		{
			new RaidBuff("Dokumori", 1.05)
		},
		[39u] = new RaidBuff[1]
		{
			new RaidBuff("Arcane Circle", 1.03)
		},
		[23u] = new RaidBuff[2]
		{
			new RaidBuff("Battle Voice", 1.0, 0.0, 0.2),
			new RaidBuff("Radiant Finale", 1.06, 0.0, 0.0, 20.0, 110.0)
		},
		[38u] = new RaidBuff[1]
		{
			new RaidBuff("Technical Finish", 1.05)
		},
		[27u] = new RaidBuff[1]
		{
			new RaidBuff("Searing Light", 1.05)
		},
		[35u] = new RaidBuff[1]
		{
			new RaidBuff("Embolden", 1.05)
		},
		[42u] = new RaidBuff[1]
		{
			new RaidBuff("Starry Muse", 1.05)
		},
		[28u] = new RaidBuff[1]
		{
			new RaidBuff("Chain Stratagem", 1.0, 0.1)
		},
		[33u] = new RaidBuff[1]
		{
			new RaidBuff("Divination", 1.06)
		}
	};

	public static readonly RaidBuff StandardFinish = new RaidBuff("Standard Finish", 1.05, 0.0, 0.0, 60.0, 30.0);

	public static readonly RaidBuff Devilment = new RaidBuff("Devilment", 1.0, 0.2, 0.2);

	public static readonly RaidBuff CardTarget = new RaidBuff("Astrologian Card", 1.06, 0.0, 0.0, 15.0, 110.0);

	public static bool Contributes(uint jobId)
	{
		return ByJob.ContainsKey(jobId);
	}

	public static List<ScheduledBuff> Schedule(IEnumerable<uint> partyJobs, bool dancePartner, bool aligned, double fightDuration, bool cardTarget = false)
	{
		List<ScheduledBuff> schedule = new List<ScheduledBuff>();
		foreach (uint job in partyJobs)
		{
			if (job != 0 && ByJob.TryGetValue(job, out RaidBuff[] buffs))
			{
				RaidBuff[] array = buffs;
				for (int i = 0; i < array.Length; i++)
				{
					Add(array[i]);
				}
			}
		}
		if (dancePartner)
		{
			Add(Devilment);
			for (double t = 0.0; t < fightDuration; t += StandardFinish.Cooldown)
			{
				schedule.Add(new ScheduledBuff(t, StandardFinish));
			}
		}
		if (cardTarget)
		{
			for (double t2 = 0.0; t2 < fightDuration; t2 += CardTarget.Cooldown)
			{
				schedule.Add(new ScheduledBuff(t2, CardTarget));
			}
		}
		schedule.Sort((ScheduledBuff a, ScheduledBuff b) => a.Time.CompareTo(b.Time));
		return schedule;
		void Add(RaidBuff buff)
		{
			double period = (aligned ? Math.Max(buff.Cooldown, 120.0) : buff.Cooldown);
			for (double t3 = buff.FirstUse; t3 < fightDuration; t3 += period)
			{
				schedule.Add(new ScheduledBuff(t3, buff));
			}
		}
	}
}
