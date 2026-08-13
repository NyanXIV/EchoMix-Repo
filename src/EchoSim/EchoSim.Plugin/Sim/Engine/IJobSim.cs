using System.Collections.Generic;

namespace EchoSim.Sim.Engine;

public interface IJobSim
{
	string JobName { get; }

	int MainStatModifier { get; }

	CombatRole Role { get; }

	MainAttribute MainAttribute { get; }

	int HastePercent { get; }

	double TraitMultiplier => 1.0;

	int AutoAttackPotency { get; }

	IReadOnlyDictionary<string, ActionDef> Actions { get; }

	SimState CreateState();

	bool CanUse(ActionDef action, SimState state);

	double EffectivePotency(ActionDef action, SimState state);

	void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit);

	bool IsAutoCrit(ActionDef action, SimState state)
	{
		return false;
	}

	bool IsAutoDirectHit(ActionDef action, SimState state)
	{
		return false;
	}

	double AutoAttackInterval(SimState state, PlayerStats stats)
	{
		return stats.AutoAttackInterval;
	}

	int TransientHastePercent(SimState state)
	{
		return 0;
	}

	double CastTimeOf(ActionDef action, SimState state)
	{
		return action.CastTime;
	}
}
