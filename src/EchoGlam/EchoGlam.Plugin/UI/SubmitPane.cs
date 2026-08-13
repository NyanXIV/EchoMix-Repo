using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Game;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Plugin.Services;
using EchoGlam.Game;
using EchoGlam.Shared;
using EchoGlam.UI.Controls;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoGlam.UI;

public sealed class SubmitPane : IDisposable
{
	private sealed class Attachment : IDisposable
	{
		public byte[] Jpeg = Array.Empty<byte>();

		public IDalamudTextureWrap? Preview;

		public void Dispose()
		{
			((IDisposable)Preview)?.Dispose();
		}
	}

	private readonly Plugin plugin;

	private readonly ImageCropDialog cropper = new ImageCropDialog();

	private readonly Screenshots screenshots;

	private readonly List<Attachment> attachments = new List<Attachment>();

	private string title = string.Empty;

	private string description = string.Empty;

	private readonly HashSet<string> chosenTags = new HashSet<string>();

	private uint jobId;

	private bool includeAppearance;

	private string? editingId;

	private Dictionary<GlamSlot, GlamEntry> look = new Dictionary<GlamSlot, GlamEntry>();

	private CustomizeSet? appearance;

	private bool capturing;

	private bool publishing;

	private bool pickingFile;

	private string? problem;

	private string? done;

	private List<string> recentFiles = new List<string>();

	private readonly Dictionary<string, IDalamudTextureWrap?> recentThumbnails = new Dictionary<string, IDalamudTextureWrap>();

	private bool recentLoaded;

	private const string JobPopupId = "##echoglamsubmitjobs";

	private const string RulesPopupId = "##echoglamrules";

	public bool IsOpen { get; private set; }

	private GalleryState State => plugin.Gallery;

	public event Action<string>? Published;

	public event Action<string>? Removed;

	public SubmitPane(Plugin plugin, Screenshots screenshots)
	{
		this.plugin = plugin;
		this.screenshots = screenshots;
	}

	public void Dispose()
	{
		foreach (Attachment attachment in attachments)
		{
			attachment.Dispose();
		}
		foreach (IDalamudTextureWrap value in recentThumbnails.Values)
		{
			((IDisposable)value)?.Dispose();
		}
		attachments.Clear();
		recentThumbnails.Clear();
	}

	public void OpenForCurrentLook()
	{
		Reset();
		look = new Dictionary<GlamSlot, GlamEntry>(plugin.Wardrobe.Current);
		appearance = plugin.Wardrobe.CurrentAppearance;
		problem = ((look.Count == 0) ? "There's nothing in your wardrobe slots yet. Put a look together in the Dressing Room first." : null);
		IsOpen = true;
	}

	public void OpenForEdit(GlamourDetail entry)
	{
		Reset();
		editingId = entry.Id;
		title = entry.Title;
		description = entry.Description;
		jobId = entry.JobId;
		string[] tags = entry.Tags;
		foreach (string tag in tags)
		{
			chosenTags.Add(tag);
		}
		look = entry.Slots.Where(delegate(GlamourSlotDto s)
		{
			int slot = s.Slot;
			return slot >= 0 && slot <= 11;
		}).ToDictionary((GlamourSlotDto s) => (GlamSlot)s.Slot, (GlamourSlotDto s) => new GlamEntry(s.ItemId, s.Stain0, s.Stain1));
		appearance = ((entry.Appearance == null) ? null : CustomizeSet.FromBase64(entry.Appearance));
		includeAppearance = appearance != null;
		IsOpen = true;
	}

	public void Close()
	{
		IsOpen = false;
		Reset();
	}

	private void Reset()
	{
		foreach (Attachment attachment in attachments)
		{
			attachment.Dispose();
		}
		attachments.Clear();
		title = string.Empty;
		description = string.Empty;
		chosenTags.Clear();
		jobId = 0u;
		includeAppearance = false;
		editingId = null;
		appearance = null;
		look = new Dictionary<GlamSlot, GlamEntry>();
		problem = null;
		done = null;
		capturing = false;
		publishing = false;
	}

	public void Draw()
	{
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		State.EnsureSettings();
		cropper.Draw();
		DrawHeader();
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		if (!ImGui.BeginChild(ImU8String.op_Implicit("##submitscroll"), ImGui.GetContentRegionAvail(), false, (ImGuiWindowFlags)0))
		{
			ImGui.EndChild();
			return;
		}
		float width = ImGui.GetContentRegionAvail().X;
		DrawScreenshots(width);
		ImGui.Dummy(new Vector2(0f, 14f * scale));
		DrawDetails(width);
		ImGui.Dummy(new Vector2(0f, 14f * scale));
		DrawLookSummary(width);
		ImGui.Dummy(new Vector2(0f, 14f * scale));
		DrawPublish(width);
		ImGui.EndChild();
	}

	private void DrawHeader()
	{
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		Vector2 size = new Vector2(0f, 26f * scale);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)61523;
		if (EchoButton.Draw("##submitback", "Back", size, null, icon, icon2))
		{
			Close();
		}
		ImGui.SameLine(0f, 10f * scale);
		ImGui.AlignTextToFramePadding();
		using (plugin.Fonts.Header.PushSafe())
		{
			ImGui.TextUnformatted(ImU8String.op_Implicit((editingId == null) ? "Publish Outfit" : "Edit Outfit"));
		}
	}

	private void DrawScreenshots(float width)
	{
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_028d: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		int maximum = Math.Max(1, State.Settings.MaximumImages);
		Theme.SectionHeader("Screenshots", 1.6f, width);
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit((editingId == null) ? $"At least one, up to {maximum}. The first is the one the grid shows." : "Leave these empty to keep the screenshots this glamour already has."));
		ImGui.PopTextWrapPos();
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		float height = 26f * scale;
		bool full = attachments.Count >= maximum;
		string label = (capturing ? "Taking..." : "Take Screenshot");
		Vector2 size = new Vector2(0f, height);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)61488;
		bool enabled = !capturing && !full;
		string tooltip = (full ? "That's as many as one glamour can carry." : "Hides EchoGlam, captures the game window, then brings you back here.");
		if (EchoButton.Draw("##capture", label, size, null, icon, icon2, selected: false, enabled, tooltip))
		{
			Capture();
		}
		ImGui.SameLine(0f, 6f * scale);
		string label2 = (pickingFile ? "Hide Recent" : "Use Recent");
		Vector2 size2 = new Vector2(0f, height);
		icon = plugin.Fonts.Icon;
		icon2 = (FontAwesomeIcon)62210;
		enabled = pickingFile;
		bool enabled2 = !full;
		if (EchoButton.Draw("##pickshot", label2, size2, null, icon, icon2, enabled, enabled2, "Anything already in your screenshots folder - a GPose shot, for instance."))
		{
			pickingFile = !pickingFile;
			if (pickingFile)
			{
				LoadRecent();
			}
		}
		ImGui.SameLine(0f, 6f * scale);
		Vector2 size3 = new Vector2(0f, height);
		icon = plugin.Fonts.Icon;
		icon2 = (FontAwesomeIcon)61564;
		enabled2 = !full;
		if (EchoButton.Draw("##browseshot", "Browse", size3, null, icon, icon2, selected: false, enabled2, "Pick any image on your machine."))
		{
			Browse();
		}
		if (capturing)
		{
			ImGui.SameLine(0f, 10f * scale);
			ImGui.AlignTextToFramePadding();
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Say cheese."));
		}
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		if (pickingFile)
		{
			DrawRecentStrip(width);
		}
		DrawAttachments(width);
	}

	private void DrawRecentStrip(float width)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		if (!Screenshots.DirectoryExists)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("No screenshots folder found. Take one with the button above."));
			return;
		}
		if (recentFiles.Count == 0)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(recentLoaded ? "No screenshots yet." : "Reading your screenshots..."));
			return;
		}
		float thumbWidth = 120f * scale;
		float thumbHeight = thumbWidth * 9f / 16f;
		float gap = 6f * scale;
		int perRow = Math.Max(1, (int)((width + gap) / (thumbWidth + gap)));
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		ImU8String val = default(ImU8String);
		for (int i = 0; i < recentFiles.Count; i++)
		{
			if (i % perRow != 0)
			{
				ImGui.SameLine(0f, gap);
			}
			string path = recentFiles[i];
			Vector2 pos = ImGui.GetCursorScreenPos();
			((ImU8String)(ref val))._002Ector(8, 1);
			((ImU8String)(ref val)).AppendLiteral("##recent");
			((ImU8String)(ref val)).AppendFormatted<int>(i);
			if (ImGui.InvisibleButton(val, new Vector2(thumbWidth, thumbHeight), (ImGuiButtonFlags)1))
			{
				BeginCrop(path);
			}
			bool hovered = ImGui.IsItemHovered();
			if (hovered)
			{
				UiHelpers.WrappedTooltip(Path.GetFileName(path));
			}
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + new Vector2(thumbWidth, thumbHeight), ImGui.GetColorU32(Theme.Tinted(0.05f)), 4f * scale);
			if (recentThumbnails.TryGetValue(path, out IDalamudTextureWrap texture) && texture != null)
			{
				((ImDrawListPtr)(ref drawList)).AddImageRounded(texture.Handle, pos, pos + new Vector2(thumbWidth, thumbHeight), Vector2.Zero, Vector2.One, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, hovered ? 1f : 0.85f)), 4f * scale);
			}
			((ImDrawListPtr)(ref drawList)).AddRect(pos, pos + new Vector2(thumbWidth, thumbHeight), ImGui.GetColorU32(hovered ? Theme.Accent : Theme.Border), 4f * scale, (ImDrawFlags)0, 1.2f * scale);
		}
		ImGui.Dummy(new Vector2(0f, 10f * scale));
	}

	private void DrawAttachments(float width)
	{
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		if (attachments.Count == 0)
		{
			Vector4 vector = ((editingId == null) ? Theme.Warning : Theme.TextDim);
			ImGui.TextColored(ref vector, ImU8String.op_Implicit((editingId == null) ? "No screenshot attached yet." : "Keeping the existing screenshots."));
			return;
		}
		float thumbWidth = 150f * scale;
		float thumbHeight = ImageProcessor.HeightFor(thumbWidth);
		float gap = 8f * scale;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		for (int i = 0; i < attachments.Count; i++)
		{
			if (i > 0)
			{
				ImGui.SameLine(0f, gap);
			}
			Vector2 pos = ImGui.GetCursorScreenPos();
			ImGui.Dummy(new Vector2(thumbWidth, thumbHeight));
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + new Vector2(thumbWidth, thumbHeight), ImGui.GetColorU32(Theme.Tinted(0.05f)), 4f * scale);
			IDalamudTextureWrap preview = attachments[i].Preview;
			if (preview != null)
			{
				((ImDrawListPtr)(ref drawList)).AddImageRounded(preview.Handle, pos, pos + new Vector2(thumbWidth, thumbHeight), Vector2.Zero, Vector2.One, ImGui.GetColorU32(Vector4.One), 4f * scale);
			}
			((ImDrawListPtr)(ref drawList)).AddRect(pos, pos + new Vector2(thumbWidth, thumbHeight), ImGui.GetColorU32(Theme.Border), 4f * scale, (ImDrawFlags)0, 1.2f * scale);
			if (i == 0)
			{
				((ImDrawListPtr)(ref drawList)).AddText(pos + new Vector2(6f * scale, 5f * scale), ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.85f)), ImU8String.op_Implicit("Cover"));
			}
			float removeSize = 20f * scale;
			Vector2 cursor = ImGui.GetCursorScreenPos();
			ImGui.SetCursorScreenPos(new Vector2(pos.X + thumbWidth - removeSize - 4f * scale, pos.Y + 4f * scale));
			if (EchoButton.BareIcon($"##dropshot{i}", plugin.Fonts.Icon, (FontAwesomeIcon)61453, removeSize, "Remove this screenshot.", selected: false, Theme.Bad))
			{
				attachments[i].Dispose();
				attachments.RemoveAt(i);
				ImGui.SetCursorScreenPos(cursor);
				break;
			}
			ImGui.SetCursorScreenPos(cursor);
		}
	}

	private void Capture()
	{
		capturing = true;
		problem = null;
		Task.Run(async delegate
		{
			_ = 1;
			try
			{
				var (path, failure) = await screenshots.CaptureAsync().ConfigureAwait(continueOnCapturedContext: false);
				if (path == null)
				{
					problem = failure + " You can still use Browse or Use Recent.";
				}
				else
				{
					await Plugin.Framework.RunOnTick((Action)delegate
					{
						BeginCrop(path);
					}, default(TimeSpan), 0, default(CancellationToken)).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception ex)
			{
				problem = "Couldn't take that screenshot: " + ex.Message;
			}
			finally
			{
				capturing = false;
			}
		});
	}

	private void Browse()
	{
		string start = (Screenshots.DirectoryExists ? Screenshots.Directory : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));
		plugin.FileDialogs.OpenFileDialog("Pick a screenshot", "Images{.png,.jpg,.jpeg,.bmp,.webp}", (Action<bool, List<string>>)delegate(bool chosen, List<string> paths)
		{
			if (chosen && paths.Count > 0)
			{
				BeginCrop(paths[0]);
			}
		}, 1, start, false);
	}

	private void BeginCrop(string path)
	{
		pickingFile = false;
		cropper.OpenAsync(path, 1200, 1600, "Frame your glamour", delegate(byte[] jpeg)
		{
			Plugin.Framework.RunOnTick((Action)delegate
			{
				Attach(jpeg);
			}, default(TimeSpan), 0, default(CancellationToken));
		});
	}

	private void Attach(byte[] jpeg)
	{
		Attachment attachment = new Attachment
		{
			Jpeg = jpeg
		};
		attachments.Add(attachment);
		Task.Run(async delegate
		{
			try
			{
				Attachment attachment2 = attachment;
				attachment2.Preview = await Plugin.TextureProvider.CreateFromImageAsync((ReadOnlyMemory<byte>)jpeg, "EchoGlam submission", default(CancellationToken)).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex)
			{
				Plugin.Log.Warning("[EchoGlam] Couldn't preview an attachment: " + ex.Message, Array.Empty<object>());
			}
		});
	}

	private void LoadRecent()
	{
		recentLoaded = false;
		Task.Run(async delegate
		{
			List<string> files = (recentFiles = Screenshots.Recent(12));
			recentLoaded = true;
			foreach (string path in files)
			{
				if (!recentThumbnails.ContainsKey(path))
				{
					try
					{
						byte[] bytes = await File.ReadAllBytesAsync(path).ConfigureAwait(continueOnCapturedContext: false);
						Dictionary<string, IDalamudTextureWrap?> dictionary = recentThumbnails;
						string key = path;
						dictionary[key] = await Plugin.TextureProvider.CreateFromImageAsync((ReadOnlyMemory<byte>)bytes, "EchoGlam recent", default(CancellationToken)).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception)
					{
						recentThumbnails[path] = null;
					}
				}
			}
		});
	}

	private void DrawDetails(float width)
	{
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_0343: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f9: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		GallerySettings settings = State.Settings;
		Theme.SectionHeader("About it", 1.6f, width);
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		int titleLimit = settings.MaximumTitle;
		int descriptionLimit = settings.MaximumDescription;
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(10, 2);
		((ImU8String)(ref val)).AppendLiteral("Title  (");
		((ImU8String)(ref val)).AppendFormatted<int>(title.Length);
		((ImU8String)(ref val)).AppendLiteral("/");
		((ImU8String)(ref val)).AppendFormatted<int>(settings.MaximumTitle);
		((ImU8String)(ref val)).AppendLiteral(")");
		ImGui.TextColored(ref Theme.TextDim, val);
		ImGui.SetNextItemWidth(width);
		ImGui.InputTextWithHint(ImU8String.op_Implicit("##submittitle"), ImU8String.op_Implicit("Name this look..."), ref title, titleLimit, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		ImU8String val2 = default(ImU8String);
		((ImU8String)(ref val2))._002Ector(16, 2);
		((ImU8String)(ref val2)).AppendLiteral("Description  (");
		((ImU8String)(ref val2)).AppendFormatted<int>(description.Length);
		((ImU8String)(ref val2)).AppendLiteral("/");
		((ImU8String)(ref val2)).AppendFormatted<int>(settings.MaximumDescription);
		((ImU8String)(ref val2)).AppendLiteral(")");
		ImGui.TextColored(ref Theme.TextDim, val2);
		ImGui.InputTextMultiline(ImU8String.op_Implicit("##submitdescription"), ref description, descriptionLimit, new Vector2(width, 70f * scale), (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		ImGui.Dummy(new Vector2(0f, 10f * scale));
		ImU8String val3 = default(ImU8String);
		((ImU8String)(ref val3))._002Ector(9, 2);
		((ImU8String)(ref val3)).AppendLiteral("Tags  (");
		((ImU8String)(ref val3)).AppendFormatted<int>(chosenTags.Count);
		((ImU8String)(ref val3)).AppendLiteral("/");
		((ImU8String)(ref val3)).AppendFormatted<int>(settings.MaximumPerGlamour);
		((ImU8String)(ref val3)).AppendLiteral(")");
		ImGui.TextColored(ref Theme.TextDim, val3);
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		float x = 0f;
		float height = 22f * scale;
		string[] tags = settings.Tags;
		bool enabled;
		foreach (string tag in tags)
		{
			float tagWidth = EchoButton.ContentSize(tag).X;
			if (x > 0f && x + tagWidth <= width)
			{
				ImGui.SameLine(0f, 5f * scale);
			}
			else if (x > 0f)
			{
				x = 0f;
			}
			bool chosen = chosenTags.Contains(tag);
			string id = "##submittag" + tag;
			Vector2 size = new Vector2(0f, height);
			bool selected = chosen;
			enabled = chosen || chosenTags.Count < settings.MaximumPerGlamour;
			if (EchoButton.Draw(id, tag, size, null, null, null, selected, enabled) && !chosenTags.Remove(tag))
			{
				chosenTags.Add(tag);
			}
			x += tagWidth + 5f * scale;
		}
		ImGui.Dummy(new Vector2(0f, 10f * scale));
		JobInfo? job = ((jobId == 0) ? ((JobInfo?)null) : JobList.Find(jobId));
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Built around"));
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		string label = ((!job.HasValue) ? "All Jobs" : job.GetValueOrDefault().Name);
		Vector2 size2 = new Vector2(0f, 24f * scale);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)61616;
		enabled = jobId != 0;
		string tooltip = ((jobId != 0) ? "Right-click to clear it." : "Optional. It is what the job filter finds.");
		if (EchoButton.Draw("##submitjob", label, size2, null, icon, icon2, enabled, enabled: true, tooltip))
		{
			ImGui.OpenPopup(ImU8String.op_Implicit("##echoglamsubmitjobs"), (ImGuiPopupFlags)0);
		}
		if (EchoButton.RightClicked())
		{
			jobId = 0u;
		}
		DrawJobPopup();
	}

	private void DrawJobPopup()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		if (!ImGui.BeginPopup(ImU8String.op_Implicit("##echoglamsubmitjobs"), (ImGuiWindowFlags)0))
		{
			return;
		}
		float scale = UiHelpers.Scale;
		float size = 34f * scale;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 size2 = new Vector2(0f, 24f * scale);
		bool selected = jobId == 0;
		if (EchoButton.Draw("##nojob", "All Jobs", size2, null, null, null, selected))
		{
			jobId = 0u;
			ImGui.CloseCurrentPopup();
		}
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		int index = 0;
		JobInfo[] all = JobList.All;
		ImU8String val = default(ImU8String);
		for (int i = 0; i < all.Length; i++)
		{
			JobInfo job = all[i];
			if (index > 0 && index % 9 != 0)
			{
				ImGui.SameLine(0f, 4f * scale);
			}
			Vector2 pos = ImGui.GetCursorScreenPos();
			bool selected2 = jobId == job.Id;
			((ImU8String)(ref val))._002Ector(11, 1);
			((ImU8String)(ref val)).AppendLiteral("##submitjob");
			((ImU8String)(ref val)).AppendFormatted<uint>(job.Id);
			if (ImGui.InvisibleButton(val, new Vector2(size, size), (ImGuiButtonFlags)1))
			{
				jobId = ((!selected2) ? job.Id : 0u);
				ImGui.CloseCurrentPopup();
			}
			bool hovered = ImGui.IsItemHovered();
			if (hovered)
			{
				ImGui.SetTooltip(ImU8String.op_Implicit(job.Name));
			}
			ITextureProvider textureProvider = Plugin.TextureProvider;
			GameIconLookup val2 = new GameIconLookup(job.IconId, false, true, (ClientLanguage?)null);
			IDalamudTextureWrap texture = textureProvider.GetFromGameIcon(ref val2).GetWrapOrDefault((IDalamudTextureWrap)null);
			if (texture != null)
			{
				((ImDrawListPtr)(ref drawList)).AddImage(texture.Handle, pos, pos + new Vector2(size, size), Vector2.Zero, Vector2.One, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, (selected2 || hovered) ? 1f : 0.72f)));
			}
			if (selected2)
			{
				((ImDrawListPtr)(ref drawList)).AddRect(pos, pos + new Vector2(size, size), ImGui.GetColorU32(Theme.Accent), 4f * scale, (ImDrawFlags)0, 2f * scale);
			}
			index++;
		}
		ImGui.EndPopup();
	}

	private void DrawLookSummary(float width)
	{
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		Theme.SectionHeader("What gets published", 1.6f, width);
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		if (!plugin.Items.Ready)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Reading the item list..."));
			return;
		}
		if (look.Count == 0)
		{
			ImGui.TextColored(ref Theme.Warning, ImU8String.op_Implicit("Nothing. Put a look together in the Dressing Room first."));
			return;
		}
		List<string> names = (from slot in GlamSlots.All.Where(look.ContainsKey)
			select (look[slot].ItemId != 0) ? (slot.Label() + ": " + plugin.Items.Resolve(look[slot].ItemId).Name) : (slot.Label() + ": nothing shown")).ToList();
		ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(string.Join("   ·   ", names)));
		ImGui.PopTextWrapPos();
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
		byte race = (byte)((localPlayer != null) ? ((ICharacter)localPlayer).Customize[0] : 0);
		byte tribe = (byte)((localPlayer != null) ? ((ICharacter)localPlayer).Customize[4] : 0);
		byte sex = (byte)((localPlayer != null) ? ((ICharacter)localPlayer).Customize[1] : 0);
		ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
		DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(78, 2);
		defaultInterpolatedStringHandler.AppendLiteral("Published as ");
		object obj = plugin.Gallery.MyProfile?.DisplayName;
		if (obj == null)
		{
			IPlayerCharacter localPlayer2 = Plugin.ObjectTable.LocalPlayer;
			obj = ((localPlayer2 != null) ? ((IGameObject)localPlayer2).Name.TextValue : null) ?? "you";
		}
		defaultInterpolatedStringHandler.AppendFormatted((string?)obj);
		defaultInterpolatedStringHandler.AppendLiteral(", ");
		defaultInterpolatedStringHandler.AppendLiteral("recorded as ");
		defaultInterpolatedStringHandler.AppendFormatted(RaceNames.Describe(race, tribe, sex));
		defaultInterpolatedStringHandler.AppendLiteral(" - a glamour reads differently on different races, ");
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(defaultInterpolatedStringHandler.ToStringAndClear() + "so the board lets people filter by it."));
		ImGui.PopTextWrapPos();
		if (appearance != null)
		{
			ImGui.Dummy(new Vector2(0f, 8f * scale));
			EchoToggle.Draw("##includeappearance", "Include my appearance", ref includeAppearance, "Your race, face, hair and colours travel with the outfit. Off by default - someone wearing your glamour does not usually mean wearing your face.");
		}
	}

	private void DrawPublish(float width)
	{
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b9: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		GallerySettings settings = State.Settings;
		bool missingImage = editingId == null && attachments.Count == 0;
		bool missingTitle = string.IsNullOrWhiteSpace(title);
		bool missingLook = look.Count == 0;
		bool blocked = missingImage || missingTitle || missingLook || publishing || !State.CanPublish;
		if (!State.CanPublish)
		{
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
			ImGui.TextColored(ref Theme.Warning, ImU8String.op_Implicit("The gallery isn't accepting submissions yet."));
			ImGui.PopTextWrapPos();
			ImGui.Dummy(new Vector2(0f, 6f * scale));
		}
		string label = (publishing ? "Publishing..." : ((editingId == null) ? "Publish" : "Save changes"));
		Vector2 size = new Vector2(0f, 28f * scale);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)62338;
		bool enabled = !blocked;
		string tooltip = (missingTitle ? "Give it a title first." : (missingImage ? "Attach at least one screenshot." : (missingLook ? "There is no look to publish." : "Everyone browsing the gallery will see this.")));
		if (EchoButton.Draw("##publish", label, size, null, icon, icon2, selected: false, enabled, tooltip))
		{
			ImGui.OpenPopup(ImU8String.op_Implicit("##echoglamrules"), (ImGuiPopupFlags)0);
		}
		DrawRulesPopup();
		if (editingId != null)
		{
			ImGui.SameLine(0f, 6f * scale);
			Vector2 size2 = new Vector2(0f, 28f * scale);
			Vector4? accentOverride = Theme.Bad;
			enabled = !publishing;
			if (EchoButton.Draw("##unpublish", "Remove from the gallery", size2, accentOverride, null, null, selected: false, enabled, "Takes it off the board for good. Your local outfit is untouched."))
			{
				Unpublish();
			}
		}
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		string message = problem;
		if (message != null)
		{
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
			ImGui.TextColored(ref Theme.Bad, ImU8String.op_Implicit(message));
			ImGui.PopTextWrapPos();
		}
		string success = done;
		if (success != null)
		{
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
			ImGui.TextColored(ref Theme.Good, ImU8String.op_Implicit(success));
			ImGui.PopTextWrapPos();
		}
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
		ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit((settings.MaximumPerOwner > 0) ? ($"You can have {settings.MaximumPerOwner} glamours published at once. Anything published here " + "is public, and can be reported by anyone who sees it.") : "Anything published here is public, and can be reported by anyone who sees it."));
		ImGui.PopTextWrapPos();
	}

	private void DrawRulesPopup()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float content = 400f * scale;
		ImGui.SetNextWindowPos(ImGui.GetCenter(ImGui.GetMainViewport()), (ImGuiCond)8, new Vector2(0.5f, 0.5f));
		ImGui.PushStyleVar((ImGuiStyleVar)1, new Vector2(24f, 21f) * scale);
		ImGui.PushStyleVar((ImGuiStyleVar)2, 10f * scale);
		ImGui.PushStyleVar((ImGuiStyleVar)3, 1.5f * scale);
		ImGui.PushStyleColor((ImGuiCol)5, new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.7f));
		bool num = ImGui.BeginPopupModal(ImU8String.op_Implicit("##echoglamrules"), (ImGuiWindowFlags)69);
		ImGui.PopStyleColor();
		ImGui.PopStyleVar(3);
		if (num)
		{
			ImGui.Dummy(new Vector2(content, 0f));
			using (plugin.Fonts.Header.PushSafe())
			{
				ImGui.TextUnformatted(ImU8String.op_Implicit("Before You Publish"));
			}
			ImGui.Dummy(new Vector2(0f, 14f * scale));
			Divider(content);
			ImGui.Dummy(new Vector2(0f, 14f * scale));
			Rule(content, Theme.Accent, "No modded clothing or bodies.", "Modded hair and eyes are fine.");
			Rule(content, Theme.Accent, "Nothing NSFW.", "Reported means removed.");
			Rule(content, Theme.Warning, $"{State.Settings.BanThreshold} takedowns and you are done.", "Your published glamours stay. You cannot add more.");
			ImGui.Dummy(new Vector2(0f, 4f * scale));
			Divider(content);
			ImGui.Dummy(new Vector2(0f, 14f * scale));
			DrawRuleButtons(content);
			ImGui.EndPopup();
		}
	}

	private void DrawRuleButtons(float content)
	{
		float scale = UiHelpers.Scale;
		float height = 30f * scale;
		float gap = 8f * scale;
		float publishWidth = EchoButton.ContentSize("Publish it", plugin.Fonts.Icon, (FontAwesomeIcon)61452).X;
		float cancelWidth = EchoButton.ContentSize("Not yet").X;
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, content - publishWidth - cancelWidth - gap));
		if (EchoButton.Draw("##rulesno", "Not yet", new Vector2(0f, height), null, null, null, selected: false, enabled: true, "Back to the form. Nothing is sent."))
		{
			ImGui.CloseCurrentPopup();
		}
		ImGui.SameLine(0f, gap);
		Vector2 size = new Vector2(0f, height);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)61452;
		if (EchoButton.Draw("##rulesyes", "Publish it", size, null, icon, icon2))
		{
			ImGui.CloseCurrentPopup();
			Publish();
		}
	}

	private static void Divider(float width)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		uint edge = ImGui.GetColorU32(new Vector4(Theme.Border.X, Theme.Border.Y, Theme.Border.Z, 0f));
		uint middle = ImGui.GetColorU32(new Vector4(Theme.Border.X, Theme.Border.Y, Theme.Border.Z, 0.9f));
		((ImDrawListPtr)(ref drawList)).AddRectFilledMultiColor(origin, new Vector2(origin.X + width / 2f, origin.Y + 1f * scale), edge, middle, middle, edge);
		((ImDrawListPtr)(ref drawList)).AddRectFilledMultiColor(new Vector2(origin.X + width / 2f, origin.Y), new Vector2(origin.X + width, origin.Y + 1f * scale), middle, edge, edge, middle);
		ImGui.Dummy(new Vector2(width, 1f * scale));
	}

	private static void Rule(float content, Vector4 colour, string rule, string detail)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float indent = 20f * scale;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		float cursorPosX = ImGui.GetCursorPosX();
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(new Vector2(origin.X + 4f * scale, origin.Y + ImGui.GetTextLineHeight() / 2f), 3.5f * scale, ImGui.GetColorU32(colour));
		ImGui.SetCursorPosX(cursorPosX + indent);
		ImGui.PushTextWrapPos(cursorPosX + content);
		ImGui.TextColored(ref Theme.Text, ImU8String.op_Implicit(rule));
		ImGui.SetCursorPosX(cursorPosX + indent);
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(detail));
		ImGui.PopTextWrapPos();
		ImGui.Dummy(new Vector2(0f, 12f * scale));
	}

	private GlamourSubmission Compose()
	{
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		IPlayerCharacter player = Plugin.ObjectTable.LocalPlayer;
		GlamourSubmission obj = new GlamourSubmission
		{
			Id = (editingId ?? string.Empty),
			OwnerKey = State.OwnerKey,
			Title = title.Trim(),
			Description = description.Trim()
		};
		IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
		obj.AuthorName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? string.Empty;
		IPlayerCharacter localPlayer2 = Plugin.ObjectTable.LocalPlayer;
		object obj2;
		if (localPlayer2 == null)
		{
			obj2 = null;
		}
		else
		{
			World value = localPlayer2.HomeWorld.Value;
			ReadOnlySeString name = ((World)(ref value)).Name;
			obj2 = ((ReadOnlySeString)(ref name)).ExtractText();
		}
		if (obj2 == null)
		{
			obj2 = string.Empty;
		}
		obj.AuthorWorld = (string)obj2;
		obj.JobId = jobId;
		obj.Race = (byte)((player != null) ? ((ICharacter)player).Customize[0] : 0);
		obj.Tribe = (byte)((player != null) ? ((ICharacter)player).Customize[4] : 0);
		obj.Sex = (byte)((player != null) ? ((ICharacter)player).Customize[1] : 0);
		obj.Tags = chosenTags.ToArray();
		obj.Slots = look.Select((KeyValuePair<GlamSlot, GlamEntry> kv) => new GlamourSlotDto
		{
			Slot = (int)kv.Key,
			ItemId = kv.Value.ItemId,
			Stain0 = kv.Value.Stain0,
			Stain1 = kv.Value.Stain1
		}).ToList();
		obj.Appearance = ((!includeAppearance) ? null : appearance?.ToBase64());
		return obj;
	}

	private void Publish()
	{
		publishing = true;
		problem = null;
		done = null;
		GlamourSubmission submission = Compose();
		List<byte[]> images = attachments.Select((Attachment a) => a.Jpeg).ToList();
		Task.Run(async delegate
		{
			try
			{
				GlamourSubmitResult result = await GalleryClient.SubmitAsync(submission, images, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Accepted)
				{
					problem = result.Reason;
				}
				else
				{
					done = ((editingId == null) ? "Published. It's on the board now." : "Saved.");
					this.Published?.Invoke(result.Id);
					State.RefreshProfile(force: true);
				}
			}
			catch (Exception ex)
			{
				problem = ex.Message;
			}
			finally
			{
				publishing = false;
			}
		});
	}

	private void Unpublish()
	{
		string id = editingId;
		if (id == null)
		{
			return;
		}
		publishing = true;
		problem = null;
		Task.Run(async delegate
		{
			try
			{
				if (await GalleryClient.DeleteAsync(id, State.OwnerKey, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false))
				{
					done = "Removed from the gallery.";
					this.Removed?.Invoke(id);
					State.RefreshProfile(force: true);
				}
				else
				{
					problem = "That couldn't be removed.";
				}
			}
			catch (Exception ex)
			{
				problem = ex.Message;
			}
			finally
			{
				publishing = false;
			}
		});
	}
}
