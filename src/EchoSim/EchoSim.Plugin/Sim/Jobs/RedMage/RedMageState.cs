using System;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.RedMage;

public sealed class RedMageState : SimState
{
	public int BlackMana { get; set; }

	public int WhiteMana { get; set; }

	public double VerfireBank { get; set; }

	public double VerstoneBank { get; set; }

	public bool ComboFinisherReady { get; set; }

	public bool ScorchReady { get; set; }

	public bool ResolutionReady { get; set; }

	public void GainBlack(int amount)
	{
		BlackMana = Add(BlackMana, amount, "black");
	}

	public void GainWhite(int amount)
	{
		WhiteMana = Add(WhiteMana, amount, "white");
	}

	private int Add(int current, int amount, string colour)
	{
		int room = 100 - current;
		if (amount > room)
		{
			Count("mana." + colour + ".overcapped", amount - room);
		}
		return Math.Min(100, current + amount);
	}

	public void BankProc(string status, double chance = 0.5)
	{
		double bank = ((status == "Verfire Ready") ? VerfireBank : VerstoneBank) + chance;
		if (bank >= 1.0)
		{
			bank -= 1.0;
			if (HasStatus(status))
			{
				Count("proc.overwritten:" + status);
			}
			ApplyStatus(status, 30.0);
		}
		if (status == "Verfire Ready")
		{
			VerfireBank = bank;
		}
		else
		{
			VerstoneBank = bank;
		}
	}

	public override SimState Clone()
	{
		RedMageState copy = new RedMageState
		{
			BlackMana = BlackMana,
			WhiteMana = WhiteMana,
			VerfireBank = VerfireBank,
			VerstoneBank = VerstoneBank,
			ComboFinisherReady = ComboFinisherReady,
			ScorchReady = ScorchReady,
			ResolutionReady = ResolutionReady
		};
		CopyInto(copy);
		return copy;
	}
}
