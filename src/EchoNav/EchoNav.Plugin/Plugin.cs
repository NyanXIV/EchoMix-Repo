using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using EchoNav.Game;
using EchoNav.Nav;
using EchoNav.UI;

namespace EchoNav;

public sealed class Plugin : IDalamudPlugin, IDisposable
{
	private const string CommandName = "/echonav";

	public readonly WindowSystem WindowSystem = new WindowSystem("EchoNav");

	private readonly MainWindow mainWindow;

	private readonly DebugWindow? debugWindow;

	private readonly FateReader fateReader;

	private readonly DynamicEventReader dynamicEventReader = new DynamicEventReader();

	private JourneyStage lastJourneyStage;

	private const float MonsterRadius = 9f;

	private const int MaxMonstersConsidered = 12;

	private const float ThreatScanRange = 28f;

	private const float ArenaRadius = 40f;

	private const float DeflectionClearance = 2f;

	private uint lastSeenTerritory;

	private const long RefreshIntervalMs = 500L;

	private long lastRefreshTick;

	[PluginService]
	internal static IDalamudPluginInterface PluginInterface { get; private set; }

	[PluginService]
	internal static ICommandManager CommandManager { get; private set; }

	[PluginService]
	internal static IClientState ClientState { get; private set; }

	[PluginService]
	internal static IPluginLog Log { get; private set; }

	[PluginService]
	internal static IObjectTable ObjectTable { get; private set; }

	[PluginService]
	internal static IFramework Framework { get; private set; }

	[PluginService]
	internal static IFateTable FateTable { get; private set; }

	[PluginService]
	internal static IGameConfig GameConfig { get; private set; }

	[PluginService]
	internal static IGameInteropProvider GameInterop { get; private set; }

	[PluginService]
	internal static ISigScanner SigScanner { get; private set; }

	[PluginService]
	internal static ICondition Condition { get; private set; }

	[PluginService]
	internal static IDataManager DataManager { get; private set; }

	[PluginService]
	internal static IGameGui GameGui { get; private set; }

	[PluginService]
	internal static IAddonLifecycle AddonLifecycle { get; private set; }

	[PluginService]
	internal static ITextureProvider TextureProvider { get; private set; }

	public Configuration Configuration { get; }

	public string Version { get; } = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";

	private bool DebugWindowOpen
	{
		get
		{
			DebugWindow debugWindow = this.debugWindow;
			if (debugWindow != null)
			{
				return ((Window)debugWindow).IsOpen;
			}
			return false;
		}
	}

	public Fonts Fonts { get; }

	public TargetOrder TargetOrder { get; } = new TargetOrder();

	public MountRoster MountRoster { get; }

	public PotTracker PotTracker { get; }

	public InstanceReader InstanceReader { get; } = new InstanceReader();

	public PhantomBuffer PhantomBuffer { get; }

	public CofferCollector CofferCollector { get; }

	public TrailRecorder TrailRecorder { get; }

	public PhantomSnapshot PhantomState { get; private set; } = PhantomSnapshot.Unavailable;

	public MovementOverride MovementOverride { get; }

	public MountController MountController { get; }

	public MovementDriver MovementDriver { get; }

	public NavMeshProvider NavMesh { get; }

	public MeshRoutePlanner Router { get; }

	public AetheryteRegistry AetheryteRegistry { get; }

	public AethernetDirectory AethernetDirectory { get; }

	public AethernetMenu AethernetMenu { get; } = new AethernetMenu();

	public ReturnAction ReturnAction { get; }

	public JourneyController Journey { get; }

	public int BattleNpcsInRange { get; private set; }

	public NavSnapshot Snapshot { get; private set; } = NavSnapshot.Empty;

	public void ToggleDebugWindow()
	{
		if (debugWindow != null)
		{
			((Window)debugWindow).IsOpen = !((Window)debugWindow).IsOpen;
		}
	}

	private void AnnounceArrival()
	{
		JourneyStage stage = Journey.Stage;
		if (stage == JourneyStage.Done && lastJourneyStage != JourneyStage.Done && Configuration.ArrivalSound && Journey.AnnouncesArrival)
		{
			SoundEffects.Play(5u);
		}
		lastJourneyStage = stage;
	}

	public IReadOnlyList<Vector3> PlanRoute(Vector3 destination)
	{
		IPlayerCharacter localPlayer = ObjectTable.LocalPlayer;
		Vector3 from = ((localPlayer != null) ? ((IGameObject)localPlayer).Position : destination);
		List<MeshRoutePlanner.Obstacle> obstacles = AetheryteRegistry.Current.Select((KnownAetheryte shard) => new MeshRoutePlanner.Obstacle(shard.Position, 2.5f)).ToList();
		if (Configuration.AvoidMonsters)
		{
			obstacles.AddRange(NearbyMonsters(from, destination));
		}
		Router.SolidObjects = obstacles;
		return Router.Plan(from, destination);
	}

	private IEnumerable<MeshRoutePlanner.Obstacle> NearbyMonsters(Vector3 from, Vector3 destination)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Invalid comparison between Unknown and I4
		List<(float, MeshRoutePlanner.Obstacle)> scored = new List<(float, MeshRoutePlanner.Obstacle)>();
		try
		{
			foreach (IGameObject item in (IEnumerable<IGameObject>)ObjectTable)
			{
				IBattleNpc npc = (IBattleNpc)(object)((item is IBattleNpc) ? item : null);
				if (npc != null && (int)npc.BattleNpcKind == 5 && !((IGameObject)npc).IsDead && ((ICharacter)npc).CurrentHp != 0)
				{
					float along = ClosestApproach(from, destination, ((IGameObject)npc).Position);
					if (!(along > 27f))
					{
						scored.Add((along, new MeshRoutePlanner.Obstacle(((IGameObject)npc).Position, 9f, OnlyInTheOpen: true)));
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warning(ex, "[EchoNav] Could not read nearby monsters", Array.Empty<object>());
		}
		scored.Sort(((float Distance, MeshRoutePlanner.Obstacle Obstacle) a, (float Distance, MeshRoutePlanner.Obstacle Obstacle) b) => a.Distance.CompareTo(b.Distance));
		return from entry in scored.Take(12)
			select entry.Obstacle;
	}

	private byte KnowledgeLevel()
	{
		if (!PhantomState.Available)
		{
			return 0;
		}
		byte knowledgeLevel = PhantomState.KnowledgeLevel;
		if (knowledgeLevel > 0 && knowledgeLevel < 100)
		{
			return PhantomState.KnowledgeLevel;
		}
		uint knowledgePoints = PhantomState.KnowledgePoints;
		if (knowledgePoints != 0 && knowledgePoints < 100)
		{
			return (byte)PhantomState.KnowledgePoints;
		}
		return 0;
	}

	private List<Vector3> ThreatsNear(Vector3 playerPosition)
	{
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Invalid comparison between Unknown and I4
		List<Vector3> threats = new List<Vector3>();
		int inRange = 0;
		IPlayerCharacter localPlayer = ObjectTable.LocalPlayer;
		ulong me = ((localPlayer != null) ? ((IGameObject)localPlayer).GameObjectId : 0);
		int floor = Configuration.IgnoreMonstersBelowLevel;
		Vector3 arena = MovementDriver.FinalDestination;
		try
		{
			foreach (IGameObject item in (IEnumerable<IGameObject>)ObjectTable)
			{
				IBattleNpc npc = (IBattleNpc)(object)((item is IBattleNpc) ? item : null);
				if (npc != null && !(Vector3.Distance(((IGameObject)npc).Position, playerPosition) > 28f))
				{
					inRange++;
					if ((int)npc.BattleNpcKind == 5 && !((IGameObject)npc).IsDead && ((ICharacter)npc).CurrentHp != 0 && (floor <= 0 || ((ICharacter)npc).Level >= floor) && !(Vector3.Distance(((IGameObject)npc).Position, arena) <= 40f) && ((IGameObject)npc).TargetObjectId != me)
					{
						threats.Add(((IGameObject)npc).Position);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warning(ex, "[EchoNav] Could not read nearby monsters", Array.Empty<object>());
		}
		BattleNpcsInRange = inRange;
		return threats;
	}

	private static float ClosestApproach(Vector3 from, Vector3 to, Vector3 point)
	{
		Vector3 segment = to - from;
		float lengthSquared = segment.LengthSquared();
		if (lengthSquared < 0.01f)
		{
			return Vector3.Distance(from, point);
		}
		float t = Math.Clamp(Vector3.Dot(point - from, segment) / lengthSquared, 0f, 1f);
		return Vector3.Distance(Vector3.Lerp(from, to, t), point);
	}

	public TravelPlan PlanTravel(Vector3 destination)
	{
		IPlayerCharacter localPlayer = ObjectTable.LocalPlayer;
		Vector3 from = ((localPlayer != null) ? ((IGameObject)localPlayer).Position : destination);
		return TravelPlanner.Plan(Router, AetheryteRegistry.Current, from, destination, AetheryteRegistry.MainAetheryte, ReturnAction.IsAvailable);
	}

	private void TrackZoneVisits(uint territory)
	{
		if (territory != lastSeenTerritory)
		{
			lastSeenTerritory = territory;
			if (SupportedZones.Supports(territory))
			{
				Configuration.ZoneVisit++;
				Configuration.Save();
			}
		}
	}

	private PotInstance CurrentPotInstance()
	{
		return new PotInstance(Configuration.ZoneVisit);
	}

	public Plugin()
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected O, but got Unknown
		//IL_02ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0309: Expected O, but got Unknown
		//IL_0304: Unknown result type (might be due to invalid IL or missing references)
		//IL_0309: Unknown result type (might be due to invalid IL or missing references)
		//IL_0319: Expected O, but got Unknown
		//IL_0387: Unknown result type (might be due to invalid IL or missing references)
		//IL_0391: Expected O, but got Unknown
		Configuration = (PluginInterface.GetPluginConfig() as Configuration) ?? new Configuration();
		Configuration.Migrate();
		fateReader = new FateReader(FateTable);
		MountRoster = new MountRoster(DataManager);
		PotTracker = new PotTracker(Configuration);
		MovementOverride = new MovementOverride(GameInterop, SigScanner);
		MountController = new MountController(Condition, Configuration);
		MovementDriver = new MovementDriver(GameConfig, Configuration, MovementOverride, MountController);
		NavMesh = new NavMeshProvider(DataManager, ClientState, PluginInterface.AssemblyLocation.DirectoryName ?? string.Empty, PluginInterface.GetPluginConfigDirectory());
		Router = new MeshRoutePlanner(NavMesh)
		{
			Log = delegate(string message)
			{
				Log.Warning("[EchoNav] " + message, Array.Empty<object>());
			}
		};
		MovementDriver.IsOpenGround = (Vector3 point) => Router.IsOpenGround(point, 2f);
		AetheryteRegistry = new AetheryteRegistry(ObjectTable, ClientState, PluginInterface.GetPluginConfigDirectory());
		AethernetDirectory = new AethernetDirectory(DataManager);
		ReturnAction = new ReturnAction(DataManager, Condition);
		PhantomBuffer = new PhantomBuffer(Configuration, Condition, ObjectTable, MovementDriver, MountController);
		CofferCollector = new CofferCollector(Configuration, Condition, ObjectTable, MovementDriver);
		TrailRecorder = new TrailRecorder(PluginInterface.GetPluginConfigDirectory());
		Journey = new JourneyController(ObjectTable, MovementDriver, AethernetMenu, ReturnAction, PhantomBuffer, CofferCollector);
		Fonts = new Fonts(PluginInterface);
		Vector4? accentColour = Configuration.AccentColour;
		if (accentColour.HasValue)
		{
			Vector4 accent = accentColour.GetValueOrDefault();
			Theme.ApplyAccent(accent);
		}
		EncounterArt art = new EncounterArt(TextureProvider);
		mainWindow = new MainWindow(this, art);
		WindowSystem.AddWindow((IWindow)(object)mainWindow);
		((Window)mainWindow).IsOpen = Configuration.IsMainWindowOpen;
		CommandManager.AddHandler("/echonav", new CommandInfo(new HandlerDelegate(OnCommand))
		{
			HelpMessage = "Opens EchoNav."
		});
		lastSeenTerritory = ClientState.TerritoryType;
		PluginInterface.UiBuilder.Draw += DrawUi;
		PluginInterface.UiBuilder.OpenMainUi += ToggleMainWindow;
		PluginInterface.UiBuilder.OpenConfigUi += ToggleMainWindow;
		Framework.Update += new OnUpdateDelegate(OnFrameworkUpdate);
	}

	public void Dispose()
	{
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Expected O, but got Unknown
		Journey.Stop();
		MovementDriver.Stop();
		Configuration.IsMainWindowOpen = ((Window)mainWindow).IsOpen;
		if (debugWindow != null)
		{
			Configuration.IsDebugWindowOpen = ((Window)debugWindow).IsOpen;
		}
		Configuration.Save();
		PluginInterface.UiBuilder.Draw -= DrawUi;
		PluginInterface.UiBuilder.OpenMainUi -= ToggleMainWindow;
		PluginInterface.UiBuilder.OpenConfigUi -= ToggleMainWindow;
		Framework.Update -= new OnUpdateDelegate(OnFrameworkUpdate);
		AetheryteRegistry.SaveNow();
		NavMesh.Dispose();
		MovementOverride.Dispose();
		WindowSystem.RemoveAllWindows();
		CommandManager.RemoveHandler("/echonav");
	}

	private void OnCommand(string command, string args)
	{
		if (debugWindow != null && args.Trim().Equals("debug", StringComparison.OrdinalIgnoreCase))
		{
			((Window)debugWindow).IsOpen = !((Window)debugWindow).IsOpen;
		}
		else
		{
			ToggleMainWindow();
		}
	}

	private void DrawUi()
	{
		UiHelpers.SampleScale();
		WindowSystem.Draw();
	}

	private void ToggleMainWindow()
	{
		((Window)mainWindow).IsOpen = !((Window)mainWindow).IsOpen;
	}

	private void OnFrameworkUpdate(IFramework framework)
	{
		IPlayerCharacter localPlayer = ObjectTable.LocalPlayer;
		NavMesh.Tick();
		TrackZoneVisits(ClientState.TerritoryType);
		InstanceReader.Tick(ClientState.TerritoryType);
		if (((Window)mainWindow).IsOpen || DebugWindowOpen)
		{
			MountRoster.Tick();
		}
		if (!SupportedZones.Supports(ClientState.TerritoryType))
		{
			if (Journey.Stage != JourneyStage.Idle || MovementDriver.IsRunning)
			{
				Journey.Stop();
			}
			Snapshot = NavSnapshot.Empty with
			{
				TerritoryType = ClientState.TerritoryType,
				MeshDetail = NavMesh.Detail
			};
			return;
		}
		if (localPlayer != null)
		{
			if (MovementDriver.IsRunning)
			{
				MovementDriver.Threats = (Configuration.AvoidMonsters ? ThreatsNear(((IGameObject)localPlayer).Position) : new List<Vector3>());
				MovementDriver.Tick(((IGameObject)localPlayer).Position);
			}
			AetheryteRegistry.Tick();
			AethernetMenu.Refresh();
			AethernetMenu.Tick();
			Journey.Tick(((IGameObject)localPlayer).Position, PlanRoute);
			AnnounceArrival();
			PhantomBuffer.Tick(((IGameObject)localPlayer).Position, !Journey.IsBuffing && (Journey.IsRunning || MovementDriver.IsRunning));
			CofferCollector.Tick(((IGameObject)localPlayer).Position);
			TrailRecorder.Tick(((IGameObject)localPlayer).Position);
			if (AethernetMenu.IsOpen)
			{
				AetheryteRegistry.LearnName(((IGameObject)localPlayer).Position, AethernetMenu.CurrentLocation);
			}
		}
		if (!((Window)mainWindow).IsOpen && !DebugWindowOpen)
		{
			return;
		}
		long now = Environment.TickCount64;
		if (now - lastRefreshTick < 500)
		{
			return;
		}
		lastRefreshTick = now;
		try
		{
			KnownAetheryte baseCamp = AetheryteRegistry.MainAetheryte;
			IReadOnlyList<NavTarget> fates = fateReader.Read();
			PotTracker.Observe(fates, CurrentPotInstance());
			Snapshot = new NavSnapshot
			{
				TerritoryType = ClientState.TerritoryType,
				Pots = PotTracker.Forecast,
				HasPlayer = (localPlayer != null),
				PlayerPosition = ((localPlayer != null) ? ((IGameObject)localPlayer).Position : default(Vector3)),
				BaseCamp = baseCamp?.Position,
				BaseCampName = (baseCamp?.DisplayName ?? string.Empty),
				ReturnAvailable = ReturnAction.IsAvailable,
				Fates = fates,
				DynamicEvents = dynamicEventReader.Read(ClientState.TerritoryType),
				MeshState = NavMesh.State,
				MeshDetail = NavMesh.Detail
			};
			TargetOrder.Observe(Snapshot.AllTargets);
			PhantomState = PhantomReader.Read();
		}
		catch (Exception ex)
		{
			Log.Error(ex, "[EchoNav] Failed to refresh zone snapshot", Array.Empty<object>());
		}
	}
}
