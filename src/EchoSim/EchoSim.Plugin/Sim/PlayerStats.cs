using System;

namespace EchoSim.Sim;

public sealed class PlayerStats
{
	public const double PotionDuration = 30.0;

	public const double PotionRecast = 270.0;

	public LevelStats Level { get; }

	public int WeaponDamage { get; }

	public double WeaponDelay { get; }

	public int MainStat { get; }

	public int Crit { get; }

	public int Determination { get; }

	public int DirectHit { get; }

	public int SkillSpeed { get; }

	public int Tenacity { get; }

	public int Piety { get; }

	public bool UsesPiety { get; }

	public int MpPerTick { get; }

	public int JobMainStatModifier { get; }

	public int JobHastePercent { get; }

	public int AutoAttackPotency { get; }

	public double JobTraitMultiplier { get; }

	public double CritChance { get; }

	public double CritMulti { get; }

	public double DirectHitChance { get; }

	public double AutoDirectHitBonus { get; }

	public double DetMulti { get; }

	public double TenacityMulti { get; }

	public double WeaponDamageMulti { get; }

	public double MainStatMulti { get; }

	public double AutoAttackMulti { get; }

	public double SksDotMulti { get; }

	public double Gcd { get; }

	public double AutoAttackInterval { get; }

	public double PottedMainStatMulti { get; }

	public int PotionMainStatBonus { get; }

	public PotionDef Potion { get; } = PotionDef.Grade4;

	public PlayerStats(LevelStats level, int weaponDamage, double weaponDelay, int mainStat, int crit, int determination, int directHit, int skillSpeed, int tenacity = 420, int jobMainStatModifier = 110, int jobHastePercent = 0, int autoAttackPotency = 90, double jobTraitMultiplier = 1.0, bool applyPartyBonus = false, PotionDef? potion = null, bool usesTenacity = false, int piety = 440, bool usesPiety = false)
	{
		if ((object)potion == null)
		{
			potion = PotionDef.Grade4;
		}
		Level = level;
		WeaponDamage = weaponDamage;
		WeaponDelay = weaponDelay;
		MainStat = (applyPartyBonus ? ((int)Math.Floor((double)mainStat * 1.05)) : mainStat);
		Crit = crit;
		Determination = determination;
		DirectHit = directHit;
		SkillSpeed = skillSpeed;
		Tenacity = tenacity;
		JobMainStatModifier = jobMainStatModifier;
		JobHastePercent = jobHastePercent;
		AutoAttackPotency = autoAttackPotency;
		JobTraitMultiplier = jobTraitMultiplier;
		CritChance = XivMath.CritChance(level, crit);
		CritMulti = XivMath.CritMulti(level, crit);
		DirectHitChance = XivMath.DirectHitChance(level, directHit);
		AutoDirectHitBonus = XivMath.AutoDirectHitBonus(level, directHit);
		DetMulti = XivMath.DetMulti(level, determination);
		TenacityMulti = (usesTenacity ? XivMath.TenacityMulti(level, tenacity) : 1.0);
		Piety = piety;
		UsesPiety = usesPiety;
		MpPerTick = (usesPiety ? XivMath.MpPerTick(level, piety) : 200);
		WeaponDamageMulti = XivMath.WeaponDamageMulti(level, weaponDamage, jobMainStatModifier);
		MainStatMulti = XivMath.MainStatMulti(level, MainStat);
		AutoAttackMulti = XivMath.AutoAttackMulti(level, weaponDamage, jobMainStatModifier, weaponDelay);
		SksDotMulti = XivMath.SksDotMulti(level, skillSpeed);
		Potion = potion;
		PotionMainStatBonus = potion.BonusFor(MainStat);
		PottedMainStatMulti = XivMath.MainStatMulti(level, MainStat + PotionMainStatBonus);
		Gcd = XivMath.GcdRecast(level, 2.5, skillSpeed, jobHastePercent);
		AutoAttackInterval = XivMath.GcdRecast(level, weaponDelay, skillSpeed, jobHastePercent);
	}

	public double RecastFor(double baseRecast, int extraHastePercent = 0)
	{
		return XivMath.GcdRecast(Level, baseRecast, SkillSpeed, JobHastePercent + extraHastePercent);
	}

	public double AutoAttackIntervalWith(int extraHastePercent)
	{
		return XivMath.GcdRecast(Level, WeaponDelay, SkillSpeed, JobHastePercent + extraHastePercent);
	}

	public double ExpectedDamage(double potency, double buffMulti = 1.0, double bonusCritChance = 0.0, double bonusDirectHitChance = 0.0, bool isAutoAttack = false, bool autoCrit = false, bool autoDirectHit = false, bool potted = false)
	{
		double wd = (isAutoAttack ? AutoAttackMulti : WeaponDamageMulti);
		double expected = XivMath.ExpectedCritDh(XivMath.BaseDamage(potency, potted ? PottedMainStatMulti : MainStatMulti, DetMulti, TenacityMulti, wd, JobTraitMultiplier, AutoDirectHitBonus, autoDirectHit, isAutoAttack, SksDotMulti), autoCrit ? 1.0 : Math.Min(1.0, CritChance + bonusCritChance), dhChance: autoDirectHit ? 1.0 : Math.Min(1.0, DirectHitChance + bonusDirectHitChance), critMulti: CritMulti, dhMulti: 1.25);
		if (autoCrit && bonusCritChance > 0.0)
		{
			expected *= 1.0 + bonusCritChance * (CritMulti - 1.0);
		}
		if (autoDirectHit && bonusDirectHitChance > 0.0)
		{
			expected *= 1.0 + bonusDirectHitChance * 0.25;
		}
		return expected * buffMulti;
	}
}
