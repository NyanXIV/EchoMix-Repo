using System;
using System.Collections.Generic;
using System.Linq;

namespace EchoSim.Sim;

public sealed class FoodDef
{
	public static readonly FoodDef None = new FoodDef
	{
		Name = "No food",
		Params = Array.Empty<FoodParam>()
	};

	public static readonly FoodDef CaramelPopcorn = new FoodDef
	{
		Name = "Caramel Popcorn (HQ)",
		Params = [new FoodParam(SubStat.Determination, 10, 151),
			new FoodParam(SubStat.Crit, 10, 91)]
	};

	public static readonly FoodDef Nachos = new FoodDef
	{
		Name = "Nachos (HQ)",
		Params = [new FoodParam(SubStat.Crit, 10, 151),
			new FoodParam(SubStat.Speed, 10, 91)]
	};

	public static readonly FoodDef PopotoPotage = new FoodDef
	{
		Name = "Popoto Potage (HQ)",
		Params = [new FoodParam(SubStat.Crit, 10, 151),
			new FoodParam(SubStat.Speed, 10, 91)]
	};

	public static readonly FoodDef RockFistedPopotoStew = new FoodDef
	{
		Name = "Rock-fisted Popoto Stew (HQ)",
		Params = [new FoodParam(SubStat.DirectHit, 10, 151),
			new FoodParam(SubStat.Determination, 10, 91)]
	};

	public static readonly FoodDef RockFistedPopotoSalad = new FoodDef
	{
		Name = "Rock-fisted Popoto Salad (HQ)",
		Params = [new FoodParam(SubStat.Speed, 10, 151),
			new FoodParam(SubStat.DirectHit, 10, 91)]
	};

	public static readonly FoodDef ClamCake = new FoodDef
	{
		Name = "Clam Cake (HQ)",
		Params = [new FoodParam(SubStat.Tenacity, 10, 151),
			new FoodParam(SubStat.Determination, 10, 91)]
	};

	public static readonly FoodDef QuahogChowder = new FoodDef
	{
		Name = "Quahog Chowder (HQ)",
		Params = [new FoodParam(SubStat.Determination, 10, 151),
			new FoodParam(SubStat.Tenacity, 10, 91)]
	};

	public static readonly FoodDef RroneekAuGratin = new FoodDef
	{
		Name = "Rroneek au Gratin (HQ)",
		Params = [new FoodParam(SubStat.Speed, 10, 151),
			new FoodParam(SubStat.DirectHit, 10, 91)]
	};

	public static readonly FoodDef[] Battle = new FoodDef[8] { CaramelPopcorn, Nachos, PopotoPotage, RockFistedPopotoStew, RockFistedPopotoSalad, ClamCake, QuahogChowder, RroneekAuGratin };

	public required string Name { get; init; }

	public uint ItemId { get; init; }

	public uint IconId { get; init; }

	public required IReadOnlyList<FoodParam> Params { get; init; }

	public static FoodDef BestFor(Func<FoodDef, PlayerStats> withFood, AutoCritProfile profile = default(AutoCritProfile))
	{
		FoodDef best = None;
		double bestIndex = GearMath.DamageIndex(withFood(None), profile);
		FoodDef[] battle = Battle;
		foreach (FoodDef food in battle)
		{
			double index = GearMath.DamageIndex(withFood(food), profile);
			if (index > bestIndex)
			{
				bestIndex = index;
				best = food;
			}
		}
		return best;
	}

	public int BonusFor(SubStat stat, int gearStat)
	{
		foreach (FoodParam p in Params)
		{
			if (p.Stat == stat)
			{
				return p.BonusFor(gearStat);
			}
		}
		return 0;
	}

	public string Summary(StatPreset gear)
	{
		if (Params.Count == 0)
		{
			return "no bonuses";
		}
		return string.Join(", ", Params.Select(delegate(FoodParam p)
		{
			int gearStat = gear.StatFor(p.Stat);
			int num = p.BonusFor(gearStat);
			string value = ((num >= p.Cap) ? " (capped)" : string.Empty);
			return $"+{num} {Label(p.Stat)}{value}";
		}));
	}

	public static string Label(SubStat stat)
	{
		return stat switch
		{
			SubStat.Crit => "Crit", 
			SubStat.Determination => "Det", 
			SubStat.DirectHit => "DH", 
			SubStat.Speed => "SkS", 
			SubStat.Piety => "Pie", 
			_ => "Ten", 
		};
	}
}
