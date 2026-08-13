using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Paladin;

public sealed class PaladinState : SimState
{
	public string? LastBladeAction { get; set; }

	public double BladeChainExpiresAt { get; set; }

	public bool IsBladeReady(ActionDef action)
	{
		if (action.ComboFrom != null && LastBladeAction == action.ComboFrom)
		{
			return BladeChainExpiresAt > base.Time + 1E-09;
		}
		return false;
	}

	public void AdvanceBladeChain(ActionDef action)
	{
		LastBladeAction = action.Name;
		BladeChainExpiresAt = base.Time + 30.0;
	}

	public void BreakBladeChain()
	{
		LastBladeAction = null;
		BladeChainExpiresAt = 0.0;
	}

	public override SimState Clone()
	{
		PaladinState copy = new PaladinState();
		CopyInto(copy);
		copy.LastBladeAction = LastBladeAction;
		copy.BladeChainExpiresAt = BladeChainExpiresAt;
		return copy;
	}
}
