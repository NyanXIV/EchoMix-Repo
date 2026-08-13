namespace EchoSim.Sim;

public sealed record LevelStats(int Level, int BaseMainStat, int BaseSubStat, int LevelDiv, int MainStatPowerMod)
{
	public static readonly LevelStats Lv100 = new LevelStats(100, 440, 420, 2780, 237);

	public static readonly LevelStats Lv100Tank = Lv100 with
	{
		MainStatPowerMod = 190
	};
}
