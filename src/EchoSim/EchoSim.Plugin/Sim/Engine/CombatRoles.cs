using System;
using System.Collections.Generic;
using System.Linq;

namespace EchoSim.Sim.Engine;

public static class CombatRoles
{
	public static LevelStats LevelStats(this CombatRole role)
	{
		if (role != CombatRole.Tank)
		{
			return EchoSim.Sim.LevelStats.Lv100;
		}
		return EchoSim.Sim.LevelStats.Lv100Tank;
	}

	public static bool UsesTenacity(this CombatRole role)
	{
		return role == CombatRole.Tank;
	}

	public static bool UsesPiety(this CombatRole role)
	{
		return role == CombatRole.Healer;
	}

	public static bool GearCarries(this CombatRole role, SubStat stat)
	{
		switch (stat)
		{
		case SubStat.Tenacity:
			return role == CombatRole.Tank;
		case SubStat.Piety:
			return role == CombatRole.Healer;
		case SubStat.DirectHit:
		{
			bool flag = ((role == CombatRole.Tank || role == CombatRole.Healer) ? true : false);
			return !flag;
		}
		default:
			return true;
		}
	}

	public static IEnumerable<SubStat> RelicSubstats(this CombatRole role)
	{
		return from stat in Enum.GetValues<SubStat>()
			where role.GearCarries(stat)
			select stat;
	}

	public static bool SpendsBudgetedMp(this CombatRole role)
	{
		return role == CombatRole.Healer;
	}
}
