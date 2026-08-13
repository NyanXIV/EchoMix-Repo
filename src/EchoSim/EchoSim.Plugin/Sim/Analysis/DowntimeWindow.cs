namespace EchoSim.Sim.Analysis;

public readonly record struct DowntimeWindow(double Start, double End)
{
	public double Duration => End - Start;

	public bool Contains(double time)
	{
		if (time >= Start)
		{
			return time < End;
		}
		return false;
	}
}
