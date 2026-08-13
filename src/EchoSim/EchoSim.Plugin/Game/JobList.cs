using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoSim.Game;

public static class JobList
{
	public const uint Ninja = 30u;

	private static readonly uint[] CombatJobs = new uint[21]
	{
		19u, 21u, 32u, 37u, 24u, 28u, 33u, 40u, 20u, 22u,
		30u, 34u, 39u, 41u, 23u, 31u, 38u, 25u, 27u, 35u,
		42u
	};

	private static readonly HashSet<uint> Tanks = new HashSet<uint> { 19u, 21u, 32u, 37u };

	private static readonly HashSet<uint> Healers = new HashSet<uint> { 24u, 28u, 33u, 40u };

	private const uint JobIconBase = 62100u;

	private static List<JobInfo>? cache;

	public static JobRole RoleOf(uint jobId)
	{
		if (!Tanks.Contains(jobId))
		{
			if (!Healers.Contains(jobId))
			{
				return JobRole.Dps;
			}
			return JobRole.Healer;
		}
		return JobRole.Tank;
	}

	public static JobRole[] PartyLayoutFor(uint playerJobId)
	{
		JobRole num = RoleOf(playerJobId);
		int tanks = ((num == JobRole.Tank) ? 1 : 2);
		int healers = ((num == JobRole.Healer) ? 1 : 2);
		int dps = ((num == JobRole.Dps) ? 3 : 4);
		List<JobRole> list = new List<JobRole>();
		list.AddRange(Enumerable.Repeat(JobRole.Tank, tanks));
		list.AddRange(Enumerable.Repeat(JobRole.Healer, healers));
		list.AddRange(Enumerable.Repeat(JobRole.Dps, dps));
		return list.ToArray();
	}

	public static IReadOnlyList<JobInfo> All()
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		if (cache != null)
		{
			return cache;
		}
		List<JobInfo> jobs = new List<JobInfo>();
		try
		{
			ExcelSheet<ClassJob> sheet = Plugin.DataManager.GetExcelSheet<ClassJob>((ClientLanguage?)null, (string)null);
			uint[] combatJobs = CombatJobs;
			ClassJob row = default(ClassJob);
			foreach (uint id in combatJobs)
			{
				if (sheet.TryGetRow(id, ref row))
				{
					ReadOnlySeString val = ((ClassJob)(ref row)).Abbreviation;
					string abbreviation = ((ReadOnlySeString)(ref val)).ExtractText();
					val = ((ClassJob)(ref row)).Name;
					jobs.Add(new JobInfo(id, abbreviation, TitleCase(((ReadOnlySeString)(ref val)).ExtractText()), 62100 + id, RoleOf(id)));
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "Could not read the job list", Array.Empty<object>());
		}
		cache = jobs;
		return cache;
	}

	public static JobInfo? ById(uint id)
	{
		JobInfo job = All().FirstOrDefault((JobInfo j) => j.Id == id);
		if (job.Id == 0)
		{
			return null;
		}
		return job;
	}

	private static string TitleCase(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return value;
		}
		char[] chars = value.ToCharArray();
		bool startOfWord = true;
		for (int i = 0; i < chars.Length; i++)
		{
			if (char.IsLetter(chars[i]))
			{
				if (startOfWord)
				{
					chars[i] = char.ToUpperInvariant(chars[i]);
				}
				startOfWord = false;
			}
			else
			{
				char c = chars[i];
				bool flag = ((c == ' ' || c == '-') ? true : false);
				startOfWord = flag;
			}
		}
		return new string(chars);
	}
}
