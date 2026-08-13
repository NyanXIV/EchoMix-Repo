using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Configuration;
using EchoSim.Sim;

namespace EchoSim;

public sealed class Configuration : IPluginConfiguration
{
	public const double DefaultFightDuration = 600.0;

	public const float DefaultWindowWidth = 760f;

	public const float DefaultWindowHeight = 680f;

	public const float UnsetPosition = -99999f;

	public int Version { get; set; } = 1;

	public double FightDuration { get; set; } = 600.0;

	public int Targets { get; set; } = 1;

	public bool AssumePositionals { get; set; }

	public bool PartyBonus { get; set; }

	public StatPreset Stats { get; set; } = StatPresets.NinjaBis();

	public string PotionTimingsText { get; set; } = "0, 5, 10";

	public int PotionGradeIndex { get; set; }

	public Dictionary<string, uint> GearSelection { get; set; } = new Dictionary<string, uint>();

	public Dictionary<string, List<int>> MateriaSelection { get; set; } = new Dictionary<string, List<int>>();

	public RelicAllocation Relic { get; set; } = new RelicAllocation();

	public bool StatsFromCharacterSheet { get; set; }

	public Dictionary<string, int> InferredRelicStats { get; set; } = new Dictionary<string, int>();

	public StatPreset? BaselineStats { get; set; }

	public Dictionary<string, uint> BaselineGear { get; set; } = new Dictionary<string, uint>();

	public Dictionary<string, List<int>> BaselineMateria { get; set; } = new Dictionary<string, List<int>>();

	public Dictionary<string, int> BaselineRelicStats { get; set; } = new Dictionary<string, int>();

	public bool HasBaseline => BaselineStats != null;

	public Dictionary<string, int> ModelError { get; set; } = new Dictionary<string, int>();

	public Dictionary<string, int> ModelCorrection { get; set; } = new Dictionary<string, int>();

	public Dictionary<uint, JobSetup> JobSetups { get; set; } = new Dictionary<uint, JobSetup>();

	public uint SelectedJobId { get; set; } = 30u;

	public uint FoodItemId { get; set; }

	public bool ShowLiveScore { get; set; }

	public bool LiveScoreAlwaysOn { get; set; }

	public float LiveScoreX { get; set; } = -99999f;

	public float LiveScoreY { get; set; } = -99999f;

	public bool ShareToLeaderboards { get; set; }

	public string LeaderboardOwnerKey { get; set; } = string.Empty;

	public string LeaderboardEncounter { get; set; } = "fru";

	public float WindowWidth { get; set; } = 760f;

	public float WindowHeight { get; set; } = 680f;

	public bool WindowLocked { get; set; }

	public string? LastSeenChangelogVersion { get; set; }

	public float FullWindowX { get; set; } = -99999f;

	public float FullWindowY { get; set; } = -99999f;

	public float MinimisedX { get; set; } = -99999f;

	public float MinimisedY { get; set; } = -99999f;

	public bool WindowOpen { get; set; } = true;

	public float AccentR { get; set; } = 0.98f;

	public float AccentG { get; set; } = 0.72f;

	public float AccentB { get; set; } = 0.22f;

	public uint[] PartyJobs { get; set; } = new uint[7];

	public bool DancePartner { get; set; }

	public bool CardTarget { get; set; }

	public bool AlignPartyBuffs { get; set; } = true;

	public bool UsePartyBuffs { get; set; }

	public List<double> PotionTimes
	{
		get
		{
			if (!PotionTimings.TryParse(PotionTimingsText, FightDuration, out List<double> times, out string _))
			{
				return new List<double>();
			}
			return times;
		}
	}

	public PotionDef Potion => PotionDef.All[Math.Clamp(PotionGradeIndex, 0, PotionDef.All.Length - 1)];

	public void CaptureActiveSetup()
	{
		JobSetups[SelectedJobId] = JobSetup.Capture(this);
	}

	public bool ApplySetup(uint jobId)
	{
		CaptureActiveSetup();
		SelectedJobId = jobId;
		if (JobSetups.TryGetValue(jobId, out JobSetup saved))
		{
			saved.ApplyTo(this);
			return true;
		}
		JobSetup.Reset(this);
		return false;
	}

	public bool Migrate()
	{
		bool changed = false;
		changed |= Canonicalise(InferredRelicStats);
		changed |= Canonicalise(BaselineRelicStats);
		changed |= Canonicalise(ModelError);
		changed |= Canonicalise(ModelCorrection);
		foreach (JobSetup setup in JobSetups.Values)
		{
			changed |= Canonicalise(setup.InferredRelicStats);
			changed |= Canonicalise(setup.BaselineRelicStats);
			changed |= Canonicalise(setup.ModelError);
			changed |= Canonicalise(setup.ModelCorrection);
		}
		if (!JobSetups.ContainsKey(SelectedJobId))
		{
			CaptureActiveSetup();
			changed = true;
		}
		return changed;
		static bool Canonicalise(Dictionary<string, int> stored)
		{
			bool changed2 = false;
			foreach (string key in stored.Keys.ToList())
			{
				if (SubStats.TryParse(key, out var stat))
				{
					string canonical = stat.ToString();
					if (!(canonical == key))
					{
						stored[canonical] = stored.GetValueOrDefault(canonical) + stored[key];
						stored.Remove(key);
						changed2 = true;
					}
				}
			}
			return changed2;
		}
	}
}
