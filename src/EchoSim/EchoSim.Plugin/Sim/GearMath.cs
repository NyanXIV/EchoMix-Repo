using System;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim;

public static class GearMath
{
	public static int BaseFor(SubStat stat, LevelStats level)
	{
		if ((stat != SubStat.Determination && stat != SubStat.Piety) || 1 == 0)
		{
			return level.BaseSubStat;
		}
		return level.BaseMainStat;
	}

	public static int SubstatCap(int itemLevelBudget, int slotPercentPerMille)
	{
		if (itemLevelBudget > 0 && slotPercentPerMille > 0)
		{
			return (int)Math.Round((double)(itemLevelBudget * slotPercentPerMille) / 1000.0, MidpointRounding.AwayFromZero);
		}
		return 0;
	}

	public static int EffectiveSubstat(int baseStat, int meldTotal, int cap)
	{
		int combined = baseStat + meldTotal;
		if (cap > 0)
		{
			return Math.Min(combined, cap);
		}
		return combined;
	}

	public static int WastedMeld(int baseStat, int meldTotal, int cap)
	{
		if (cap > 0)
		{
			return Math.Max(0, baseStat + meldTotal - cap);
		}
		return 0;
	}

	public static double DamageIndex(PlayerStats stats, AutoCritProfile profile = default(AutoCritProfile))
	{
		double a = Math.Clamp(profile.CritShare, 0.0, 1.0);
		double b = Math.Clamp(profile.DirectHitShare, 0.0, a);
		double num = 1.0 + stats.CritChance * (stats.CritMulti - 1.0);
		double dhNormal = 1.0 + stats.DirectHitChance * 0.25;
		double ordinary = num * dhNormal * stats.DetMulti;
		double critOnly = stats.CritMulti * dhNormal * stats.DetMulti;
		double both = stats.CritMulti * 1.25 * (stats.DetMulti + stats.AutoDirectHitBonus);
		double blended = (1.0 - a) * ordinary + (a - b) * critOnly + b * both;
		return stats.MainStatMulti * stats.TenacityMulti * stats.WeaponDamageMulti * blended;
	}

	public static AutoCritProfile AutoCritShares(SimResult result)
	{
		double total = result.Damage.Sum((DamageEvent d) => d.Damage);
		if (total <= 0.0)
		{
			return default(AutoCritProfile);
		}
		return new AutoCritProfile(result.Damage.Where((DamageEvent d) => d.AutoCrit).Sum((DamageEvent d) => d.Damage) / total, result.Damage.Where((DamageEvent d) => d.AutoDirectHit).Sum((DamageEvent d) => d.Damage) / total);
	}
}
