using System.Collections.Generic;
using System.Linq;
using EchoSim.Shared;
using EchoSim.Sim.Analysis;

namespace EchoSim.Game;

public static class LogTimelineBuilder
{
	private const double TenChiJinWindow = 6.5;

	public static CombatTimeline Build(LogFightDetail fight, out List<string> unmapped)
	{
		HashSet<string> unresolved = new HashSet<string>();
		List<TimelineCast> casts = new List<TimelineCast>();
		foreach (LogCast cast in fight.Casts.OrderBy((LogCast c) => c.Time))
		{
			uint id = (uint)cast.AbilityId;
			string name = GameData.ActionName(id);
			if (string.IsNullOrEmpty(name))
			{
				unresolved.Add(string.IsNullOrEmpty(cast.Ability) ? $"id {cast.AbilityId}" : cast.Ability);
			}
			else
			{
				casts.Add(new TimelineCast(cast.Time, name, GameData.IsGcdAction(id), 0.0));
			}
		}
		RelabelTenChiJin(casts);
		unmapped = unresolved.ToList();
		CombatTimeline obj = new CombatTimeline
		{
			JobName = fight.Job,
			Duration = fight.Duration,
			Source = fight.FightName + " - " + fight.PlayerName,
			Casts = casts
		};
		List<DowntimeWindow> list = new List<DowntimeWindow>();
		list.AddRange(fight.Downtime.Select((LogDowntime d) => new DowntimeWindow(d.Start, d.End)));
		obj.Downtime = [.. list];
		List<DeathWindow> list2 = new List<DeathWindow>();
		list2.AddRange(fight.Deaths.Select((LogDeath d) => new DeathWindow(d.Time, d.ResumedAt, d.ResurrectedAt, d.ByLimitBreak)));
		obj.Deaths = [.. list2];
		return obj;
	}

	private static void RelabelTenChiJin(List<TimelineCast> casts)
	{
		for (int i = 0; i < casts.Count; i++)
		{
			if (casts[i].Action != "Ten Chi Jin")
			{
				continue;
			}
			int relabelled = 0;
			for (int j = i + 1; j < casts.Count; j++)
			{
				if (relabelled >= 3)
				{
					break;
				}
				if (casts[j].Time - casts[i].Time > 6.5)
				{
					break;
				}
				string replacement = casts[j].Action switch
				{
					"Fuma Shuriken" => "Fuma Shuriken (TCJ)", 
					"Raiton" => "Raiton (TCJ)", 
					"Suiton" => "Suiton (TCJ)", 
					_ => null, 
				};
				if (replacement != null)
				{
					casts[j] = casts[j]with
					{
						Action = replacement
					};
					relabelled++;
				}
			}
		}
	}
}
