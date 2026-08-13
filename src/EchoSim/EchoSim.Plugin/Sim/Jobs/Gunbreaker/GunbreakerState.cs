using System;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Gunbreaker;

public sealed class GunbreakerState : SimState
{
	public int Cartridges { get; set; }

	public string? LastFangAction { get; set; }

	public double FangChainExpiresAt { get; set; }

	public string? LastReignAction { get; set; }

	public double ReignChainExpiresAt { get; set; }

	public int CartridgeCap
	{
		get
		{
			if (!HasStatus("Bloodfest"))
			{
				return 3;
			}
			return 6;
		}
	}

	public bool IsFangReady(ActionDef action)
	{
		if (action.ComboFrom != null && LastFangAction == action.ComboFrom)
		{
			return FangChainExpiresAt > base.Time + 1E-09;
		}
		return false;
	}

	public bool IsReignReady(ActionDef action)
	{
		if (action.ComboFrom != null && LastReignAction == action.ComboFrom)
		{
			return ReignChainExpiresAt > base.Time + 1E-09;
		}
		return false;
	}

	public void AdvanceFangChain(ActionDef action)
	{
		LastFangAction = action.Name;
		FangChainExpiresAt = base.Time + 30.0;
	}

	public void AdvanceReignChain(ActionDef action)
	{
		LastReignAction = action.Name;
		ReignChainExpiresAt = base.Time + 30.0;
	}

	public void BreakFangChain()
	{
		LastFangAction = null;
		FangChainExpiresAt = 0.0;
	}

	public void BreakReignChain()
	{
		LastReignAction = null;
		ReignChainExpiresAt = 0.0;
	}

	public void GainCartridges(int amount)
	{
		int ceiling = Math.Max(CartridgeCap, Cartridges);
		int wasted = Math.Max(0, Cartridges + amount - ceiling);
		if (wasted > 0)
		{
			Count("cartridge.overcapped", wasted);
		}
		Cartridges = Math.Min(ceiling, Cartridges + amount);
	}

	public override SimState Clone()
	{
		GunbreakerState copy = new GunbreakerState
		{
			Cartridges = Cartridges
		};
		CopyInto(copy);
		copy.LastFangAction = LastFangAction;
		copy.FangChainExpiresAt = FangChainExpiresAt;
		copy.LastReignAction = LastReignAction;
		copy.ReignChainExpiresAt = ReignChainExpiresAt;
		return copy;
	}
}
