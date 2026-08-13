using System;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.Command;
using Dalamud.Interface.ImGuiFileDialog;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using EchoGlam.Game;
using EchoGlam.UI;

namespace EchoGlam;

public sealed class Plugin : IDalamudPlugin, IDisposable
{
	private const string CommandName = "/echoglam";

	public readonly WindowSystem WindowSystem = new WindowSystem("EchoGlam");

	private readonly MainWindow mainWindow;

	private bool catalogueStarted;

	private HashSet<ushort>? allowedRaceCategories;

	private byte cachedRace = byte.MaxValue;

	private byte cachedSex = byte.MaxValue;

	[PluginService]
	internal static IDalamudPluginInterface PluginInterface { get; private set; }

	[PluginService]
	internal static ICommandManager CommandManager { get; private set; }

	[PluginService]
	internal static IPluginLog Log { get; private set; }

	[PluginService]
	internal static IClientState ClientState { get; private set; }

	[PluginService]
	internal static IObjectTable ObjectTable { get; private set; }

	[PluginService]
	internal static IDataManager DataManager { get; private set; }

	[PluginService]
	internal static ITextureProvider TextureProvider { get; private set; }

	[PluginService]
	internal static IFramework Framework { get; private set; }

	[PluginService]
	internal static IGameInventory GameInventory { get; private set; }

	public Configuration Configuration { get; }

	public string Version { get; } = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";

	public Fonts Fonts { get; }

	public ItemCatalogue Items { get; } = new ItemCatalogue();

	public DyeCatalogue Dyes { get; } = new DyeCatalogue();

	public Wardrobe Wardrobe { get; }

	public OutfitStore Outfits { get; }

	public OwnedItems Owned { get; }

	public GalleryState Gallery { get; }

	public Screenshots Screenshots { get; } = new Screenshots();

	public FileDialogManager FileDialogs { get; } = new FileDialogManager();

	public void EnsureCatalogues()
	{
		if (catalogueStarted)
		{
			return;
		}
		catalogueStarted = true;
		Task.Run(delegate
		{
			try
			{
				Dyes.Build();
				ColourPalette.Build();
				Items.Build();
			}
			catch (Exception ex)
			{
				Log.Error(ex, "[EchoGlam] Catalogue build failed", Array.Empty<object>());
			}
		});
	}

	public bool CanWear(GlamItem item)
	{
		if (item.RaceCategory == 0)
		{
			return true;
		}
		IPlayerCharacter player = ObjectTable.LocalPlayer;
		if (player == null)
		{
			return true;
		}
		byte race = ((ICharacter)player).Customize[0];
		byte sex = ((ICharacter)player).Customize[1];
		if (allowedRaceCategories == null || race != cachedRace || sex != cachedSex)
		{
			cachedRace = race;
			cachedSex = sex;
			allowedRaceCategories = ItemCatalogue.AllowedRaceCategories(race, sex);
		}
		return allowedRaceCategories.Contains(item.RaceCategory);
	}

	public Plugin()
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected O, but got Unknown
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Expected O, but got Unknown
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Expected O, but got Unknown
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Expected O, but got Unknown
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01eb: Expected O, but got Unknown
		Configuration = (PluginInterface.GetPluginConfig() as Configuration) ?? new Configuration();
		Configuration.Migrate();
		Wardrobe = new Wardrobe(Items);
		Outfits = new OutfitStore(PluginInterface.GetPluginConfigDirectory());
		Owned = new OwnedItems(PluginInterface.GetPluginConfigDirectory());
		Gallery = new GalleryState(this);
		Fonts = new Fonts(PluginInterface);
		Vector4? accentColour = Configuration.AccentColour;
		if (accentColour.HasValue)
		{
			Vector4 accent = accentColour.GetValueOrDefault();
			Theme.ApplyAccent(accent);
		}
		mainWindow = new MainWindow(this);
		WindowSystem.AddWindow((IWindow)(object)mainWindow);
		((Window)mainWindow).IsOpen = Configuration.IsMainWindowOpen;
		CommandManager.AddHandler("/echoglam", new CommandInfo(new HandlerDelegate(OnCommand))
		{
			HelpMessage = "Opens EchoGlam."
		});
		PluginInterface.UiBuilder.Draw += DrawUi;
		PluginInterface.UiBuilder.OpenMainUi += ToggleMainWindow;
		PluginInterface.UiBuilder.OpenConfigUi += ToggleMainWindow;
		Framework.Update += new OnUpdateDelegate(OnFrameworkUpdate);
	}

	public void Dispose()
	{
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Expected O, but got Unknown
		Wardrobe.RevertAll();
		Configuration.IsMainWindowOpen = ((Window)mainWindow).IsOpen;
		Configuration.Save();
		PluginInterface.UiBuilder.Draw -= DrawUi;
		PluginInterface.UiBuilder.OpenMainUi -= ToggleMainWindow;
		PluginInterface.UiBuilder.OpenConfigUi -= ToggleMainWindow;
		Framework.Update -= new OnUpdateDelegate(OnFrameworkUpdate);
		WindowSystem.RemoveAllWindows();
		mainWindow.Dispose();
		CommandManager.RemoveHandler("/echoglam");
	}

	private void OnFrameworkUpdate(IFramework framework)
	{
		try
		{
			Wardrobe.Tick();
		}
		catch (Exception ex)
		{
			Log.Error(ex, "[EchoGlam] Wardrobe tick failed", Array.Empty<object>());
		}
		try
		{
			Owned.Tick();
		}
		catch (Exception ex2)
		{
			Log.Error(ex2, "[EchoGlam] Owned-item scan failed", Array.Empty<object>());
		}
	}

	private void OnCommand(string command, string args)
	{
		ToggleMainWindow();
	}

	private void DrawUi()
	{
		UiHelpers.SampleScale();
		WindowSystem.Draw();
		FileDialogs.Draw();
	}

	private void ToggleMainWindow()
	{
		((Window)mainWindow).IsOpen = !((Window)mainWindow).IsOpen;
	}
}
