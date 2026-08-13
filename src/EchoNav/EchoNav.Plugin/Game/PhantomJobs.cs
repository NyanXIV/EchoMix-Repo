namespace EchoNav.Game;

public static class PhantomJobs
{
	public static readonly string[] Names = new string[24]
	{
		"Freelancer", "Knight", "Berserker", "Monk", "Ranger", "Samurai", "Bard", "Geomancer", "Time Mage", "Cannoneer",
		"Chemist", "Oracle", "Thief", "Mystic Knight", "Gladiator", "Dancer", "Ninja", "White Mage", "Black Mage", "Dragoon",
		"Summoner", "Blue Mage", "Red Mage", "Necromancer"
	};

	public const byte Freelancer = 0;

	public const uint InquiringMind = 46606u;

	public const byte InquiringMindLevel = 15;

	public static readonly PhantomBuff[] Buffs = new PhantomBuff[4]
	{
		new PhantomBuff("Enduring Fortitude", 1, "Knight", 2, 41589u, "Pray", 4233u),
		new PhantomBuff("Fleetfooted", 3, "Monk", 3, 41597u, "Counterstance", 4239u),
		new PhantomBuff("Romeo's Ballad", 6, "Bard", 2, 41609u, "Romeo's Ballad", 4244u),
		new PhantomBuff("Quicker Step", 15, "Dancer", 2, 46603u, "Quickstep", 4799u)
	};

	public static string NameOf(int jobId)
	{
		if (jobId < 0 || jobId >= Names.Length)
		{
			return $"job {jobId}";
		}
		return Names[jobId];
	}
}
