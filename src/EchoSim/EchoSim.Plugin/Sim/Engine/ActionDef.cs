using System;

namespace EchoSim.Sim.Engine;

public sealed class ActionDef
{
	public const int AllNearby = 8;

	public const int DefaultPositionalsLostFrom = 3;

	public required string Name { get; init; }

	public required ActionKind Kind { get; init; }

	public int Potency { get; init; }

	public int ComboPotency { get; init; }

	public string? ComboFrom { get; init; }

	public bool IsComboStarter { get; init; }

	public bool PreservesCombo { get; init; }

	public double Cooldown { get; init; }

	public int MaxCharges { get; init; } = 1;

	public double AnimationLock { get; init; } = 0.6;

	public int MudraCost { get; init; }

	public double BaseRecast { get; init; }

	public double FixedRecast { get; init; }

	public string[] SharesCooldownWith { get; init; } = Array.Empty<string>();

	public string[] LogAliases { get; init; } = Array.Empty<string>();

	public int MaxTargets { get; init; } = 1;

	public double Falloff { get; init; }

	public int PositionalBonus { get; init; }

	public double CastTime { get; init; }

	public bool IsGcd
	{
		get
		{
			ActionKind kind = Kind;
			if (kind == ActionKind.Gcd || kind == ActionKind.Ninjutsu)
			{
				return true;
			}
			return false;
		}
	}

	public bool MatchesLoggedName(string logged)
	{
		if (!(logged == Name))
		{
			return Array.IndexOf(LogAliases, logged) >= 0;
		}
		return true;
	}

	public double TargetMultiplier(int targets)
	{
		int hit = Math.Clamp(targets, 1, Math.Max(MaxTargets, 1));
		return 1.0 + (double)(hit - 1) * (1.0 - Falloff);
	}

	public double WithoutMissedPositional(double potency, int targets, int lostFrom)
	{
		if (targets < lostFrom)
		{
			return potency;
		}
		return potency - (double)PositionalBonus;
	}

	public override string ToString()
	{
		return Name;
	}
}
