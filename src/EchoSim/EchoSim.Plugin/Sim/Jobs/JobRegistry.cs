using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using EchoSim.Sim.Engine;
using EchoSim.Sim.Jobs.Astrologian;
using EchoSim.Sim.Jobs.Bard;
using EchoSim.Sim.Jobs.BlackMage;
using EchoSim.Sim.Jobs.Dancer;
using EchoSim.Sim.Jobs.DarkKnight;
using EchoSim.Sim.Jobs.Dragoon;
using EchoSim.Sim.Jobs.Gunbreaker;
using EchoSim.Sim.Jobs.Machinist;
using EchoSim.Sim.Jobs.Monk;
using EchoSim.Sim.Jobs.Ninja;
using EchoSim.Sim.Jobs.Paladin;
using EchoSim.Sim.Jobs.Pictomancer;
using EchoSim.Sim.Jobs.Reaper;
using EchoSim.Sim.Jobs.RedMage;
using EchoSim.Sim.Jobs.Sage;
using EchoSim.Sim.Jobs.Samurai;
using EchoSim.Sim.Jobs.Scholar;
using EchoSim.Sim.Jobs.Summoner;
using EchoSim.Sim.Jobs.Viper;
using EchoSim.Sim.Jobs.Warrior;
using EchoSim.Sim.Jobs.WhiteMage;

namespace EchoSim.Sim.Jobs;

public static class JobRegistry
{
	public const uint NinjaId = 30u;

	public const uint MonkId = 20u;

	public const uint DragoonId = 22u;

	public const uint SamuraiId = 34u;

	public const uint ReaperId = 39u;

	public const uint ViperId = 41u;

	public const uint MachinistId = 31u;

	public const uint BardId = 23u;

	public const uint DancerId = 38u;

	public const uint BlackMageId = 25u;

	public const uint RedMageId = 35u;

	public const uint PictomancerId = 42u;

	public const uint SummonerId = 27u;

	public const uint WhiteMageId = 24u;

	public const uint ScholarId = 28u;

	public const uint AstrologianId = 33u;

	public const uint SageId = 40u;

	public const uint PaladinId = 19u;

	public const uint WarriorId = 21u;

	public const uint DarkKnightId = 32u;

	public const uint GunbreakerId = 37u;

	private static readonly Dictionary<uint, JobDefinition> Registry = new Dictionary<uint, JobDefinition>
	{
		[30u] = new JobDefinition(30u, "Ninja", () => new NinjaSim(), (IReadOnlyList<double> times) => new NinjaStandardRotation(includeOpener: true, times), StatPresets.NinjaBis, NinjaStandardRotation.PrePullSteps, NinjaStandardRotation.OpenerSteps)
		{
			TargetGcd = 2.09
		},
		[20u] = new JobDefinition(20u, "Monk", () => new MonkSim(), (IReadOnlyList<double> times) => new MonkStandardRotation(times), StatPresets.MonkBis, MonkStandardRotation.PrePullSteps, MonkStandardRotation.OpenerSteps)
		{
			TargetGcd = 1.94
		},
		[22u] = new JobDefinition(22u, "Dragoon", () => new DragoonSim(), (IReadOnlyList<double> times) => new DragoonStandardRotation(times), StatPresets.DragoonBis, DragoonStandardRotation.PrePullSteps, DragoonStandardRotation.OpenerSteps),
		[34u] = new JobDefinition(34u, "Samurai", () => new SamuraiSim(), (IReadOnlyList<double> times) => new SamuraiStandardRotation(times), StatPresets.SamuraiBis, SamuraiStandardRotation.PrePullSteps, SamuraiStandardRotation.OpenerSteps)
		{
			TargetGcd = 2.14
		},
		[39u] = new JobDefinition(39u, "Reaper", () => new ReaperSim(), (IReadOnlyList<double> times) => new ReaperStandardRotation(times), StatPresets.ReaperBis, ReaperStandardRotation.PrePullSteps, ReaperStandardRotation.OpenerSteps),
		[41u] = new JobDefinition(41u, "Viper", () => new ViperSim(), (IReadOnlyList<double> times) => new ViperStandardRotation(times), StatPresets.ViperBis, ViperStandardRotation.PrePullSteps, ViperStandardRotation.OpenerSteps)
		{
			TargetGcd = 2.09
		},
		[31u] = new JobDefinition(31u, "Machinist", () => new MachinistSim(), (IReadOnlyList<double> times) => new MachinistStandardRotation(times), StatPresets.MachinistBis, MachinistStandardRotation.PrePullSteps, MachinistStandardRotation.OpenerSteps),
		[23u] = new JobDefinition(23u, "Bard", () => new BardSim(), (IReadOnlyList<double> times) => new BardStandardRotation(times), StatPresets.BardBis, BardStandardRotation.PrePullSteps, BardStandardRotation.OpenerSteps),
		[38u] = new JobDefinition(38u, "Dancer", () => new DancerSim(), (IReadOnlyList<double> times) => new DancerStandardRotation(times), StatPresets.DancerBis, DancerStandardRotation.PrePullSteps, DancerStandardRotation.OpenerSteps),
		[25u] = new JobDefinition(25u, "Black Mage", () => new BlackMageSim(), (IReadOnlyList<double> times) => new BlackMageStandardRotation(times), StatPresets.BlackMageBis, BlackMageStandardRotation.PrePullSteps, BlackMageStandardRotation.OpenerSteps)
		{
			TargetGcd = 2.45
		},
		[35u] = new JobDefinition(35u, "Red Mage", () => new RedMageSim(), (IReadOnlyList<double> times) => new RedMageStandardRotation(times), StatPresets.RedMageBis, RedMageStandardRotation.PrePullSteps, RedMageStandardRotation.OpenerSteps),
		[42u] = new JobDefinition(42u, "Pictomancer", () => new PictomancerSim(), (IReadOnlyList<double> times) => new PictomancerStandardRotation(times), StatPresets.PictomancerBis, PictomancerStandardRotation.PrePullSteps, PictomancerStandardRotation.OpenerSteps),
		[27u] = new JobDefinition(27u, "Summoner", () => new SummonerSim(), (IReadOnlyList<double> times) => new SummonerStandardRotation(times), StatPresets.SummonerBis, SummonerStandardRotation.PrePullSteps, SummonerStandardRotation.OpenerSteps),
		[24u] = new JobDefinition(24u, "White Mage", () => new WhiteMageSim(), (IReadOnlyList<double> times) => new WhiteMageStandardRotation(times), StatPresets.WhiteMageBis, WhiteMageStandardRotation.PrePullSteps, WhiteMageStandardRotation.OpenerSteps),
		[28u] = new JobDefinition(28u, "Scholar", () => new ScholarSim(), (IReadOnlyList<double> times) => new ScholarStandardRotation(times), StatPresets.ScholarBis, ScholarStandardRotation.PrePullSteps, ScholarStandardRotation.OpenerSteps),
		[33u] = new JobDefinition(33u, "Astrologian", () => new AstrologianSim(), (IReadOnlyList<double> times) => new AstrologianStandardRotation(times), StatPresets.AstrologianBis, AstrologianStandardRotation.PrePullSteps, AstrologianStandardRotation.OpenerSteps),
		[40u] = new JobDefinition(40u, "Sage", () => new SageSim(), (IReadOnlyList<double> times) => new SageStandardRotation(times), StatPresets.SageBis, SageStandardRotation.PrePullSteps, SageStandardRotation.OpenerSteps),
		[19u] = new JobDefinition(19u, "Paladin", () => new PaladinSim(), (IReadOnlyList<double> times) => new PaladinStandardRotation(times), StatPresets.PaladinBis, PaladinStandardRotation.PrePullSteps, PaladinStandardRotation.OpenerSteps),
		[21u] = new JobDefinition(21u, "Warrior", () => new WarriorSim(), (IReadOnlyList<double> times) => new WarriorStandardRotation(times), StatPresets.WarriorBis, WarriorStandardRotation.PrePullSteps, WarriorStandardRotation.OpenerSteps),
		[32u] = new JobDefinition(32u, "Dark Knight", () => new DarkKnightSim(), (IReadOnlyList<double> times) => new DarkKnightStandardRotation(times), StatPresets.DarkKnightBis, DarkKnightStandardRotation.PrePullSteps, DarkKnightStandardRotation.OpenerSteps),
		[37u] = new JobDefinition(37u, "Gunbreaker", () => new GunbreakerSim(), (IReadOnlyList<double> times) => new GunbreakerStandardRotation(times), StatPresets.GunbreakerBis, GunbreakerStandardRotation.PrePullSteps, GunbreakerStandardRotation.OpenerSteps)
	};

	private static readonly Dictionary<uint, AutoCritProfile> AutoCritCache = new Dictionary<uint, AutoCritProfile>();

	private static readonly Lock AutoCritLock = new Lock();

	public static IReadOnlyCollection<uint> Implemented => Registry.Keys;

	public static JobDefinition Default => Registry[30u];

	public static bool IsImplemented(uint classJobId)
	{
		return Registry.ContainsKey(classJobId);
	}

	public static JobDefinition? For(uint classJobId)
	{
		return Registry.GetValueOrDefault(classJobId);
	}

	public static JobDefinition ForOrDefault(uint classJobId)
	{
		return For(classJobId) ?? Default;
	}

	public static JobDefinition? ByName(string? name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return null;
		}
		string wanted = Squash(name);
		return Registry.Values.FirstOrDefault((JobDefinition definition) => Squash(definition.Name) == wanted);
	}

	private static string Squash(string name)
	{
		return name.Replace(" ", string.Empty).ToLowerInvariant();
	}

	public static IEnumerable<JobDefinition> All()
	{
		return Registry.Values;
	}

	public static AutoCritProfile AutoCritProfileFor(uint classJobId)
	{
		using (AutoCritLock.EnterScope())
		{
			if (AutoCritCache.TryGetValue(classJobId, out var cached))
			{
				return cached;
			}
			AutoCritProfile profile = default(AutoCritProfile);
			if (Registry.TryGetValue(classJobId, out JobDefinition definition))
			{
				try
				{
					IJobSim job = definition.CreateSim();
					PlayerStats stats = definition.ReferenceGear().ToPlayerStats(job, partyBonus: false);
					profile = GearMath.AutoCritShares(new Simulator().Run(job, definition.CreateRotation(Array.Empty<double>()), stats, 180.0));
				}
				catch
				{
					profile = default(AutoCritProfile);
				}
			}
			AutoCritCache[classJobId] = profile;
			return profile;
		}
	}
}
