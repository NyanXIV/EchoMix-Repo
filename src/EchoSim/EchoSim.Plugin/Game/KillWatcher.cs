using System;
using System.Collections.Generic;
using Dalamud.Plugin.Services;
using EchoSim.Shared;
using EchoSim.Sim.Analysis;

namespace EchoSim.Game;

public sealed class KillWatcher : IDisposable
{
	private readonly record struct Pull(IReadOnlyList<TimelineCast> Casts, double Active, double Elapsed, IReadOnlyList<DowntimeWindow> Downtime, DateTime At);

	private readonly record struct Pending(IReadOnlyList<TimelineCast> Casts, double Active, double Elapsed, IReadOnlyList<DowntimeWindow> Downtime, DateTime At);

	private readonly CombatTracker tracker;

	private readonly List<Pull> pulls = new List<Pull>();

	private uint pullsTerritory;

	private bool wasInCombat;

	private readonly DutyCompletedDelegate completed;

	private Pending? pending;

	private int intermediates;

	private const double PhaseGraceSeconds = 8.0;

	private const int MaximumHeldPulls = 4;

	private const double StalePullSeconds = 15.0;

	public event Action<EncounterDef, IReadOnlyList<TimelineCast>, double, double, IReadOnlyList<DowntimeWindow>>? Cleared;

	public KillWatcher(CombatTracker tracker)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Expected O, but got Unknown
		this.tracker = tracker;
		completed = (DutyCompletedDelegate)delegate
		{
			OnDutyCompleted();
		};
		Plugin.DutyState.DutyCompleted += completed;
	}

	public void Dispose()
	{
		Plugin.DutyState.DutyCompleted -= completed;
	}

	public void Update()
	{
		uint territory = Plugin.ClientState.TerritoryType;
		if (territory != pullsTerritory)
		{
			pulls.Clear();
			this.pending = null;
			intermediates = 0;
			pullsTerritory = territory;
		}
		EncounterDef[] boards = Encounters.InTerritory(territory);
		bool inCombat = tracker.InCombat;
		if (boards.Length > 1 && tracker.ConsumePhaseBoundary())
		{
			bool partial = tracker.Partial;
			(IReadOnlyList<TimelineCast>, double, double, IReadOnlyList<DowntimeWindow>) split = tracker.Split();
			if (partial)
			{
				Plugin.Log.Information("EchoSim: a phase ended, but this fight was already under way when EchoSim started watching - not posting a partial timeline.", Array.Empty<object>());
			}
			else if (split.Item1.Count > 0)
			{
				this.pending = new Pending(split.Item1, split.Item2, split.Item3, split.Item4, DateTime.UtcNow);
				Plugin.Log.Information($"EchoSim: phase ended after {split.Item3:F0}s with {split.Item1.Count} casts - " + "holding it to see whether the duty completes.", Array.Empty<object>());
			}
		}
		Pending? pending = this.pending;
		if (pending.HasValue)
		{
			Pending waiting = pending.GetValueOrDefault();
			if ((DateTime.UtcNow - waiting.At).TotalSeconds > 8.0)
			{
				this.pending = null;
				int index = Math.Min(intermediates, Math.Max(0, boards.Length - 2));
				intermediates++;
				Plugin.Log.Information("EchoSim: no duty completion followed, so posting " + boards[index].Short + ".", Array.Empty<object>());
				Report(boards[index], waiting.Casts, waiting.Active, waiting.Elapsed, waiting.Downtime);
			}
		}
		if (wasInCombat && !inCombat && boards.Length != 0)
		{
			IReadOnlyList<TimelineCast> casts = tracker.Casts;
			if (casts.Count > 0 && !tracker.Partial)
			{
				pulls.Add(new Pull(casts, tracker.ActiveSeconds, tracker.Elapsed, tracker.Downtime, DateTime.UtcNow));
				if (pulls.Count > 4)
				{
					pulls.RemoveAt(0);
				}
			}
		}
		wasInCombat = inCombat;
	}

	private void Report(EncounterDef encounter, IReadOnlyList<TimelineCast> casts, double active, double elapsed, IReadOnlyList<DowntimeWindow> downtime)
	{
		Plugin.Log.Information($"EchoSim: posting to board \"{encounter.Key}\" ({encounter.Name}) - {casts.Count} casts, {elapsed:F0}s elapsed, {active:F0}s active, {downtime.Count} downtime window(s).", Array.Empty<object>());
		try
		{
			this.Cleared?.Invoke(encounter, casts, active, elapsed, downtime);
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "EchoSim: handling a clear of " + encounter.Name + " failed", Array.Empty<object>());
		}
	}

	private void OnDutyCompleted()
	{
		uint territory = Plugin.ClientState.TerritoryType;
		EncounterDef[] boards = Encounters.InTerritory(territory);
		DateTime completedAt = DateTime.UtcNow;
		Pull? pull;
		if (pulls.Count <= 0)
		{
			pull = null;
		}
		else
		{
			List<Pull> list = pulls;
			pull = list[list.Count - 1];
		}
		Pull? held = pull;
		Pending? settled = pending;
		int intermediatesPosted = intermediates;
		pulls.Clear();
		pending = null;
		intermediates = 0;
		if (boards.Length == 0 || territory != pullsTerritory)
		{
			return;
		}
		if (boards.Length > 1)
		{
			if (settled.HasValue)
			{
				Pending final = settled.GetValueOrDefault();
				Plugin.Log.Information($"EchoSim: duty completed with {boards.Length} phase boards - posting the final one, {boards[^1].Short}, from the kill held {(completedAt - final.At).TotalSeconds:F1}s ago ({final.Casts.Count} casts over {final.Elapsed:F0}s). {intermediatesPosted} earlier phase(s) were posted this instance.", Array.Empty<object>());
				Report(boards[^1], final.Casts, final.Active, final.Elapsed, final.Downtime);
			}
			else
			{
				Plugin.Log.Warning("EchoSim: cleared " + boards[^1].Name + " but no boss death was seen, so nothing was posted - the phases could not be told apart.", Array.Empty<object>());
			}
			return;
		}
		bool partial = tracker.Partial;
		Pull? live = null;
		if (tracker.InCombat)
		{
			(IReadOnlyList<TimelineCast>, double, double, IReadOnlyList<DowntimeWindow>) split = tracker.Split();
			if (partial)
			{
				Plugin.Log.Information("EchoSim: cleared " + boards[0].Short + ", but this fight was already under way when EchoSim started watching - not posting a partial timeline.", Array.Empty<object>());
				return;
			}
			if (split.Item1.Count > 0)
			{
				live = new Pull(split.Item1, split.Item2, split.Item3, split.Item4, completedAt);
			}
		}
		Pull? pull2 = live;
		Pull? pull3;
		if (!pull2.HasValue)
		{
			if (held.HasValue)
			{
				Pull recent = held.GetValueOrDefault();
				if ((completedAt - recent.At).TotalSeconds <= 15.0)
				{
					pull3 = recent;
					goto IL_02d3;
				}
			}
			pull3 = null;
		}
		else
		{
			pull3 = pull2;
		}
		goto IL_02d3;
		IL_02d3:
		Pull? chosen = pull3;
		if (chosen.HasValue)
		{
			Pull pull4 = chosen.GetValueOrDefault();
			Report(boards[0], pull4.Casts, pull4.Active, pull4.Elapsed, pull4.Downtime);
		}
		else
		{
			Plugin.Log.Warning("EchoSim: cleared " + boards[0].Short + " but no timeline belonged to it - nothing was posted.", Array.Empty<object>());
		}
	}
}
