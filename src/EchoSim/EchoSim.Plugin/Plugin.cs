using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Configuration;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using EchoSim.Game;
using EchoSim.Shared;
using EchoSim.Sim;
using EchoSim.Sim.Analysis;
using EchoSim.Sim.Engine;
using EchoSim.Sim.Jobs;
using EchoSim.UI;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoSim;

public sealed class Plugin : IDalamudPlugin, IDisposable
{
	private const string CommandName = "/echosim";

	public readonly WindowSystem WindowSystem = new WindowSystem("EchoSim");

	private readonly MainWindow mainWindow;

	[PluginService]
	internal static IDalamudPluginInterface PluginInterface { get; private set; }

	[PluginService]
	internal static ICommandManager CommandManager { get; private set; }

	[PluginService]
	internal static IClientState ClientState { get; private set; }

	[PluginService]
	internal static IObjectTable ObjectTable { get; private set; }

	[PluginService]
	internal static IDataManager DataManager { get; private set; }

	[PluginService]
	internal static IPluginLog Log { get; private set; }

	[PluginService]
	internal static ITextureProvider TextureProvider { get; private set; }

	[PluginService]
	internal static IFramework Framework { get; private set; }

	[PluginService]
	internal static ICondition Condition { get; private set; }

	[PluginService]
	internal static IGameInteropProvider GameInterop { get; private set; }

	[PluginService]
	internal static IDutyState DutyState { get; private set; }

	public Configuration Configuration { get; }

	public Fonts Fonts { get; }

	public string Version { get; } = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";

	public LiveWindow Live { get; }

	public CombatTracker Combat { get; }

	public KillWatcher Kills { get; }

	public LeaderboardSubmitResult? LastSubmission { get; private set; }

	public Plugin()
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected O, but got Unknown
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0204: Expected O, but got Unknown
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0204: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Expected O, but got Unknown
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_0282: Expected O, but got Unknown
		Log.Information($"EchoSim {Version} starting - relay {RelayEndpoints.BaseUrl} ({"release build"}).", Array.Empty<object>());
		Configuration = (PluginInterface.GetPluginConfig() as Configuration) ?? new Configuration();
		if (Configuration.Migrate())
		{
			PluginInterface.SavePluginConfig((IPluginConfiguration)(object)Configuration);
			Log.Information("EchoSim: converted stat names in a configuration written by an older build.", Array.Empty<object>());
		}
		Fonts = new Fonts(PluginInterface);
		Combat = new CombatTracker();
		GearCatalog.Warm();
		GameData.WarmFoods();
		GameData.WarmActionIcons();
		Kills = new KillWatcher(Combat);
		Kills.Cleared += OnCleared;
		Theme.ApplyAccent(new Vector4(Configuration.AccentR, Configuration.AccentG, Configuration.AccentB, 1f));
		mainWindow = new MainWindow(this);
		WindowSystem.AddWindow((IWindow)(object)mainWindow);
		((Window)mainWindow).IsOpen = Configuration.WindowOpen;
		LiveWindow liveWindow = new LiveWindow(this);
		((Window)liveWindow).IsOpen = true;
		Live = liveWindow;
		WindowSystem.AddWindow((IWindow)(object)Live);
		CommandManager.AddHandler("/echosim", new CommandInfo(new HandlerDelegate(OnCommand))
		{
			HelpMessage = "Open the EchoSim rotation simulator."
		});
		PluginInterface.UiBuilder.Draw += WindowSystem.Draw;
		PluginInterface.UiBuilder.OpenMainUi += ToggleWindow;
		PluginInterface.UiBuilder.OpenConfigUi += ToggleWindow;
		Framework.Update += new OnUpdateDelegate(OnFrameworkUpdate);
		GameData.VerifyJobModifiers();
		GameData.VerifyAnalysisActions();
	}

	public void SaveConfig()
	{
		Configuration.WindowOpen = ((Window)mainWindow).IsOpen;
		Configuration.CaptureActiveSetup();
		PluginInterface.SavePluginConfig((IPluginConfiguration)(object)Configuration);
	}

	private void OnCommand(string command, string args)
	{
		string[] parts = args.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		if (parts.Length >= 1 && parts[0].Equals("bis", StringComparison.OrdinalIgnoreCase))
		{
			Log.Information("EchoSim: building best-in-slot sets for every job - this takes a moment.", Array.Empty<object>());
			Task.Run((Action)DumpBestInSlot);
			return;
		}
		if (parts.Length < 2 || !parts[0].Equals("dump", StringComparison.OrdinalIgnoreCase))
		{
			ToggleWindow();
			return;
		}
		string wanted = parts[1];
		JobInfo job = JobList.All().FirstOrDefault((JobInfo j) => j.Name.Equals(wanted, StringComparison.OrdinalIgnoreCase));
		if (job.Id == 0)
		{
			Log.Warning("EchoSim: no job called '" + wanted + "'. Try one of: " + string.Join(", ", from j in JobList.All()
				select j.Name), Array.Empty<object>());
			return;
		}
		try
		{
			string path = Path.Combine(PluginInterface.GetPluginConfigDirectory(), job.Name.ToLowerInvariant() + "-actions.txt");
			File.WriteAllText(path, JobResearch.Dump(job.Id, job.Name));
			Log.Information("EchoSim: wrote " + job.Name + " action data to " + path, Array.Empty<object>());
		}
		catch (Exception ex)
		{
			Log.Error(ex, "EchoSim: could not write the action dump", Array.Empty<object>());
		}
	}

	private void DumpBestInSlot()
	{
		StringBuilder lines = new StringBuilder();
		lines.AppendLine("EchoSim best-in-slot, from game item data + solved melds. Unbuffed, unfed.");
		lines.AppendLine();
		uint selectedJob = GearCatalog.ActiveJob;
		using (GearCatalog.Pin())
		{
			foreach (uint jobId in JobRegistry.Implemented)
			{
				JobDefinition definition = JobRegistry.For(jobId);
				try
				{
					IJobSim sim = definition.CreateSim();
					GearCatalog.SetJob(jobId, warm: false, force: true);
					GearCatalog.BuildNow();
					Dictionary<string, uint> selection = GearCatalog.BestAvailable(definition.TargetGcd.HasValue);
					StringBuilder stringBuilder;
					StringBuilder.AppendInterpolatedStringHandler handler;
					if (selection.Count == 0)
					{
						stringBuilder = lines;
						StringBuilder stringBuilder2 = stringBuilder;
						handler = new StringBuilder.AppendInterpolatedStringHandler(29, 1, stringBuilder);
						handler.AppendFormatted(definition.Name);
						handler.AppendLiteral(": no gear found for this job.");
						stringBuilder2.AppendLine(ref handler);
						continue;
					}
					AutoCritProfile profile = JobRegistry.AutoCritProfileFor(definition.ClassJobId);
					RelicAllocation relic = SolveRelic(selection, ToStats, sim.Role, profile);
					Dictionary<string, List<int>> melds = MeldOptimiser.Optimise(selection, relic, ToStats, null, definition.TargetGcd, profile);
					StatPreset preset = GearCatalog.ToStatPreset(selection, sim.MainStatModifier, definition.Name + " BiS", melds, relic);
					PlayerStats stats = ToStats(preset);
					int substats = preset.Crit + preset.Determination + preset.DirectHit + preset.SkillSpeed + preset.Tenacity;
					stringBuilder = lines;
					StringBuilder stringBuilder3 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder);
					handler.AppendFormatted(definition.Name);
					handler.AppendLiteral(":");
					stringBuilder3.AppendLine(ref handler);
					stringBuilder = lines;
					StringBuilder stringBuilder4 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(36, 2, stringBuilder);
					handler.AppendLiteral("    WeaponDamage = ");
					handler.AppendFormatted(preset.WeaponDamage);
					handler.AppendLiteral(", WeaponDelay = ");
					handler.AppendFormatted(preset.WeaponDelay, "F2");
					handler.AppendLiteral(",");
					stringBuilder4.AppendLine(ref handler);
					stringBuilder = lines;
					StringBuilder stringBuilder5 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(16, 1, stringBuilder);
					handler.AppendLiteral("    MainStat = ");
					handler.AppendFormatted(preset.MainStat);
					handler.AppendLiteral(",");
					stringBuilder5.AppendLine(ref handler);
					stringBuilder = lines;
					StringBuilder stringBuilder6 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(59, 4, stringBuilder);
					handler.AppendLiteral("    Crit = ");
					handler.AppendFormatted(preset.Crit);
					handler.AppendLiteral(", Determination = ");
					handler.AppendFormatted(preset.Determination);
					handler.AppendLiteral(", ");
					handler.AppendLiteral("DirectHit = ");
					handler.AppendFormatted(preset.DirectHit);
					handler.AppendLiteral(", SkillSpeed = ");
					handler.AppendFormatted(preset.SkillSpeed);
					handler.AppendLiteral(",");
					stringBuilder6.AppendLine(ref handler);
					stringBuilder = lines;
					StringBuilder stringBuilder7 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(26, 2, stringBuilder);
					handler.AppendLiteral("    Tenacity = ");
					handler.AppendFormatted(preset.Tenacity);
					handler.AppendLiteral(", Piety = ");
					handler.AppendFormatted(preset.Piety);
					handler.AppendLiteral(",");
					stringBuilder7.AppendLine(ref handler);
					stringBuilder = lines;
					StringBuilder stringBuilder8 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(56, 4, stringBuilder);
					handler.AppendLiteral("    // substats ");
					handler.AppendFormatted(substats);
					handler.AppendLiteral(" incl. Tenacity, ");
					handler.AppendLiteral("GCD ");
					handler.AppendFormatted(stats.Gcd, "F2");
					handler.AppendLiteral("s at ");
					handler.AppendFormatted(sim.HastePercent);
					handler.AppendLiteral("% haste, role ");
					handler.AppendFormatted(sim.Role);
					stringBuilder8.AppendLine(ref handler);
					lines.AppendLine();
					PlayerStats ToStats(StatPreset p)
					{
						return p.ToPlayerStats(sim, partyBonus: false, FoodDef.None, PotionDef.Grade4);
					}
				}
				catch (Exception ex)
				{
					StringBuilder stringBuilder = lines;
					StringBuilder stringBuilder9 = stringBuilder;
					StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(11, 2, stringBuilder);
					handler.AppendFormatted(definition.Name);
					handler.AppendLiteral(": FAILED - ");
					handler.AppendFormatted(ex.Message);
					stringBuilder9.AppendLine(ref handler);
				}
			}
			GearCatalog.SetJob(selectedJob, warm: true, force: true);
			try
			{
				string path = Path.Combine(PluginInterface.GetPluginConfigDirectory(), "bis-presets.txt");
				File.WriteAllText(path, lines.ToString());
				Log.Information("EchoSim: wrote best-in-slot presets to " + path, Array.Empty<object>());
			}
			catch (Exception ex2)
			{
				Log.Error(ex2, "EchoSim: could not write the best-in-slot dump", Array.Empty<object>());
			}
			string[] array = lines.ToString().Split('\n');
			foreach (string line in array)
			{
				Log.Information(line.TrimEnd(), Array.Empty<object>());
			}
		}
	}

	private static RelicAllocation SolveRelic(IReadOnlyDictionary<string, uint> selection, Func<StatPreset, PlayerStats> toStats, CombatRole role, AutoCritProfile profile = default(AutoCritProfile))
	{
		SubStat[] stats = role.RelicSubstats().ToArray();
		RelicAllocation best = new RelicAllocation();
		double bestIndex = double.NegativeInfinity;
		SubStat[] array = stats;
		foreach (SubStat majorA in array)
		{
			SubStat[] array2 = stats;
			foreach (SubStat majorB in array2)
			{
				if (majorB <= majorA)
				{
					continue;
				}
				SubStat[] array3 = stats;
				foreach (SubStat minor in array3)
				{
					if (minor != majorA && minor != majorB)
					{
						RelicAllocation candidate = new RelicAllocation
						{
							MajorA = (int)majorA,
							MajorB = (int)majorB,
							Minor = (int)minor
						};
						Dictionary<string, List<int>> melds = MeldOptimiser.Optimise(selection, candidate, toStats, null, null, profile);
						StatPreset preset = GearCatalog.ToStatPreset(selection, 100, "probe", melds, candidate);
						double index = GearMath.DamageIndex(toStats(preset), profile);
						if (!(index <= bestIndex))
						{
							bestIndex = index;
							best = candidate;
						}
					}
				}
			}
		}
		return best;
	}

	private void ToggleWindow()
	{
		((Window)mainWindow).Toggle();
	}

	private void OnFrameworkUpdate(IFramework framework)
	{
		Combat.Update();
		Kills.Update();
	}

	private void OnCleared(EncounterDef encounter, IReadOnlyList<TimelineCast> casts, double activeSeconds, double elapsed, IReadOnlyList<DowntimeWindow> downtime)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		if (!Configuration.ShareToLeaderboards)
		{
			return;
		}
		IPlayerCharacter player = ObjectTable.LocalPlayer;
		object obj;
		if (player == null)
		{
			obj = null;
		}
		else
		{
			World? valueNullable = player.HomeWorld.ValueNullable;
			if (!valueNullable.HasValue)
			{
				obj = null;
			}
			else
			{
				World valueOrDefault = valueNullable.GetValueOrDefault();
				ReadOnlySeString name = ((World)(ref valueOrDefault)).Name;
				obj = ((ReadOnlySeString)(ref name)).ExtractText();
			}
		}
		string world = (string)obj;
		if (player == null || string.IsNullOrWhiteSpace(world))
		{
			return;
		}
		LeaderboardSubmission submission = new LeaderboardSubmission
		{
			Character = ((IGameObject)player).Name.TextValue,
			World = world,
			Region = WorldRegions.ForLocalPlayer(),
			JobId = ((ICharacter)player).ClassJob.RowId,
			EncounterKey = encounter.Key,
			ActiveSeconds = activeSeconds,
			Duration = elapsed,
			OwnerKey = OwnerKey(),
			PluginVersion = Version,
			KilledAt = DateTime.UtcNow,
			Casts = casts.Select((TimelineCast c) => new LeaderboardCast
			{
				Time = c.Time,
				Action = c.Action,
				IsGcd = c.IsGcd
			}).ToList(),
			Downtime = downtime.Select((DowntimeWindow d) => new LeaderboardDowntime
			{
				Start = d.Start,
				End = d.End
			}).ToList()
		};
		Task.Run(async delegate
		{
			try
			{
				LeaderboardSubmitResult result = await LeaderboardClient.SubmitAsync(submission, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				Log.Information("EchoSim: leaderboard - " + result.Reason, Array.Empty<object>());
				LastSubmission = result;
			}
			catch (Exception ex)
			{
				Log.Warning(ex, "EchoSim: could not post to the leaderboard", Array.Empty<object>());
			}
		});
	}

	public string OwnerKey()
	{
		if (!string.IsNullOrWhiteSpace(Configuration.LeaderboardOwnerKey))
		{
			return Configuration.LeaderboardOwnerKey;
		}
		Configuration.LeaderboardOwnerKey = Guid.NewGuid().ToString("n") + Guid.NewGuid().ToString("n");
		SaveConfig();
		return Configuration.LeaderboardOwnerKey;
	}

	public void Dispose()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Expected O, but got Unknown
		Framework.Update -= new OnUpdateDelegate(OnFrameworkUpdate);
		Kills.Cleared -= OnCleared;
		Kills.Dispose();
		Combat.Dispose();
		PluginInterface.UiBuilder.Draw -= WindowSystem.Draw;
		PluginInterface.UiBuilder.OpenMainUi -= ToggleWindow;
		PluginInterface.UiBuilder.OpenConfigUi -= ToggleWindow;
		CommandManager.RemoveHandler("/echosim");
		Portraits.Dispose();
		Configuration.WindowOpen = ((Window)mainWindow).IsOpen;
		Configuration.CaptureActiveSetup();
		PluginInterface.SavePluginConfig((IPluginConfiguration)(object)Configuration);
		WindowSystem.RemoveAllWindows();
	}
}
