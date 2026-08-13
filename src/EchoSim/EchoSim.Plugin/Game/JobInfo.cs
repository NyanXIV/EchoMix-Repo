using EchoSim.Sim.Jobs;

namespace EchoSim.Game;

public readonly record struct JobInfo(uint Id, string Abbreviation, string Name, uint IconId, JobRole Role)
{
	public bool Implemented => JobRegistry.IsImplemented(Id);
}
