namespace EchoSim.Sim.Engine;

public interface IRotation
{
	string Name { get; }

	void Reset(SimState state, PlayerStats stats);

	ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats);
}
