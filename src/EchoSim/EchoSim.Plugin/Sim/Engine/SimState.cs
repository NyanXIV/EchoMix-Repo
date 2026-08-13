using System;
using System.Collections.Generic;
using System.Linq;

namespace EchoSim.Sim.Engine;

public class SimState
{
	private readonly Dictionary<string, CooldownState> cooldowns = new Dictionary<string, CooldownState>();

	private readonly Dictionary<string, StatusState> statuses = new Dictionary<string, StatusState>();

	public double Time { get; set; }

	public double NextGcdAt { get; set; }

	public double AnimationLockUntil { get; set; }

	public double CurrentGcdLength { get; set; }

	public double WeaveDelay { get; set; }

	public int Targets { get; set; } = 1;

	public int PositionalsLostFrom { get; set; } = 3;

	public bool UseAreaRotation { get; set; }

	public string? LastComboAction { get; set; }

	public double ComboExpiresAt { get; set; }

	public Dictionary<string, double> Counters { get; } = new Dictionary<string, double>();

	public void Count(string key, double amount = 1.0)
	{
		Counters[key] = Counters.GetValueOrDefault(key) + amount;
	}

	public IEnumerable<KeyValuePair<string, CooldownState>> AllCooldowns()
	{
		return cooldowns;
	}

	public virtual SimState Clone()
	{
		SimState copy = new SimState();
		CopyInto(copy);
		return copy;
	}

	protected void CopyInto(SimState copy)
	{
		copy.Time = Time;
		copy.Targets = Targets;
		copy.PositionalsLostFrom = PositionalsLostFrom;
		copy.UseAreaRotation = UseAreaRotation;
		copy.NextGcdAt = NextGcdAt;
		copy.AnimationLockUntil = AnimationLockUntil;
		copy.CurrentGcdLength = CurrentGcdLength;
		copy.WeaveDelay = WeaveDelay;
		copy.LastComboAction = LastComboAction;
		copy.ComboExpiresAt = ComboExpiresAt;
		string key;
		foreach (KeyValuePair<string, CooldownState> cooldown in cooldowns)
		{
			cooldown.Deconstruct(out key, out var value);
			string key2 = key;
			CooldownState cd = value;
			copy.cooldowns[key2] = cd.Clone();
		}
		foreach (KeyValuePair<string, StatusState> status2 in statuses)
		{
			status2.Deconstruct(out key, out var value2);
			string key3 = key;
			StatusState status = value2;
			copy.statuses[key3] = status.Clone();
		}
		foreach (KeyValuePair<string, double> counter in Counters)
		{
			counter.Deconstruct(out key, out var value3);
			string key4 = key;
			double value4 = value3;
			copy.Counters[key4] = value4;
		}
	}

	public void RegisterCooldown(string key, double recast, int maxCharges = 1)
	{
		cooldowns[key] = new CooldownState(recast, maxCharges);
	}

	public CooldownState Cooldown(string key)
	{
		return cooldowns[key];
	}

	public bool HasCooldown(string key)
	{
		return cooldowns.ContainsKey(key);
	}

	public void ApplyStatus(string name, double duration, int stacks = 1, double damageMulti = 1.0, double critBonus = 0.0, double directHitBonus = 0.0)
	{
		statuses[name] = new StatusState
		{
			ExpiresAt = Time + duration,
			Stacks = stacks,
			DamageMulti = damageMulti,
			CritBonus = critBonus,
			DirectHitBonus = directHitBonus
		};
	}

	public void AddStack(string name, double duration, int maxStacks, double damageMulti = 1.0)
	{
		if (statuses.TryGetValue(name, out StatusState s) && s.ExpiresAt > Time + 1E-09 && s.Stacks > 0)
		{
			s.Stacks = Math.Min(maxStacks, s.Stacks + 1);
			s.ExpiresAt = Time + duration;
		}
		else
		{
			ApplyStatus(name, duration, 1, damageMulti);
		}
	}

	public bool HasStatus(string name)
	{
		if (statuses.TryGetValue(name, out StatusState s) && s.ExpiresAt > Time + 1E-09)
		{
			return s.Stacks > 0;
		}
		return false;
	}

	public int StatusStacks(string name)
	{
		if (!HasStatus(name))
		{
			return 0;
		}
		return statuses[name].Stacks;
	}

	public double StatusRemaining(string name)
	{
		if (!HasStatus(name))
		{
			return 0.0;
		}
		return statuses[name].ExpiresAt - Time;
	}

	public void ConsumeStack(string name)
	{
		if (statuses.TryGetValue(name, out StatusState s) && HasStatus(name))
		{
			s.Stacks--;
			if (s.Stacks <= 0)
			{
				statuses.Remove(name);
			}
		}
	}

	public void RemoveStatus(string name)
	{
		statuses.Remove(name);
	}

	public double DamageMultiplier()
	{
		double multi = 1.0;
		foreach (var (_, s) in statuses)
		{
			if (s.ExpiresAt > Time + 1E-09 && s.Stacks > 0)
			{
				multi *= s.DamageMulti;
			}
		}
		return multi;
	}

	public double CritBonus()
	{
		double bonus = 0.0;
		foreach (var (_, s) in statuses)
		{
			if (s.ExpiresAt > Time + 1E-09 && s.Stacks > 0)
			{
				bonus += s.CritBonus;
			}
		}
		return bonus;
	}

	public double DirectHitBonus()
	{
		double bonus = 0.0;
		foreach (var (_, s) in statuses)
		{
			if (s.ExpiresAt > Time + 1E-09 && s.Stacks > 0)
			{
				bonus += s.DirectHitBonus;
			}
		}
		return bonus;
	}

	public IEnumerable<string> ActiveStatuses()
	{
		return from kv in statuses
			where kv.Value.ExpiresAt > Time + 1E-09 && kv.Value.Stacks > 0
			select kv.Key;
	}

	public bool IsComboReady(ActionDef action)
	{
		if (action.ComboFrom != null && LastComboAction == action.ComboFrom)
		{
			return ComboExpiresAt > Time + 1E-09;
		}
		return false;
	}

	public void AdvanceCombo(ActionDef action)
	{
		LastComboAction = action.Name;
		ComboExpiresAt = Time + 30.0;
	}

	public void BreakCombo()
	{
		LastComboAction = null;
		ComboExpiresAt = 0.0;
	}
}
