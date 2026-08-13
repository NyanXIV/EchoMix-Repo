using System.Collections.Generic;
using EchoSim.Sim;

namespace EchoSim.Game;

public sealed record GearPiece(uint ItemId, string Name, uint IconId, int ItemLevel, int MateriaSlots, int WeaponDamage, double WeaponDelay, int MainStat, int Crit, int Determination, int DirectHit, int SkillSpeed, int Tenacity, bool IsUnique = false, bool AdvancedMeldingPermitted = false, int Piety = 0)
{
	public int MaxMelds
	{
		get
		{
			if (!AdvancedMeldingPermitted)
			{
				return MateriaSlots;
			}
			return 5;
		}
	}

	public IReadOnlyDictionary<SubStat, int> Caps { get; init; } = new Dictionary<SubStat, int>();

	public RelicSlot? RelicScale { get; init; }

	public bool IsCustomisableRelic
	{
		get
		{
			if (RelicScale.HasValue && Crit == 0 && Determination == 0 && DirectHit == 0 && SkillSpeed == 0 && Tenacity == 0)
			{
				return Piety == 0;
			}
			return false;
		}
	}

	public static readonly GearPiece Empty = new GearPiece(0u, "-", 0u, 0, 0, 0, 0.0, 0, 0, 0, 0, 0, 0);

	public const int OvermeldCap = 5;

	public int CapFor(SubStat stat)
	{
		if (!Caps.TryGetValue(stat, out var cap))
		{
			return int.MaxValue;
		}
		return cap;
	}

	public double Score(bool wantsSpeed = false)
	{
		double score = (double)ItemLevel * 10000.0 + (double)Crit * 1.0 + (double)Determination * 0.9 + (double)DirectHit * 0.85 - (wantsSpeed ? 0.0 : ((double)SkillSpeed * 0.5)) + (double)WeaponDamage * 50.0;
		if (IsCustomisableRelic)
		{
			RelicSlot? relicScale = RelicScale;
			if (relicScale.HasValue)
			{
				RelicSlot scale = relicScale.GetValueOrDefault();
				score += (double)RelicAllocation.MajorValue(scale) * 1.0 + (double)RelicAllocation.MajorValue(scale) * 0.9 + (double)RelicAllocation.MinorValue(scale) * 0.85;
			}
		}
		return score;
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

	public string StatSummary()
	{
		List<string> parts = new List<string>();
		if (MainStat > 0)
		{
			parts.Add($"{GearCatalog.MainStatLabel} +{MainStat}");
		}
		if (Crit > 0)
		{
			parts.Add($"CRT +{Crit}");
		}
		if (Determination > 0)
		{
			parts.Add($"DET +{Determination}");
		}
		if (DirectHit > 0)
		{
			parts.Add($"DH +{DirectHit}");
		}
		if (SkillSpeed > 0)
		{
			parts.Add($"{GearCatalog.SpeedStatLabel} +{SkillSpeed}");
		}
		if (Tenacity > 0)
		{
			parts.Add($"TEN +{Tenacity}");
		}
		if (Piety > 0)
		{
			parts.Add($"PIE +{Piety}");
		}
		if (parts.Count != 0)
		{
			return string.Join(", ", parts);
		}
		return "no substats";
	}
}
