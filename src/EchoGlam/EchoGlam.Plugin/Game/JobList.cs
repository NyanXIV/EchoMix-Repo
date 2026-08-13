using System.Collections.Generic;

namespace EchoGlam.Game;

public static class JobList
{
	public static readonly JobInfo[] All = new JobInfo[33]
	{
		new JobInfo(19u, "PLD", "Paladin", JobGroup.Tank),
		new JobInfo(21u, "WAR", "Warrior", JobGroup.Tank),
		new JobInfo(32u, "DRK", "Dark Knight", JobGroup.Tank),
		new JobInfo(37u, "GNB", "Gunbreaker", JobGroup.Tank),
		new JobInfo(24u, "WHM", "White Mage", JobGroup.Healer),
		new JobInfo(28u, "SCH", "Scholar", JobGroup.Healer),
		new JobInfo(33u, "AST", "Astrologian", JobGroup.Healer),
		new JobInfo(40u, "SGE", "Sage", JobGroup.Healer),
		new JobInfo(20u, "MNK", "Monk", JobGroup.Melee),
		new JobInfo(22u, "DRG", "Dragoon", JobGroup.Melee),
		new JobInfo(30u, "NIN", "Ninja", JobGroup.Melee),
		new JobInfo(34u, "SAM", "Samurai", JobGroup.Melee),
		new JobInfo(39u, "RPR", "Reaper", JobGroup.Melee),
		new JobInfo(41u, "VPR", "Viper", JobGroup.Melee),
		new JobInfo(23u, "BRD", "Bard", JobGroup.Ranged),
		new JobInfo(31u, "MCH", "Machinist", JobGroup.Ranged),
		new JobInfo(38u, "DNC", "Dancer", JobGroup.Ranged),
		new JobInfo(25u, "BLM", "Black Mage", JobGroup.Caster),
		new JobInfo(27u, "SMN", "Summoner", JobGroup.Caster),
		new JobInfo(35u, "RDM", "Red Mage", JobGroup.Caster),
		new JobInfo(42u, "PCT", "Pictomancer", JobGroup.Caster),
		new JobInfo(36u, "BLU", "Blue Mage", JobGroup.Caster),
		new JobInfo(8u, "CRP", "Carpenter", JobGroup.Hand),
		new JobInfo(9u, "BSM", "Blacksmith", JobGroup.Hand),
		new JobInfo(10u, "ARM", "Armorer", JobGroup.Hand),
		new JobInfo(11u, "GSM", "Goldsmith", JobGroup.Hand),
		new JobInfo(12u, "LTW", "Leatherworker", JobGroup.Hand),
		new JobInfo(13u, "WVR", "Weaver", JobGroup.Hand),
		new JobInfo(14u, "ALC", "Alchemist", JobGroup.Hand),
		new JobInfo(15u, "CUL", "Culinarian", JobGroup.Hand),
		new JobInfo(16u, "MIN", "Miner", JobGroup.Land),
		new JobInfo(17u, "BTN", "Botanist", JobGroup.Land),
		new JobInfo(18u, "FSH", "Fisher", JobGroup.Land)
	};

	public static readonly JobGroup[] Groups = new JobGroup[7]
	{
		JobGroup.Tank,
		JobGroup.Healer,
		JobGroup.Melee,
		JobGroup.Ranged,
		JobGroup.Caster,
		JobGroup.Hand,
		JobGroup.Land
	};

	public static int LargestGroupSize
	{
		get
		{
			int largest = 0;
			JobGroup[] groups = Groups;
			foreach (JobGroup num in groups)
			{
				int count = 0;
				foreach (JobInfo item in InGroup(num))
				{
					_ = item;
					count++;
				}
				if (count > largest)
				{
					largest = count;
				}
			}
			return largest;
		}
	}

	public static string GroupLabel(JobGroup group)
	{
		return group switch
		{
			JobGroup.Tank => "Tank", 
			JobGroup.Healer => "Healer", 
			JobGroup.Melee => "Melee", 
			JobGroup.Ranged => "Ranged", 
			JobGroup.Caster => "Caster", 
			JobGroup.Hand => "Disciples of the Hand", 
			JobGroup.Land => "Disciples of the Land", 
			_ => group.ToString(), 
		};
	}

	public static JobInfo? Find(uint id)
	{
		JobInfo[] all = All;
		for (int i = 0; i < all.Length; i++)
		{
			JobInfo job = all[i];
			if (job.Id == id)
			{
				return job;
			}
		}
		return null;
	}

	public static IEnumerable<JobInfo> InGroup(JobGroup group)
	{
		JobInfo[] all = All;
		for (int i = 0; i < all.Length; i++)
		{
			JobInfo job = all[i];
			if (job.Group == group)
			{
				yield return job;
			}
		}
	}
}
