using System;

namespace EchoSim.Sim;

public static class XivMath
{
	public const double DirectHitMulti = 1.25;

	public const int MaxMp = 10000;

	public const double MpTickInterval = 3.0;

	public const int BaseMpPerTick = 200;

	public const double MaimAndMend = 1.3;

	public static double Fl(double input)
	{
		double floored = Math.Floor(input);
		if (!(input - floored >= 0.99999995))
		{
			return floored;
		}
		return floored + 1.0;
	}

	public static double Flp(int places, double input)
	{
		double scale = Math.Pow(10.0, places);
		return Fl(input * scale) / scale;
	}

	public static double CritChance(LevelStats lv, int crit)
	{
		return Fl(200.0 * (double)(crit - lv.BaseSubStat) / (double)lv.LevelDiv + 50.0) / 1000.0;
	}

	public static double CritMulti(LevelStats lv, int crit)
	{
		return (1400.0 + Fl(200.0 * (double)(crit - lv.BaseSubStat) / (double)lv.LevelDiv)) / 1000.0;
	}

	public static double DirectHitChance(LevelStats lv, int dhit)
	{
		return Fl(550.0 * (double)(dhit - lv.BaseSubStat) / (double)lv.LevelDiv) / 1000.0;
	}

	public static double AutoDirectHitBonus(LevelStats lv, int dhit)
	{
		return Fl(140.0 * ((double)(dhit - lv.BaseSubStat) / (double)lv.LevelDiv)) / 1000.0;
	}

	public static double DetMulti(LevelStats lv, int det)
	{
		return (1000.0 + Fl(140.0 * (double)(det - lv.BaseMainStat) / (double)lv.LevelDiv)) / 1000.0;
	}

	public static double TenacityMulti(LevelStats lv, int tenacity)
	{
		return (1000.0 + Fl(112.0 * (double)(tenacity - lv.BaseSubStat) / (double)lv.LevelDiv)) / 1000.0;
	}

	public static int MpPerTick(LevelStats lv, int piety)
	{
		return (int)Fl(150.0 * (double)(piety - lv.BaseMainStat) / (double)lv.LevelDiv) + 200;
	}

	public static double SksDotMulti(LevelStats lv, int sks)
	{
		return (1000.0 + Fl(130.0 * (double)(sks - lv.BaseSubStat) / (double)lv.LevelDiv)) / 1000.0;
	}

	public static double MainStatMulti(LevelStats lv, int mainStat)
	{
		return Math.Max(0.0, (Fl((double)lv.MainStatPowerMod * (double)(mainStat - lv.BaseMainStat) / (double)lv.BaseMainStat) + 100.0) / 100.0);
	}

	public static double WeaponDamageMulti(LevelStats lv, int weaponDamage, int jobMainStatModifier)
	{
		return Fl((double)(lv.BaseMainStat * jobMainStatModifier) / 1000.0 + (double)weaponDamage) / 100.0;
	}

	public static double AutoAttackMulti(LevelStats lv, int weaponDamage, int jobMainStatModifier, double weaponDelay)
	{
		return Fl(Fl((double)(lv.BaseMainStat * jobMainStatModifier) / 1000.0 + (double)weaponDamage) * (weaponDelay / 3.0)) / 100.0;
	}

	public static double GcdRecast(LevelStats lv, double baseRecast, int sks, int hastePercent = 0)
	{
		return Math.Max(0.0, Fl(Fl((1000.0 - Fl(130.0 * (double)(sks - lv.BaseSubStat) / (double)lv.LevelDiv)) * baseRecast) * (double)(100 - hastePercent) / 1000.0) / 100.0);
	}

	public static double BaseDamage(double potency, double mainStatMulti, double detMulti, double tenacityMulti, double wdMulti, double traitMulti, double autoDirectHitBonus = 0.0, bool autoDirectHit = false, bool applySkillSpeed = false, double sksDotMulti = 1.0)
	{
		double effectiveDet = (autoDirectHit ? Flp(3, detMulti + autoDirectHitBonus) : detMulti);
		double spdMulti = (applySkillSpeed ? sksDotMulti : 1.0);
		double d = Fl(potency * mainStatMulti);
		d = Fl(d * effectiveDet);
		d = Fl(d * tenacityMulti);
		d = Fl(d * wdMulti);
		d = Fl(d * spdMulti);
		d = Fl(d * traitMulti) + (double)((potency < 100.0) ? 1 : 0);
		if (!(d <= 1.0))
		{
			return d;
		}
		return 1.0;
	}

	public static double ExpectedCritDh(double baseDamage, double critChance, double critMulti, double dhChance, double dhMulti)
	{
		return baseDamage * (1.0 + critChance * (critMulti - 1.0)) * (1.0 + dhChance * (dhMulti - 1.0));
	}
}
