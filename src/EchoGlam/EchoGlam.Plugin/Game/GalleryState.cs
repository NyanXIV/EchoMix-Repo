using System;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using EchoGlam.Shared;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoGlam.Game;

public sealed class GalleryState
{
	private readonly Plugin plugin;

	private bool settingsAsked;

	public GallerySettings Settings { get; private set; } = new GallerySettings();

	public ProfileDetail? MyProfile { get; private set; }

	public string? ProfileError { get; private set; }

	public bool LoadingProfile { get; private set; }

	public bool SettingsLoaded { get; private set; }

	public string OwnerKey => plugin.Configuration.EnsureOwnerKey();

	public static (string Name, string World) Character
	{
		get
		{
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_0039: Unknown result type (might be due to invalid IL or missing references)
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			IPlayerCharacter player = Plugin.ObjectTable.LocalPlayer;
			string item = ((player != null) ? ((IGameObject)player).Name.TextValue : null) ?? string.Empty;
			object obj;
			if (player == null)
			{
				obj = null;
			}
			else
			{
				World value = player.HomeWorld.Value;
				ReadOnlySeString name = ((World)(ref value)).Name;
				obj = ((ReadOnlySeString)(ref name)).ExtractText();
			}
			if (obj == null)
			{
				obj = string.Empty;
			}
			return (Name: item, World: (string)obj);
		}
	}

	public bool CanPublish
	{
		get
		{
			if (SettingsLoaded)
			{
				return Settings.SubmissionsOpen;
			}
			return true;
		}
	}

	public GalleryState(Plugin plugin)
	{
		this.plugin = plugin;
	}

	public void EnsureSettings()
	{
		if (settingsAsked)
		{
			return;
		}
		settingsAsked = true;
		Task.Run(async delegate
		{
			try
			{
				Settings = await GalleryClient.SettingsAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				SettingsLoaded = true;
				Plugin.Log.Information($"[EchoGlam] Gallery settings: submissions {(Settings.SubmissionsOpen ? "open" : "closed")}, {Settings.Tags.Length} tag(s), {Settings.MaximumImages} image(s) per glamour.", Array.Empty<object>());
			}
			catch (Exception ex)
			{
				Plugin.Log.Warning("[EchoGlam] Gallery settings unavailable: " + ex.Message, Array.Empty<object>());
			}
		});
	}

	public void RefreshProfile(bool force = false)
	{
		if (LoadingProfile || (MyProfile != null && !force))
		{
			return;
		}
		LoadingProfile = true;
		ProfileError = null;
		Task.Run(async delegate
		{
			_ = 1;
			try
			{
				MyProfile = await GalleryClient.MyProfileAsync(OwnerKey, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				await SyncCharacterAsync().ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex)
			{
				ProfileError = ex.Message;
				Plugin.Log.Warning("[EchoGlam] Profile unavailable: " + ex.Message, Array.Empty<object>());
			}
			finally
			{
				LoadingProfile = false;
			}
		});
	}

	public void Adopt(ProfileDetail profile)
	{
		MyProfile = profile;
	}

	public static Task<(string Name, string World)> CharacterAsync()
	{
		return Plugin.Framework.RunOnTick<(string, string)>((Func<(string, string)>)(() => Character), default(TimeSpan), 0, default(CancellationToken));
	}

	private async Task SyncCharacterAsync()
	{
		ProfileDetail profile = MyProfile;
		if (profile == null)
		{
			return;
		}
		var (name, world) = await CharacterAsync().ConfigureAwait(continueOnCapturedContext: false);
		if (string.IsNullOrEmpty(name) || (profile.DisplayName == name && profile.HomeWorld == world))
		{
			return;
		}
		try
		{
			MyProfile = await GalleryClient.UpdateProfileAsync(new ProfileSubmission
			{
				OwnerKey = OwnerKey,
				DisplayName = name,
				HomeWorld = world,
				Bio = profile.Bio
			}, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning("[EchoGlam] Couldn't sync the profile name: " + ex.Message, Array.Empty<object>());
		}
	}
}
