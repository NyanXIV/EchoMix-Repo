using EchoSim.Sim.Engine;

namespace EchoSim.Sim;

public sealed class StatPreset
{
	public string Name = string.Empty;

	public int WeaponDamage;

	public double WeaponDelay = 2.56;

	public int MainStat;

	public int Crit;

	public int Determination;

	public int DirectHit;

	public int SkillSpeed;

	public int Tenacity = 420;

	public int Piety = 440;

	public StatPreset Clone()
	{
		return (StatPreset)MemberwiseClone();
	}

	public int StatFor(SubStat stat)
	{
		return stat switch
		{
			SubStat.Crit => Crit, 
			SubStat.Determination => Determination, 
			SubStat.DirectHit => DirectHit, 
			SubStat.Speed => SkillSpeed, 
			SubStat.Piety => Piety, 
			_ => Tenacity, 
		};
	}

	public PlayerStats ToPlayerStats(IJobSim job, bool partyBonus, FoodDef? food = null, PotionDef? potion = null)
	{
		return ToPlayerStats(job.MainStatModifier, job.HastePercent, job.AutoAttackPotency, partyBonus, food, potion, job.TraitMultiplier, job.Role.LevelStats(), job.Role.UsesTenacity(), job.Role.UsesPiety());
	}

	public PlayerStats ToPlayerStats(int jobMainStatModifier, int jobHastePercent, int autoAttackPotency, bool partyBonus, FoodDef? food = null, PotionDef? potion = null, double jobTraitMultiplier = 1.0, LevelStats? level = null, bool usesTenacity = false, bool usesPiety = false)
	{
		if (food == null)
		{
			food = FoodDef.None;
		}
		if ((object)level == null)
		{
			level = LevelStats.Lv100;
		}
		return new PlayerStats(level, WeaponDamage, WeaponDelay, MainStat, Crit + food.BonusFor(SubStat.Crit, Crit), Determination + food.BonusFor(SubStat.Determination, Determination), DirectHit + food.BonusFor(SubStat.DirectHit, DirectHit), SkillSpeed + food.BonusFor(SubStat.Speed, SkillSpeed), Tenacity + food.BonusFor(SubStat.Tenacity, Tenacity), jobMainStatModifier, jobHastePercent, autoAttackPotency, jobTraitMultiplier, partyBonus, potion ?? PotionDef.Grade4, usesTenacity, Piety + food.BonusFor(SubStat.Piety, Piety), usesPiety);
	}
}
