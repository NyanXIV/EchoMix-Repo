using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Summoner;

public sealed class SummonerState : SimState
{
	public int DemiIndex { get; set; }

	public int EgiIndex { get; set; }

	public string? ActiveDemi { get; set; }

	public int TranceCastsLeft { get; set; }

	public bool EnkindleReady { get; set; }

	public bool AstralFlowReady { get; set; }

	public string? ActiveEgi { get; set; }

	public int GemshineLeft { get; set; }

	public int Aetherflow { get; set; }

	public int IfritFavorCasts { get; set; }

	public int EgisThisCycle { get; set; }

	public override SimState Clone()
	{
		SummonerState copy = new SummonerState
		{
			DemiIndex = DemiIndex,
			EgiIndex = EgiIndex,
			EgisThisCycle = EgisThisCycle,
			ActiveDemi = ActiveDemi,
			TranceCastsLeft = TranceCastsLeft,
			EnkindleReady = EnkindleReady,
			AstralFlowReady = AstralFlowReady,
			ActiveEgi = ActiveEgi,
			GemshineLeft = GemshineLeft,
			Aetherflow = Aetherflow,
			IfritFavorCasts = IfritFavorCasts
		};
		CopyInto(copy);
		return copy;
	}
}
