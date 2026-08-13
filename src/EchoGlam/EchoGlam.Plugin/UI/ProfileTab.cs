using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Textures.TextureWraps;
using EchoGlam.Game;
using EchoGlam.Shared;
using EchoGlam.UI.Controls;

namespace EchoGlam.UI;

public sealed class ProfileTab : IDisposable
{
	private readonly Plugin plugin;

	private readonly GalleryImages images;

	private string? viewingId;

	private ProfileDetail? viewing;

	private string? viewingError;

	private bool editing;

	private string draftName = string.Empty;

	private string draftBio = string.Empty;

	private string draftWorld = string.Empty;

	private bool saving;

	private string? problem;

	private readonly ImageCropDialog cropper = new ImageCropDialog();

	private bool showingFavourites;

	private Action? returnTo;

	private int lastDrawnFrame = -10;

	private const string ReportPopupId = "##echoglamprofilereport";

	private string reportNote = string.Empty;

	private string reportReason = string.Empty;

	private bool reporting;

	private string? reportDone;

	private GalleryState State => plugin.Gallery;

	public event Action<string>? OpenGlamour;

	public ProfileTab(Plugin plugin, GalleryImages images)
	{
		this.plugin = plugin;
		this.images = images;
	}

	public void Dispose()
	{
		cropper.Draw();
	}

	public void View(string? profileId, Action? back = null)
	{
		returnTo = back;
		viewing = null;
		viewingError = null;
		editing = false;
		if (profileId == null || profileId == State.MyProfile?.Id)
		{
			viewingId = null;
			return;
		}
		viewingId = profileId;
		LoadViewing(profileId);
	}

	public void Draw()
	{
		State.EnsureSettings();
		cropper.Draw();
		int frame = ImGui.GetFrameCount();
		bool returning = frame - lastDrawnFrame > 1;
		lastDrawnFrame = frame;
		if (viewingId != null)
		{
			DrawSomebodyElse();
			return;
		}
		State.RefreshProfile(returning && !editing);
		DrawMine();
	}

	private void DrawMine()
	{
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		string failure = State.ProfileError;
		if (failure != null)
		{
			DrawNotice((FontAwesomeIcon)58717, "Your profile couldn't be loaded", failure);
			return;
		}
		ProfileDetail profile = State.MyProfile;
		if (profile == null)
		{
			DrawNotice((FontAwesomeIcon)61712, "Loading", "Fetching your profile.");
			return;
		}
		DrawHeader(profile, mine: true);
		ImGui.Dummy(new Vector2(0f, 10f * scale));
		float height = 24f * scale;
		string label = $"Published ({profile.Glamours.Count})";
		Vector2 size = new Vector2(0f, height);
		bool selected = !showingFavourites;
		if (EchoButton.Draw("##mineglam", label, size, null, null, null, selected))
		{
			showingFavourites = false;
		}
		ImGui.SameLine(0f, 6f * scale);
		string label2 = $"Saved ({profile.Favourites.Count})";
		Vector2 size2 = new Vector2(0f, height);
		selected = showingFavourites;
		if (EchoButton.Draw("##minefav", label2, size2, null, null, null, selected))
		{
			showingFavourites = true;
		}
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		List<GlamourSummary> list = (showingFavourites ? profile.Favourites : profile.Glamours);
		if (list.Count == 0)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(showingFavourites ? "Nothing saved yet. The star on a glamour keeps it here." : "Nothing published yet. Build a look in the Dressing Room, then publish it from the Gallery."));
		}
		else
		{
			DrawGrid(list, !showingFavourites);
		}
	}

	private void DrawHeader(ProfileSummary profile, bool mine)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_023d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_034a: Unknown result type (might be due to invalid IL or missing references)
		//IL_052e: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c8: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float width = ImGui.GetContentRegionAvail().X;
		float contentLeft = ImGui.GetCursorPosX();
		float bannerHeight = MathF.Min(180f * scale, width / 4f);
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImGui.Dummy(new Vector2(width, bannerHeight));
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(width, bannerHeight), ImGui.GetColorU32(Theme.Tinted(0.1f)), Theme.CardRounding);
		if (profile.HasBanner)
		{
			IDalamudTextureWrap banner = images.Get(GalleryClient.BannerUrl(profile));
			if (banner != null)
			{
				var (uv0, uv1) = Cover(banner.Width, banner.Height, width, bannerHeight);
				((ImDrawListPtr)(ref drawList)).AddImageRounded(banner.Handle, origin, origin + new Vector2(width, bannerHeight), uv0, uv1, ImGui.GetColorU32(Vector4.One), Theme.CardRounding);
			}
		}
		((ImDrawListPtr)(ref drawList)).AddRect(origin, origin + new Vector2(width, bannerHeight), ImGui.GetColorU32(Theme.Border), Theme.CardRounding, (ImDrawFlags)0, 1.2f * scale);
		float avatarSize = 130f * scale;
		Vector2 avatarMin = new Vector2(origin.X + 16f * scale, origin.Y + bannerHeight - avatarSize / 2f);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(avatarMin - new Vector2(3f * scale, 3f * scale), avatarMin + new Vector2(avatarSize + 3f * scale, avatarSize + 3f * scale), ImGui.GetColorU32(Theme.Background), 10f * scale);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(avatarMin, avatarMin + new Vector2(avatarSize, avatarSize), ImGui.GetColorU32(Theme.Tinted(0.16f)), 8f * scale);
		if (profile.HasAvatar)
		{
			IDalamudTextureWrap avatar = images.Get(GalleryClient.AvatarUrl(profile));
			if (avatar != null)
			{
				((ImDrawListPtr)(ref drawList)).AddImageRounded(avatar.Handle, avatarMin, avatarMin + new Vector2(avatarSize, avatarSize), Vector2.Zero, Vector2.One, ImGui.GetColorU32(Vector4.One), 8f * scale);
				goto IL_027c;
			}
		}
		using (plugin.Fonts.Icon.PushSafe())
		{
			UiHelpers.DrawScaledIcon(drawList, (FontAwesomeIcon)61447, avatarMin + new Vector2(avatarSize / 2f, avatarSize / 2f), ImGui.GetColorU32(Theme.TextDisabled));
		}
		goto IL_027c;
		IL_027c:
		((ImDrawListPtr)(ref drawList)).AddRect(avatarMin, avatarMin + new Vector2(avatarSize, avatarSize), ImGui.GetColorU32(Theme.Accent), 8f * scale, (ImDrawFlags)0, 1.5f * scale);
		ImGui.Dummy(new Vector2(0f, avatarSize / 2f + 6f * scale));
		float x = ImGui.GetCursorPosX() + 16f * scale + avatarSize + 14f * scale;
		float textTop = ImGui.GetCursorPosY() - avatarSize / 2f - 2f * scale;
		ImGui.SetCursorPos(new Vector2(x, textTop));
		ImGui.BeginGroup();
		string name = (string.IsNullOrWhiteSpace(profile.DisplayName) ? "Unnamed" : profile.DisplayName);
		float nameHeight;
		using (plugin.Fonts.Header.PushSafe())
		{
			nameHeight = ImGui.GetTextLineHeight();
			ImGui.TextUnformatted(ImU8String.op_Implicit(name));
		}
		if (mine && !editing)
		{
			float buttonHeight = 24f * scale;
			float editWidth = EchoButton.ContentSize("Edit", plugin.Fonts.Icon, (FontAwesomeIcon)62719).X;
			ImGui.SameLine(0f, 0f);
			ImGui.SetCursorPosX(contentLeft + width - editWidth);
			ImGui.SetCursorPosY(ImGui.GetCursorPosY() + MathF.Max(0f, (nameHeight - buttonHeight) / 2f));
			Vector2 size = new Vector2(0f, buttonHeight);
			IFontHandle icon = plugin.Fonts.Icon;
			FontAwesomeIcon? icon2 = (FontAwesomeIcon)62719;
			if (EchoButton.Draw("##editprofile", "Edit", size, null, icon, icon2, selected: false, enabled: true, "Your bio, avatar and banner."))
			{
				draftName = profile.DisplayName;
				draftBio = State.MyProfile?.Bio ?? string.Empty;
				draftWorld = profile.HomeWorld;
				editing = true;
				problem = null;
			}
		}
		string where = (string.IsNullOrWhiteSpace(profile.HomeWorld) ? "" : (profile.HomeWorld + "  ·  "));
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(39, 5);
		((ImU8String)(ref val)).AppendFormatted<string>(where);
		((ImU8String)(ref val)).AppendFormatted<int>(profile.Published);
		((ImU8String)(ref val)).AppendLiteral(" published  ·  ");
		((ImU8String)(ref val)).AppendFormatted<int>(profile.Followers);
		((ImU8String)(ref val)).AppendLiteral(" follower");
		((ImU8String)(ref val)).AppendFormatted<string>((profile.Followers == 1) ? "" : "s");
		((ImU8String)(ref val)).AppendLiteral("  ·  ");
		((ImU8String)(ref val)).AppendFormatted<int>(profile.Following);
		((ImU8String)(ref val)).AppendLiteral(" following");
		ImGui.TextColored(ref Theme.TextDim, val);
		if (!mine)
		{
			ImGui.Dummy(new Vector2(0f, 6f * scale));
			DrawTheirControls(profile);
		}
		ImGui.EndGroup();
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		if (mine)
		{
			DrawMyControls();
		}
		ProfileDetail theirs = viewing;
		if (theirs != null)
		{
			string bio = theirs.Bio;
			if (bio != null && bio.Length > 0 && !mine)
			{
				ImGui.Dummy(new Vector2(0f, 6f * scale));
				ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
				ImGui.TextUnformatted(ImU8String.op_Implicit(theirs.Bio));
				ImGui.PopTextWrapPos();
			}
		}
	}

	private void DrawMyControls()
	{
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0362: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float height = 24f * scale;
		ProfileDetail profile = State.MyProfile;
		if (!editing)
		{
			if (!string.IsNullOrWhiteSpace(profile.Bio))
			{
				ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X);
				ImGui.TextUnformatted(ImU8String.op_Implicit(profile.Bio));
				ImGui.PopTextWrapPos();
			}
			string issue = problem;
			if (issue != null)
			{
				ImGui.Dummy(new Vector2(0f, 4f * scale));
				ImGui.TextColored(ref Theme.Bad, ImU8String.op_Implicit(issue));
			}
			return;
		}
		float width = ImGui.GetContentRegionAvail().X;
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(11, 1);
		((ImU8String)(ref val)).AppendLiteral("Bio  (");
		((ImU8String)(ref val)).AppendFormatted<int>(draftBio.Length);
		((ImU8String)(ref val)).AppendLiteral("/400)");
		ImGui.TextColored(ref Theme.TextDim, val);
		ImGui.InputTextMultiline(ImU8String.op_Implicit("##profilebio"), ref draftBio, 400, new Vector2(width, 64f * scale), (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		ImGui.Dummy(new Vector2(0f, 10f * scale));
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Pictures"));
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		string label = (profile.HasAvatar ? "Change Avatar" : "Add Avatar");
		Vector2 size = new Vector2(0f, height);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)61502;
		string tooltip = (profile.HasAvatar ? "Right-click to remove it." : "Pick a picture.");
		if (EchoButton.Draw("##setavatar", label, size, null, icon, icon2, selected: false, enabled: true, tooltip))
		{
			PickPicture(avatar: true);
		}
		if (EchoButton.RightClicked() && profile.HasAvatar)
		{
			ClearPicture(avatar: true);
		}
		ImGui.SameLine(0f, 6f * scale);
		string label2 = (profile.HasBanner ? "Change Banner" : "Add Banner");
		Vector2 size2 = new Vector2(0f, height);
		icon = plugin.Fonts.Icon;
		icon2 = (FontAwesomeIcon)62210;
		tooltip = (profile.HasBanner ? "Right-click to remove it." : "Pick a picture.");
		if (EchoButton.Draw("##setbanner", label2, size2, null, icon, icon2, selected: false, enabled: true, tooltip))
		{
			PickPicture(avatar: false);
		}
		if (EchoButton.RightClicked() && profile.HasBanner)
		{
			ClearPicture(avatar: false);
		}
		ImGui.Dummy(new Vector2(0f, 10f * scale));
		string label3 = (saving ? "Saving..." : "Save");
		Vector2 size3 = new Vector2(0f, height);
		bool enabled = !saving;
		if (EchoButton.Draw("##saveprofile", label3, size3, null, null, null, selected: false, enabled))
		{
			SaveProfile();
		}
		ImGui.SameLine(0f, 6f * scale);
		Vector2 size4 = new Vector2(0f, height);
		enabled = !saving;
		if (EchoButton.Draw("##cancelprofile", "Cancel", size4, null, null, null, selected: false, enabled))
		{
			editing = false;
			problem = null;
		}
		string message = problem;
		if (message != null)
		{
			ImGui.Dummy(new Vector2(0f, 4f * scale));
			ImGui.TextColored(ref Theme.Bad, ImU8String.op_Implicit(message));
		}
	}

	private void DrawTheirControls(ProfileSummary profile)
	{
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float height = 24f * scale;
		string label = (profile.IsFollowing ? "Following" : "Follow");
		Vector2 size = new Vector2(0f, height);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)(profile.IsFollowing ? 62716 : 62004);
		if (EchoButton.Draw(selected: profile.IsFollowing, id: "##follow", label: label, size: size, accentOverride: null, iconFont: icon, icon: icon2))
		{
			ToggleFollow(profile.Id);
		}
		ImGui.SameLine(0f, 6f * scale);
		Vector2 size2 = new Vector2(0f, height);
		icon = plugin.Fonts.Icon;
		icon2 = (FontAwesomeIcon)61476;
		if (EchoButton.Draw("##reportprofile", null, size2, null, icon, icon2, selected: false, enabled: true, "Report this profile."))
		{
			ImGui.OpenPopup(ImU8String.op_Implicit("##echoglamprofilereport"), (ImGuiPopupFlags)0);
		}
		DrawReportPopup(profile.Id);
	}

	private void DrawSomebodyElse()
	{
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		DrawBack();
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		string failure = viewingError;
		if (failure != null)
		{
			DrawNotice((FontAwesomeIcon)58717, "That profile couldn't be opened", failure);
			return;
		}
		ProfileDetail profile = viewing;
		if (profile == null)
		{
			DrawNotice((FontAwesomeIcon)61712, "Loading", "Fetching that profile.");
			return;
		}
		DrawHeader(profile, mine: false);
		ImGui.Dummy(new Vector2(0f, 12f * scale));
		if (profile.Glamours.Count == 0)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Nothing published."));
			return;
		}
		Theme.SectionHeader($"Published ({profile.Glamours.Count})");
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		DrawGrid(profile.Glamours, mine: false);
	}

	private void DrawBack()
	{
		Vector2 size = new Vector2(0f, 26f * UiHelpers.Scale);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)61523;
		if (EchoButton.Draw("##profileback", "Back", size, null, icon, icon2))
		{
			Action back = returnTo;
			returnTo = null;
			if (back != null)
			{
				back();
			}
			else
			{
				View(null);
			}
		}
	}

	private void LoadViewing(string profileId)
	{
		Task.Run(async delegate
		{
			try
			{
				ProfileDetail loaded = await GalleryClient.ProfileAsync(profileId, State.OwnerKey, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				if (loaded == null)
				{
					viewingError = "It isn't there any more.";
				}
				else if (loaded.Mine)
				{
					viewingId = null;
				}
				else
				{
					viewing = loaded;
				}
			}
			catch (Exception ex)
			{
				viewingError = ex.Message;
			}
		});
	}

	private void DrawGrid(List<GlamourSummary> entries, bool mine)
	{
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float gap = 10f * scale;
		float available = ImGui.GetContentRegionAvail().X;
		int columns = Math.Max(1, (int)((available + gap) / (200f * scale + gap)));
		float cardWidth = (available - gap * (float)(columns - 1)) / (float)columns;
		float imageHeight = ImageProcessor.HeightFor(cardWidth);
		float cardHeight = imageHeight + 46f * scale;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		ImU8String val = default(ImU8String);
		for (int i = 0; i < entries.Count; i++)
		{
			if (i % columns != 0)
			{
				ImGui.SameLine(0f, gap);
			}
			GlamourSummary entry = entries[i];
			Vector2 pos = ImGui.GetCursorScreenPos();
			Vector2 size = new Vector2(cardWidth, cardHeight);
			((ImU8String)(ref val))._002Ector(10, 1);
			((ImU8String)(ref val)).AppendLiteral("##profcard");
			((ImU8String)(ref val)).AppendFormatted<string>(entry.Id);
			bool num = ImGui.InvisibleButton(val, size, (ImGuiButtonFlags)1);
			bool hovered = ImGui.IsItemHovered();
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + size, ImGui.GetColorU32(Theme.Panel), Theme.CardRounding);
			if (entry.ImageCount > 0)
			{
				IDalamudTextureWrap texture = images.Get(GalleryClient.ImageUrl(entry, 0, card: true));
				if (texture != null)
				{
					((ImDrawListPtr)(ref drawList)).AddImageRounded(texture.Handle, pos, pos + new Vector2(cardWidth, imageHeight), Vector2.Zero, Vector2.One, ImGui.GetColorU32(Vector4.One), Theme.CardRounding, (ImDrawFlags)48);
					goto IL_0172;
				}
			}
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + new Vector2(cardWidth, imageHeight), ImGui.GetColorU32(Theme.Tinted(0.06f)), Theme.CardRounding, (ImDrawFlags)48);
			goto IL_0172;
			IL_0172:
			((ImDrawListPtr)(ref drawList)).PushClipRect(pos, pos + size, true);
			((ImDrawListPtr)(ref drawList)).AddText(pos + new Vector2(10f * scale, imageHeight + 7f * scale), ImGui.GetColorU32(Theme.Text), ImU8String.op_Implicit(UiHelpers.Truncate(entry.Title, cardWidth - 20f * scale)));
			UiHelpers.DrawGlamourCounts(drawList, plugin.Fonts.Icon, pos + new Vector2(10f * scale, imageHeight + 7f * scale + ImGui.GetTextLineHeight()), cardWidth - 20f * scale, entry.Votes, entry.Voted, entry.Favourites, entry.Favourited);
			((ImDrawListPtr)(ref drawList)).PopClipRect();
			((ImDrawListPtr)(ref drawList)).AddRect(pos, pos + size, ImGui.GetColorU32(hovered ? Theme.Accent : Theme.Border), Theme.CardRounding, (ImDrawFlags)0, (hovered ? 1.8f : 1.2f) * scale);
			if (num)
			{
				this.OpenGlamour?.Invoke(entry.Id);
			}
		}
	}

	private void DrawReportPopup(string profileId)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		if (!ImGui.BeginPopup(ImU8String.op_Implicit("##echoglamprofilereport"), (ImGuiWindowFlags)0))
		{
			return;
		}
		float scale = UiHelpers.Scale;
		Theme.SectionHeader("Report this profile", 1.6f, 260f * scale);
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		string[] reportReasons = State.Settings.ReportReasons;
		bool selected;
		foreach (string reason in reportReasons)
		{
			string id = "##preason" + reason;
			Vector2 size = new Vector2(0f, 22f * scale);
			selected = reportReason == reason;
			if (EchoButton.Draw(id, reason, size, null, null, null, selected))
			{
				reportReason = reason;
			}
		}
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Anything else worth knowing (optional)"));
		ImGui.InputTextMultiline(ImU8String.op_Implicit("##pnote"), ref reportNote, 300, new Vector2(260f * scale, 50f * scale), (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		string label = (reporting ? "Sending..." : "Send");
		Vector2 size2 = new Vector2(0f, 24f * scale);
		selected = !reporting && !string.IsNullOrEmpty(reportReason);
		if (EchoButton.Draw("##psendreport", label, size2, null, null, null, selected: false, selected))
		{
			SendReport(profileId);
		}
		string message = reportDone;
		if (message != null)
		{
			ImGui.Dummy(new Vector2(0f, 4f * scale));
			ImGui.TextColored(ref Theme.Good, ImU8String.op_Implicit(message));
		}
		ImGui.EndPopup();
	}

	private void SendReport(string profileId)
	{
		reporting = true;
		reportDone = null;
		ReportSubmission report = new ReportSubmission
		{
			OwnerKey = State.OwnerKey,
			TargetId = profileId,
			Reason = reportReason,
			Note = reportNote
		};
		Task.Run(async delegate
		{
			try
			{
				await GalleryClient.ReportProfileAsync(report, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				reportDone = "Sent. Thanks - somebody will look at it.";
				reportNote = string.Empty;
				reportReason = string.Empty;
			}
			catch (Exception ex)
			{
				reportDone = ex.Message;
			}
			finally
			{
				reporting = false;
			}
		});
	}

	private void ToggleFollow(string profileId)
	{
		Task.Run(async delegate
		{
			try
			{
				ToggleResult result = await GalleryClient.FollowAsync(profileId, State.OwnerKey, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				ProfileDetail current = viewing;
				if (current != null && current.Id == profileId)
				{
					current.IsFollowing = result.Active;
					current.Followers = result.Count;
				}
			}
			catch (Exception ex)
			{
				viewingError = ex.Message;
			}
		});
	}

	private void SaveProfile()
	{
		saving = true;
		problem = null;
		(string Name, string World) character = GalleryState.Character;
		string characterName = character.Name;
		string characterWorld = character.World;
		ProfileSubmission submission = new ProfileSubmission
		{
			OwnerKey = State.OwnerKey,
			DisplayName = ((!string.IsNullOrEmpty(characterName)) ? characterName : (State.MyProfile?.DisplayName ?? string.Empty)),
			Bio = draftBio,
			HomeWorld = ((!string.IsNullOrEmpty(characterName)) ? characterWorld : (State.MyProfile?.HomeWorld ?? string.Empty))
		};
		Task.Run(async delegate
		{
			try
			{
				ProfileDetail updated = await GalleryClient.UpdateProfileAsync(submission, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				State.Adopt(updated);
				State.RefreshProfile(force: true);
				editing = false;
			}
			catch (Exception ex)
			{
				problem = ex.Message;
			}
			finally
			{
				saving = false;
			}
		});
	}

	private void PickPicture(bool avatar)
	{
		problem = null;
		string start = (Screenshots.DirectoryExists ? Screenshots.Directory : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));
		plugin.FileDialogs.OpenFileDialog(avatar ? "Pick an avatar" : "Pick a banner", "Images{.png,.jpg,.jpeg,.bmp,.webp}", (Action<bool, List<string>>)delegate(bool chosen, List<string> paths)
		{
			if (chosen && paths.Count != 0)
			{
				cropper.OpenAsync(paths[0], avatar ? 320 : 1280, avatar ? 320 : 280, avatar ? "Frame your avatar" : "Frame your banner", delegate(byte[] jpeg)
				{
					UploadPicture(avatar, jpeg);
				});
			}
		}, 1, start, false);
	}

	private void UploadPicture(bool avatar, byte[]? jpeg)
	{
		problem = null;
		Task.Run(async delegate
		{
			try
			{
				ProfileDetail updated = await GalleryClient.SetPictureAsync(avatar, jpeg, State.OwnerKey, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				State.Adopt(updated);
				State.RefreshProfile(force: true);
			}
			catch (Exception ex)
			{
				problem = ex.Message;
			}
		});
	}

	private void ClearPicture(bool avatar)
	{
		UploadPicture(avatar, null);
	}

	private void DrawNotice(FontAwesomeIcon icon, string heading, string body)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		Vector2 available = ImGui.GetContentRegionAvail();
		ImGui.Dummy(new Vector2(0f, MathF.Max(20f * scale, available.Y * 0.25f - 40f * scale)));
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float centreX = ImGui.GetCursorScreenPos().X + available.X / 2f;
		using (plugin.Fonts.Icon.PushSafe())
		{
			string glyph = FontAwesomeExtensions.ToIconString(icon);
			ImFontPtr font = ImGui.GetFont();
			float glyphSize = 30f * scale;
			((ImDrawListPtr)(ref drawList)).AddText(font, glyphSize, new Vector2(centreX - (ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f) * (glyphSize / ImGui.GetFontSize())).X / 2f, ImGui.GetCursorScreenPos().Y), ImGui.GetColorU32(Theme.AccentSoft), ImU8String.op_Implicit(glyph), 0f);
		}
		ImGui.Dummy(new Vector2(0f, 40f * scale));
		Centred(heading, Theme.Text);
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		Centred(body, Theme.TextDim);
	}

	private static (Vector2 Min, Vector2 Max) Cover(int sourceWidth, int sourceHeight, float width, float height)
	{
		float wanted = width / height;
		float actual = (float)sourceWidth / (float)sourceHeight;
		Vector2 uv0 = Vector2.Zero;
		Vector2 uv1 = Vector2.One;
		if (actual > wanted)
		{
			float keep = wanted / actual;
			uv0.X = (1f - keep) / 2f;
			uv1.X = uv0.X + keep;
		}
		else if (actual < wanted)
		{
			float keep2 = actual / wanted;
			uv0.Y = (1f - keep2) / 2f;
			uv1.Y = uv0.Y + keep2;
		}
		return (Min: uv0, Max: uv1);
	}

	private static void Centred(string text, Vector4 colour)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		float width = ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f).X;
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, (ImGui.GetContentRegionAvail().X - width) / 2f));
		ImGui.TextColored(ref colour, ImU8String.op_Implicit(text));
	}
}
