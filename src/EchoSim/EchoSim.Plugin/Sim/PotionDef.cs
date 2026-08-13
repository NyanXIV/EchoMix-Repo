using System;

namespace EchoSim.Sim;

public sealed record PotionDef(string Name, int Percent, int Cap)
{
	public static readonly PotionDef Grade4 = new PotionDef("Grade 4 Gemdraught (HQ)", 10, 541);

	public static readonly PotionDef Grade3 = new PotionDef("Grade 3 Gemdraught (HQ)", 10, 461);

	public static readonly PotionDef None = new PotionDef("No potion", 0, 0);

	public static readonly PotionDef[] All = new PotionDef[3] { Grade4, Grade3, None };

	public int BonusFor(int mainStat)
	{
		if (Percent != 0)
		{
			return Math.Min(Cap, (int)Math.Floor((double)mainStat * ((double)Percent / 100.0)));
		}
		return 0;
	}
}
