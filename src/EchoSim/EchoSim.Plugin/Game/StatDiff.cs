namespace EchoSim.Game;

public readonly record struct StatDiff(string Name, int From, int To)
{
	public int Delta => To - From;
}
