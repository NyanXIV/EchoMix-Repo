using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Game;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Plugin.Services;
using EchoGlam.Game;
using EchoGlam.Shared;
using EchoGlam.UI.Controls;

namespace EchoGlam.UI;

public sealed class GalleryTab : IDisposable
{
	private readonly Plugin plugin;

	private readonly GalleryImages images = new GalleryImages();

	private GalleryQuery query = new GalleryQuery();

	private GlamourPage? page;

	private bool loading;

	private string? error;

	private CancellationTokenSource? browsing;

	private GlamourDetail? detail;

	private bool detailLoading;

	private string? detailError;

	private int detailImage;

	private string search = string.Empty;

	private string searchSent = string.Empty;

	private double searchIdleSince;

	private const double SearchDebounceSeconds = 0.35;

	private Dictionary<GlamSlot, GlamEntry>? beforeTryOn;

	private CustomizeSet? beforeAppearance;

	private string? tryingOn;

	private string? saveResult;

	private double saveResultAt;

	private const float MinimumCardDesign = 200f;

	private const float CardGapDesign = 12f;

	private const string JobPopupId = "##echoglamgalleryjobs";

	private const string RacePopupId = "##echoglamgalleryraces";

	private const string TagPopupId = "##echoglamgallerytags";

	private bool busySocial;

	private const string ReportPopupId = "##echoglamreport";

	private string reportReason = string.Empty;

	private string reportNote = string.Empty;

	private bool reporting;

	private string? reportDone;

	private Action? returnTo;

	private ItemCatalogue Items => plugin.Items;

	private DyeCatalogue Dyes => plugin.Dyes;

	private Wardrobe Wardrobe => plugin.Wardrobe;

	public GalleryImages Images => images;

	public event Action<string>? OpenProfile;

	public event Action? Publish;

	public event Action<GlamourDetail>? Edit;

	public GalleryTab(Plugin plugin)
	{
		this.plugin = plugin;
	}

	public void Dispose()
	{
		images.Dispose();
	}

	public void Draw()
	{
		images.Tick();
		plugin.EnsureCatalogues();
		plugin.Gallery.EnsureSettings();
		if (page == null && !loading && error == null)
		{
			Refresh();
		}
		if (detail != null || detailLoading || detailError != null)
		{
			DrawDetail();
		}
		else
		{
			DrawBrowse();
		}
	}

	public void Show(string id, Action? back = null)
	{
		Open(id, back);
	}

	public void Reload()
	{
		Refresh();
	}

	private void DrawBrowse()
	{
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		DrawToolbar();
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		Vector2 available = ImGui.GetContentRegionAvail();
		GlamourPage glamourPage = page;
		float pagerHeight = ((glamourPage != null && glamourPage.Total > 0) ? (34f * scale) : 0f);
		if (ImGui.BeginChild(ImU8String.op_Implicit("##gallerygrid"), new Vector2(0f, available.Y - pagerHeight), false, (ImGuiWindowFlags)0))
		{
			string message = error;
			if (message != null)
			{
				DrawNotice((FontAwesomeIcon)58717, "The gallery couldn't be reached", message, "Try again", Refresh);
			}
			else if (page == null)
			{
				DrawNotice((FontAwesomeIcon)61712, "Loading the gallery", "Fetching the newest glamours.", null, null);
			}
			else if (page.Entries.Count == 0)
			{
				DrawEmpty();
			}
			else
			{
				DrawGrid(page.Entries);
			}
		}
		ImGui.EndChild();
		if (pagerHeight > 0f)
		{
			DrawPager();
		}
	}

	private void DrawToolbar()
	{
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		//IL_037b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0460: Unknown result type (might be due to invalid IL or missing references)
		//IL_0530: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float height = 26f * scale;
		string[] all = GlamourSort.All;
		bool selected;
		string tooltip;
		foreach (string sort in all)
		{
			string id = "##sort" + sort;
			string label = SortLabel(sort);
			Vector2 size = new Vector2(0f, height);
			selected = query.Sort == sort;
			tooltip = SortTooltip(sort);
			if (EchoButton.Draw(id, label, size, null, null, null, selected, enabled: true, tooltip))
			{
				query.Sort = sort;
				query.Page = 0;
				Refresh();
			}
			ImGui.SameLine(0f, 6f * scale);
		}
		ImGui.Dummy(new Vector2(0f, 0f));
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		uint? jobId = query.JobId;
		object obj;
		if (jobId.HasValue)
		{
			uint job = jobId.GetValueOrDefault();
			obj = JobList.Find(job)?.Abbreviation ?? "Job";
		}
		else
		{
			obj = "Any job";
		}
		string jobLabel = (string)obj;
		byte? race = query.Race;
		object obj2;
		if (race.HasValue)
		{
			byte race2 = race.GetValueOrDefault();
			if (race2 > 0)
			{
				obj2 = RaceNames.Race(race2, query.Sex.GetValueOrDefault());
				goto IL_0186;
			}
		}
		obj2 = "Any race";
		goto IL_0186;
		IL_0186:
		string raceLabel = (string)obj2;
		string tagLabel = query.Tag ?? "Any tag";
		float filterWidth = EchoButton.ContentSize(jobLabel, plugin.Fonts.Icon, (FontAwesomeIcon)61616).X + EchoButton.ContentSize(raceLabel).X + EchoButton.ContentSize(tagLabel).X + 18f * scale;
		ImGui.SetNextItemWidth(MathF.Max(120f * scale, ImGui.GetContentRegionAvail().X - filterWidth));
		ImGui.InputTextWithHint(ImU8String.op_Implicit("##gallerysearch"), ImU8String.op_Implicit("Search titles, authors and tags..."), ref search, 60, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		if (search != searchSent)
		{
			searchIdleSince = ImGui.GetTime();
			searchSent = search;
		}
		else if (searchIdleSince > 0.0 && ImGui.GetTime() - searchIdleSince > 0.35)
		{
			searchIdleSince = 0.0;
			query.Text = (string.IsNullOrWhiteSpace(search) ? null : search.Trim());
			query.Page = 0;
			Refresh();
		}
		ImGui.SameLine(0f, 6f * scale);
		Vector2 size2 = new Vector2(0f, height);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)61616;
		selected = query.JobId.HasValue;
		tooltip = FilterTooltip("Show only glamours built around one job.", query.JobId.HasValue);
		if (EchoButton.Draw("##galleryjob", jobLabel, size2, null, icon, icon2, selected, enabled: true, tooltip))
		{
			ImGui.OpenPopup(ImU8String.op_Implicit("##echoglamgalleryjobs"), (ImGuiPopupFlags)0);
		}
		if (EchoButton.RightClicked() && query.JobId.HasValue)
		{
			query.JobId = null;
			query.Page = 0;
			Refresh();
		}
		DrawJobPopup();
		ImGui.SameLine(0f, 6f * scale);
		bool raceFiltered = query.Race.HasValue || query.Sex.HasValue;
		Vector2 size3 = new Vector2(0f, height);
		selected = raceFiltered;
		tooltip = FilterTooltip("The same outfit reads very differently on a Lalafell and a Roegadyn.", raceFiltered);
		if (EchoButton.Draw("##galleryrace", raceLabel, size3, null, null, null, selected, enabled: true, tooltip))
		{
			ImGui.OpenPopup(ImU8String.op_Implicit("##echoglamgalleryraces"), (ImGuiPopupFlags)0);
		}
		if (EchoButton.RightClicked() && raceFiltered)
		{
			query.Race = null;
			query.Sex = null;
			query.Page = 0;
			Refresh();
		}
		DrawRacePopup();
		ImGui.SameLine(0f, 6f * scale);
		Vector2 size4 = new Vector2(0f, height);
		selected = query.Tag != null;
		tooltip = FilterTooltip("Show only one kind of look.", query.Tag != null);
		if (EchoButton.Draw("##gallerytag", tagLabel, size4, null, null, null, selected, enabled: true, tooltip))
		{
			ImGui.OpenPopup(ImU8String.op_Implicit("##echoglamgallerytags"), (ImGuiPopupFlags)0);
		}
		if (EchoButton.RightClicked() && query.Tag != null)
		{
			query.Tag = null;
			query.Page = 0;
			Refresh();
		}
		DrawTagPopup();
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		Vector2 size5 = new Vector2(0f, height);
		icon = plugin.Fonts.Icon;
		icon2 = (FontAwesomeIcon)62338;
		selected = plugin.Gallery.CanPublish;
		tooltip = (plugin.Gallery.CanPublish ? "Put the look on your character onto the board." : "The gallery isn't accepting submissions yet.");
		if (EchoButton.Draw("##publishlook", "Publish Outfit", size5, null, icon, icon2, selected: false, selected, tooltip))
		{
			this.Publish?.Invoke();
		}
	}

	private static string FilterTooltip(string what, bool active)
	{
		if (!active)
		{
			return what;
		}
		return what + "\nRight-click to clear it.";
	}

	private static string SortLabel(string sort)
	{
		return sort switch
		{
			"top" => "Top", 
			"newest" => "Newest", 
			"favourites" => "Saved", 
			_ => "Trending", 
		};
	}

	private static string SortTooltip(string sort)
	{
		return sort switch
		{
			"top" => "The highest voted of all time.", 
			"newest" => "Everything, newest first.", 
			"favourites" => "Whatever the most people have saved.", 
			_ => "Recent interest, so something posted today can still reach the top.", 
		};
	}

	private void DrawJobPopup()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		if (!ImGui.BeginPopup(ImU8String.op_Implicit("##echoglamgalleryjobs"), (ImGuiWindowFlags)0))
		{
			return;
		}
		float scale = UiHelpers.Scale;
		float size = 34f * scale;
		Vector2 size2 = new Vector2(0f, 24f * scale);
		bool selected = !query.JobId.HasValue;
		if (EchoButton.Draw("##anyjob", "Any job", size2, null, null, null, selected))
		{
			query.JobId = null;
			query.Page = 0;
			Refresh();
			ImGui.CloseCurrentPopup();
		}
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		int perRow = 9;
		int index = 0;
		JobInfo[] all = JobList.All;
		ImU8String val = default(ImU8String);
		for (int i = 0; i < all.Length; i++)
		{
			JobInfo job = all[i];
			if (index > 0 && index % perRow != 0)
			{
				ImGui.SameLine(0f, 4f * scale);
			}
			Vector2 pos = ImGui.GetCursorScreenPos();
			bool selected2 = query.JobId == job.Id;
			((ImU8String)(ref val))._002Ector(8, 1);
			((ImU8String)(ref val)).AppendLiteral("##galjob");
			((ImU8String)(ref val)).AppendFormatted<uint>(job.Id);
			if (ImGui.InvisibleButton(val, new Vector2(size, size), (ImGuiButtonFlags)1))
			{
				query.JobId = (selected2 ? ((uint?)null) : new uint?(job.Id));
				query.Page = 0;
				Refresh();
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

	private void DrawRacePopup()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		if (!ImGui.BeginPopup(ImU8String.op_Implicit("##echoglamgalleryraces"), (ImGuiWindowFlags)0))
		{
			return;
		}
		float scale = UiHelpers.Scale;
		float height = 24f * scale;
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Gender"));
		ImGui.Dummy(new Vector2(0f, 3f * scale));
		(string, byte?)[] array = new(string, byte?)[3]
		{
			("Any", null),
			("Male", (byte)0),
			("Female", (byte)1)
		};
		bool selected;
		for (int i = 0; i < array.Length; i++)
		{
			(string, byte?) tuple = array[i];
			string label = tuple.Item1;
			byte? value = tuple.Item2;
			string id = "##sex" + label;
			Vector2 size = new Vector2(0f, height);
			selected = query.Sex == value;
			if (EchoButton.Draw(id, label, size, null, null, null, selected))
			{
				query.Sex = value;
				query.Page = 0;
				Refresh();
			}
			ImGui.SameLine(0f, 5f * scale);
		}
		ImGui.Dummy(new Vector2(0f, 0f));
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Race"));
		ImGui.Dummy(new Vector2(0f, 3f * scale));
		Vector2 size2 = new Vector2(0f, height);
		selected = !query.Race.HasValue;
		if (EchoButton.Draw("##anyrace", "Any race", size2, null, null, null, selected))
		{
			query.Race = null;
			query.Page = 0;
			Refresh();
			ImGui.CloseCurrentPopup();
		}
		(byte, string)[] all = RaceNames.All;
		for (int i = 0; i < all.Length; i++)
		{
			(byte, string) tuple2 = all[i];
			byte id2 = tuple2.Item1;
			string name = tuple2.Item2;
			string id3 = $"##race{id2}";
			Vector2 size3 = new Vector2(0f, height);
			selected = query.Race == id2;
			if (EchoButton.Draw(id3, name, size3, null, null, null, selected))
			{
				query.Race = ((query.Race == id2) ? ((byte?)null) : new byte?(id2));
				query.Page = 0;
				Refresh();
				ImGui.CloseCurrentPopup();
			}
		}
		ImGui.EndPopup();
	}

	private void DrawTagPopup()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		if (!ImGui.BeginPopup(ImU8String.op_Implicit("##echoglamgallerytags"), (ImGuiWindowFlags)0))
		{
			return;
		}
		float scale = UiHelpers.Scale;
		float height = 24f * scale;
		Vector2 size = new Vector2(0f, height);
		bool selected = query.Tag == null;
		if (EchoButton.Draw("##anytag", "Any tag", size, null, null, null, selected))
		{
			query.Tag = null;
			query.Page = 0;
			Refresh();
			ImGui.CloseCurrentPopup();
		}
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		int perRow = 5;
		int index = 0;
		string[] tags = plugin.Gallery.Settings.Tags;
		foreach (string tag in tags)
		{
			if (index > 0 && index % perRow != 0)
			{
				ImGui.SameLine(0f, 5f * scale);
			}
			string id = "##tag" + tag;
			Vector2 size2 = new Vector2(0f, height);
			selected = query.Tag == tag;
			if (EchoButton.Draw(id, tag, size2, null, null, null, selected))
			{
				query.Tag = ((query.Tag == tag) ? null : tag);
				query.Page = 0;
				Refresh();
				ImGui.CloseCurrentPopup();
			}
			index++;
		}
		ImGui.EndPopup();
	}

	private void DrawGrid(List<GlamourSummary> entries)
	{
		float scale = UiHelpers.Scale;
		float gap = 12f * scale;
		float available = ImGui.GetContentRegionAvail().X;
		int columns = Math.Max(1, (int)((available + gap) / (200f * scale + gap)));
		float cardWidth = (available - gap * (float)(columns - 1)) / (float)columns;
		float imageHeight = ImageProcessor.HeightFor(cardWidth);
		float cardHeight = imageHeight + 72f * scale;
		for (int i = 0; i < entries.Count; i++)
		{
			if (i % columns != 0)
			{
				ImGui.SameLine(0f, gap);
			}
			DrawCard(entries[i], new Vector2(cardWidth, cardHeight), imageHeight);
		}
		ImGui.Dummy(new Vector2(0f, 4f * scale));
	}

	private void DrawCard(GlamourSummary entry, Vector2 size, float imageHeight)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 pos = ImGui.GetCursorScreenPos();
		float rounding = Theme.CardRounding;
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(6, 1);
		((ImU8String)(ref val)).AppendLiteral("##card");
		((ImU8String)(ref val)).AppendFormatted<string>(entry.Id);
		bool clicked = ImGui.InvisibleButton(val, size, (ImGuiButtonFlags)1);
		bool hovered = ImGui.IsItemHovered();
		for (int i = 3; i >= 1; i--)
		{
			Vector2 offset = new Vector2(0f, (float)i * 2f * scale);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos + offset, pos + size + offset, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.05f * (float)i)), rounding);
		}
		((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + size, ImGui.GetColorU32(Theme.Panel), rounding);
		DrawCardImage(drawList, entry, pos, new Vector2(size.X, imageHeight), rounding);
		((ImDrawListPtr)(ref drawList)).PushClipRect(pos, pos + size, true);
		float textX = pos.X + 12f * scale;
		float textWidth = size.X - 24f * scale;
		float y = pos.Y + imageHeight + 9f * scale;
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(textX, y), ImGui.GetColorU32(Theme.Text), ImU8String.op_Implicit(Truncate(entry.Title, textWidth)));
		y += ImGui.GetTextLineHeight() + 3f * scale;
		string author = (string.IsNullOrEmpty(entry.AuthorWorld) ? entry.AuthorName : (entry.AuthorName + " · " + entry.AuthorWorld));
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(textX, y), ImGui.GetColorU32(Theme.TextDim), ImU8String.op_Implicit(Truncate(author, textWidth)));
		y += ImGui.GetTextLineHeight() + 6f * scale;
		DrawCardFooter(drawList, entry, new Vector2(textX, y), textWidth);
		((ImDrawListPtr)(ref drawList)).PopClipRect();
		((ImDrawListPtr)(ref drawList)).AddRect(pos, pos + size, ImGui.GetColorU32(hovered ? new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.85f) : Theme.Border), rounding, (ImDrawFlags)0, (hovered ? 1.8f : 1.2f) * scale);
		if (clicked)
		{
			Open(entry.Id);
		}
	}

	private void DrawCardImage(ImDrawListPtr drawList, GlamourSummary entry, Vector2 pos, Vector2 size, float rounding)
	{
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		Vector2 max = pos + size;
		if (entry.ImageCount > 0)
		{
			string url = GalleryClient.ImageUrl(entry, 0, card: true);
			IDalamudTextureWrap texture = images.Get(url);
			if (texture != null)
			{
				float wanted = size.X / size.Y;
				float actual = (float)texture.Width / (float)texture.Height;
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
				((ImDrawListPtr)(ref drawList)).AddImageRounded(texture.Handle, pos, max, uv0, uv1, ImGui.GetColorU32(Vector4.One), rounding, (ImDrawFlags)48);
				return;
			}
		}
		((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, max, ImGui.GetColorU32(Theme.Tinted(0.06f)), rounding, (ImDrawFlags)48);
		string label = ((entry.ImageCount == 0 || images.Failed(GalleryClient.ImageUrl(entry, 0, card: true))) ? "No screenshot" : "Loading...");
		Vector2 measured = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f);
		((ImDrawListPtr)(ref drawList)).AddText(pos + (size - measured) / 2f, ImGui.GetColorU32(Theme.TextDisabled), ImU8String.op_Implicit(label));
	}

	private void DrawCardFooter(ImDrawListPtr drawList, GlamourSummary entry, Vector2 origin, float width)
	{
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float lineHeight = ImGui.GetTextLineHeight();
		float centre = origin.Y + lineHeight / 2f;
		float x = origin.X;
		if (entry.JobId != 0)
		{
			JobInfo? jobInfo = JobList.Find(entry.JobId);
			if (jobInfo.HasValue)
			{
				JobInfo job = jobInfo.GetValueOrDefault();
				ITextureProvider textureProvider = Plugin.TextureProvider;
				GameIconLookup val = new GameIconLookup(job.IconId, false, true, (ClientLanguage?)null);
				IDalamudTextureWrap texture = textureProvider.GetFromGameIcon(ref val).GetWrapOrDefault((IDalamudTextureWrap)null);
				if (texture != null)
				{
					float iconSize = lineHeight + 2f * scale;
					((ImDrawListPtr)(ref drawList)).AddImage(texture.Handle, new Vector2(x, centre - iconSize / 2f), new Vector2(x + iconSize, centre + iconSize / 2f), Vector2.Zero, Vector2.One, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.9f)));
					x += iconSize + 6f * scale;
				}
			}
		}
		float countsWidth = UiHelpers.DrawGlamourCounts(drawList, plugin.Fonts.Icon, origin, width, entry.Votes, entry.Voted, entry.Favourites, entry.Favourited);
		float raceRoom = origin.X + width - countsWidth - x - 8f * scale;
		if (!(raceRoom <= 0f))
		{
			string race = RaceNames.Race(entry.Race, entry.Sex);
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x, origin.Y), ImGui.GetColorU32(Theme.TextDim), ImU8String.op_Implicit(Truncate(race, raceRoom)));
		}
	}

	private void DrawPager()
	{
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		GlamourPage current = page;
		if (current != null)
		{
			float scale = UiHelpers.Scale;
			int pages = Math.Max(1, (int)Math.Ceiling((double)current.Total / (double)Math.Max(1, current.PageSize)));
			float height = 24f * scale;
			string label = $"Page {current.Page + 1} of {pages}  ·  {current.Total} glamour{((current.Total == 1) ? "" : "s")}";
			float labelWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f).X;
			float x = EchoButton.ContentSize(null, plugin.Fonts.Icon, (FontAwesomeIcon)61523).X;
			float nextWidth = EchoButton.ContentSize(null, plugin.Fonts.Icon, (FontAwesomeIcon)61524).X;
			float total = x + nextWidth + labelWidth + 24f * scale;
			float start = MathF.Max(0f, (ImGui.GetContentRegionAvail().X - total) / 2f);
			ImGui.SetCursorPosX(ImGui.GetCursorPosX() + start);
			Vector2 size = new Vector2(0f, height);
			IFontHandle icon = plugin.Fonts.Icon;
			FontAwesomeIcon? icon2 = (FontAwesomeIcon)61523;
			bool enabled = current.Page > 0;
			if (EchoButton.Draw("##pageback", null, size, null, icon, icon2, selected: false, enabled))
			{
				query.Page = current.Page - 1;
				Refresh();
			}
			ImGui.SameLine(0f, 12f * scale);
			ImGui.AlignTextToFramePadding();
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(label));
			ImGui.SameLine(0f, 12f * scale);
			Vector2 size2 = new Vector2(0f, height);
			icon = plugin.Fonts.Icon;
			icon2 = (FontAwesomeIcon)61524;
			enabled = current.Page + 1 < pages;
			if (EchoButton.Draw("##pagenext", null, size2, null, icon, icon2, selected: false, enabled))
			{
				query.Page = current.Page + 1;
				Refresh();
			}
		}
	}

	private void DrawEmpty()
	{
		if (query.JobId.HasValue || query.Race.HasValue || query.Sex.HasValue || query.Tag != null || !string.IsNullOrWhiteSpace(query.Text))
		{
			DrawNotice((FontAwesomeIcon)61442, "Nothing matches that", "No published glamour fits all of those filters yet.", "Clear filters", ClearFilters);
			return;
		}
		bool canPublish = plugin.Gallery.CanPublish;
		DrawNotice((FontAwesomeIcon)62803, "The gallery is empty", canPublish ? "Nobody has published a glamour yet. Put an outfit together in the Dressing Room and yours can be the first." : "Nobody has published a glamour yet, and submissions are closed at the moment.", canPublish ? "Publish a glamour" : null, canPublish ? ((Action)delegate
		{
			this.Publish?.Invoke();
		}) : null);
	}

	private void ClearFilters()
	{
		query = new GalleryQuery
		{
			Sort = query.Sort
		};
		search = string.Empty;
		searchSent = string.Empty;
		Refresh();
	}

	private void DrawNotice(FontAwesomeIcon icon, string heading, string body, string? action, Action? onAction)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		Vector2 available = ImGui.GetContentRegionAvail();
		ImGui.Dummy(new Vector2(0f, MathF.Max(20f * scale, available.Y * 0.28f - 40f * scale)));
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float centreX = ImGui.GetCursorScreenPos().X + available.X / 2f;
		using (plugin.Fonts.Icon.PushSafe())
		{
			string glyph = FontAwesomeExtensions.ToIconString(icon);
			ImFontPtr font = ImGui.GetFont();
			float glyphSize = 34f * scale;
			((ImDrawListPtr)(ref drawList)).AddText(font, glyphSize, new Vector2(centreX - (ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f) * (glyphSize / ImGui.GetFontSize())).X / 2f, ImGui.GetCursorScreenPos().Y), ImGui.GetColorU32(Theme.AccentSoft), ImU8String.op_Implicit(glyph), 0f);
		}
		ImGui.Dummy(new Vector2(0f, 44f * scale));
		Centred(heading, Theme.Text);
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		float wrapWidth = MathF.Min(MathF.Min(available.X - 40f * scale, 420f * scale), ImGui.CalcTextSize(ImU8String.op_Implicit(body), false, -1f).X);
		float indent = MathF.Max(0f, (available.X - wrapWidth) / 2f);
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
		ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + wrapWidth);
		ImGui.PushStyleColor((ImGuiCol)0, Theme.TextDim);
		ImGui.TextUnformatted(ImU8String.op_Implicit(body));
		ImGui.PopStyleColor();
		ImGui.PopTextWrapPos();
		if (action != null && onAction != null)
		{
			ImGui.Dummy(new Vector2(0f, 10f * scale));
			float buttonWidth = EchoButton.ContentSize(action).X;
			ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, (available.X - buttonWidth) / 2f));
			if (EchoButton.Draw("##noticeaction", action, new Vector2(0f, 26f * scale)))
			{
				onAction();
			}
		}
	}

	private static void Centred(string text, Vector4 colour)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		float width = ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f).X;
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, (ImGui.GetContentRegionAvail().X - width) / 2f));
		ImGui.TextColored(ref colour, ImU8String.op_Implicit(text));
	}

	private static string Truncate(string text, float width)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrEmpty(text) || ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f).X <= width)
		{
			return text;
		}
		float room = width - ImGui.CalcTextSize(ImU8String.op_Implicit("..."), false, -1f).X;
		if (room <= 0f)
		{
			return "...";
		}
		int length = text.Length;
		while (length > 0 && ImGui.CalcTextSize(ImU8String.op_Implicit(text.Substring(0, length)), false, -1f).X > room)
		{
			length--;
		}
		return text.Substring(0, length).TrimEnd() + "...";
	}

	private void DrawDetail()
	{
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		Vector2 size = new Vector2(0f, 26f * scale);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)61523;
		if (EchoButton.Draw("##galleryback", "Back", size, null, icon, icon2))
		{
			Close();
			return;
		}
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		string problem = detailError;
		if (problem != null)
		{
			DrawNotice((FontAwesomeIcon)58717, "That glamour couldn't be opened", problem, null, null);
			return;
		}
		GlamourDetail entry = detail;
		if (entry == null)
		{
			DrawNotice((FontAwesomeIcon)61712, "Opening", "Fetching the gear list.", null, null);
			return;
		}
		if (!ImGui.BeginChild(ImU8String.op_Implicit("##detailscroll"), ImGui.GetContentRegionAvail(), false, (ImGuiWindowFlags)0))
		{
			ImGui.EndChild();
			return;
		}
		float available = ImGui.GetContentRegionAvail().X;
		float byHeight = MathF.Min(ImGui.GetContentRegionAvail().Y, 560f * scale) * 0.75f;
		float imageWidth = MathF.Max(200f * scale, MathF.Min(byHeight, available * 0.45f));
		float listWidth = available - imageWidth - 14f * scale;
		bool num = listWidth < 200f * scale;
		if (num)
		{
			imageWidth = available;
			listWidth = available;
		}
		DrawDetailImage(entry, imageWidth);
		if (!num)
		{
			ImGui.SameLine(0f, 14f * scale);
		}
		else
		{
			ImGui.Dummy(new Vector2(0f, 12f * scale));
		}
		ImGui.BeginGroup();
		DrawDetailInfo(entry, listWidth);
		ImGui.EndGroup();
		ImGui.EndChild();
	}

	private void DrawDetailImage(GlamourDetail entry, float width)
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0236: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0330: Unknown result type (might be due to invalid IL or missing references)
		//IL_0369: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float height = ImageProcessor.HeightFor(width);
		ImGui.BeginGroup();
		Vector2 pos = ImGui.GetCursorScreenPos();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float rounding = Theme.CardRounding;
		ImGui.Dummy(new Vector2(width, height));
		((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + new Vector2(width, height), ImGui.GetColorU32(Theme.Tinted(0.05f)), rounding);
		if (entry.ImageCount > 0)
		{
			int index = Math.Clamp(detailImage, 0, entry.ImageCount - 1);
			IDalamudTextureWrap texture = images.Get(GalleryClient.ImageUrl(entry, index, card: false));
			if (texture != null)
			{
				float scaleToFit = MathF.Min(width / (float)texture.Width, height / (float)texture.Height);
				Vector2 drawn = new Vector2(texture.Width, texture.Height) * scaleToFit;
				Vector2 offset = (new Vector2(width, height) - drawn) / 2f;
				((ImDrawListPtr)(ref drawList)).AddImageRounded(texture.Handle, pos + offset, pos + offset + drawn, Vector2.Zero, Vector2.One, ImGui.GetColorU32(Vector4.One), rounding);
			}
			else
			{
				string label = (images.Failed(GalleryClient.ImageUrl(entry, index, card: false)) ? "That screenshot couldn't be loaded" : "Loading...");
				Vector2 measured = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f);
				((ImDrawListPtr)(ref drawList)).AddText(pos + (new Vector2(width, height) - measured) / 2f, ImGui.GetColorU32(Theme.TextDisabled), ImU8String.op_Implicit(label));
			}
		}
		((ImDrawListPtr)(ref drawList)).AddRect(pos, pos + new Vector2(width, height), ImGui.GetColorU32(Theme.Border), rounding, (ImDrawFlags)0, 1.2f * scale);
		if (entry.ImageCount > 1)
		{
			float arrow = 30f * scale;
			float inset = 10f * scale;
			float centreY = pos.Y + height / 2f;
			if (DrawImageArrow(drawList, "##previmage", new Vector2(pos.X + inset, centreY - arrow / 2f), arrow, (FontAwesomeIcon)61523))
			{
				detailImage = (detailImage - 1 + entry.ImageCount) % entry.ImageCount;
			}
			if (DrawImageArrow(drawList, "##nextimage", new Vector2(pos.X + width - inset - arrow, centreY - arrow / 2f), arrow, (FontAwesomeIcon)61524))
			{
				detailImage = (detailImage + 1) % entry.ImageCount;
			}
		}
		if (entry.ImageCount > 1)
		{
			ImGui.Dummy(new Vector2(0f, 6f * scale));
			float thumbWidth = 64f * scale;
			float thumbHeight = ImageProcessor.HeightFor(thumbWidth);
			float thumbGap = 5f * scale;
			float stripWidth = (float)entry.ImageCount * thumbWidth + (float)(entry.ImageCount - 1) * thumbGap;
			ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, (width - stripWidth) / 2f));
			ImU8String val = default(ImU8String);
			for (int i = 0; i < entry.ImageCount; i++)
			{
				if (i > 0)
				{
					ImGui.SameLine(0f, thumbGap);
				}
				Vector2 thumbPos = ImGui.GetCursorScreenPos();
				((ImU8String)(ref val))._002Ector(7, 1);
				((ImU8String)(ref val)).AppendLiteral("##thumb");
				((ImU8String)(ref val)).AppendFormatted<int>(i);
				if (ImGui.InvisibleButton(val, new Vector2(thumbWidth, thumbHeight), (ImGuiButtonFlags)1))
				{
					detailImage = i;
				}
				IDalamudTextureWrap thumb = images.Get(GalleryClient.ImageUrl(entry, i, card: true));
				if (thumb != null)
				{
					((ImDrawListPtr)(ref drawList)).AddImageRounded(thumb.Handle, thumbPos, thumbPos + new Vector2(thumbWidth, thumbHeight), Vector2.Zero, Vector2.One, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, (i == detailImage) ? 1f : 0.6f)), 4f * scale);
				}
				else
				{
					((ImDrawListPtr)(ref drawList)).AddRectFilled(thumbPos, thumbPos + new Vector2(thumbWidth, thumbHeight), ImGui.GetColorU32(Theme.Tinted(0.05f)), 4f * scale);
				}
				if (i == detailImage)
				{
					((ImDrawListPtr)(ref drawList)).AddRect(thumbPos, thumbPos + new Vector2(thumbWidth, thumbHeight), ImGui.GetColorU32(Theme.Accent), 4f * scale, (ImDrawFlags)0, 1.8f * scale);
				}
			}
		}
		ImGui.EndGroup();
	}

	private bool DrawImageArrow(ImDrawListPtr drawList, string id, Vector2 min, float size, FontAwesomeIcon icon)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		ImGui.SetCursorScreenPos(min);
		bool clicked = ImGui.InvisibleButton(ImU8String.op_Implicit(id), new Vector2(size, size), (ImGuiButtonFlags)1);
		bool hovered = ImGui.IsItemHovered();
		ImGui.SetCursorScreenPos(cursorScreenPos);
		Vector2 centre = min + new Vector2(size / 2f, size / 2f);
		float offset = MathF.Max(1f, 1.5f * UiHelpers.Scale);
		using (plugin.Fonts.Icon.PushSafe())
		{
			UiHelpers.DrawScaledIcon(drawList, icon, centre + new Vector2(offset, offset), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.55f)));
			UiHelpers.DrawScaledIcon(drawList, icon, centre, ImGui.GetColorU32(hovered ? Theme.Accent : new Vector4(1f, 1f, 1f, 0.85f)));
		}
		if (hovered)
		{
			ImGui.SetMouseCursor((ImGuiMouseCursor)7);
		}
		return clicked;
	}

	private void DrawDetailInfo(GlamourDetail entry, float width)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_026f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0301: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ca: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		using (plugin.Fonts.Header.PushSafe())
		{
			ImGui.TextUnformatted(ImU8String.op_Implicit(entry.Title));
		}
		string author = (string.IsNullOrEmpty(entry.AuthorWorld) ? entry.AuthorName : (entry.AuthorName + " · " + entry.AuthorWorld));
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("by "));
		ImGui.SameLine(0f, 0f);
		Vector4 linkColour = (ImGui.IsMouseHoveringRect(ImGui.GetCursorScreenPos(), ImGui.GetCursorScreenPos() + ImGui.CalcTextSize(ImU8String.op_Implicit(author), false, -1f)) ? Theme.AccentHover : Theme.Accent);
		ImGui.TextColored(ref linkColour, ImU8String.op_Implicit(author));
		if (ImGui.IsItemClicked() && !string.IsNullOrEmpty(entry.AuthorId))
		{
			this.OpenProfile?.Invoke(entry.AuthorId);
		}
		if (ImGui.IsItemHovered())
		{
			ImGui.SetMouseCursor((ImGuiMouseCursor)7);
		}
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(RaceNames.Describe(entry.Race, entry.Tribe, entry.Sex)));
		if (entry.Tags.Length != 0)
		{
			ImGui.Dummy(new Vector2(0f, 6f * scale));
			float x = 0f;
			string[] tags = entry.Tags;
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
				if (EchoButton.Draw("##detailtag" + tag, tag, new Vector2(0f, 22f * scale)))
				{
					query.Tag = tag;
					query.Page = 0;
					Close();
					Refresh();
					return;
				}
				x += tagWidth + 5f * scale;
			}
		}
		if (!string.IsNullOrWhiteSpace(entry.Description))
		{
			ImGui.Dummy(new Vector2(0f, 8f * scale));
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
			ImGui.TextUnformatted(ImU8String.op_Implicit(entry.Description));
			ImGui.PopTextWrapPos();
		}
		ImGui.Dummy(new Vector2(0f, 12f * scale));
		DrawDetailActions(entry, width);
		ImGui.Dummy(new Vector2(0f, 14f * scale));
		Theme.SectionHeader("The look", 1.6f, width);
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		if (!Items.Ready || !Dyes.Ready)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Reading the item list..."));
			return;
		}
		int missing = 0;
		GlamSlot[] all = GlamSlots.All;
		foreach (GlamSlot slot in all)
		{
			GlamourSlotDto piece = entry.Slots.FirstOrDefault((GlamourSlotDto s) => s.Slot == (int)slot);
			if (piece != null && DrawGearRow(slot, piece, width))
			{
				missing++;
			}
		}
		if (missing > 0)
		{
			ImGui.Dummy(new Vector2(0f, 6f * scale));
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
			ImGui.TextColored(ref Theme.Warning, ImU8String.op_Implicit((missing == 1) ? "One piece can't be worn by your race or gender - it will show as smallclothes." : $"{missing} pieces can't be worn by your race or gender - they will show as smallclothes."));
			ImGui.PopTextWrapPos();
		}
	}

	private void DrawDetailActions(GlamourDetail entry, float width)
	{
		//IL_0295: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float height = 26f * scale;
		bool wearing = tryingOn == entry.Id;
		string label = (wearing ? "Wearing this" : "Try On");
		Vector2 size = new Vector2(0f, height);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)62803;
		bool selected = wearing;
		bool enabled = Items.Ready && !wearing;
		if (EchoButton.Draw("##tryon", label, size, null, icon, icon2, selected, enabled, "Puts this look on your character. Only you can see it."))
		{
			TryOn(entry);
		}
		ImGui.SameLine(0f, 6f * scale);
		Vector2 size2 = new Vector2(0f, height);
		icon = plugin.Fonts.Icon;
		icon2 = (FontAwesomeIcon)62186;
		enabled = beforeTryOn != null;
		if (EchoButton.Draw("##undotryon", "Revert", size2, null, icon, icon2, selected: false, enabled, "Goes back to whatever you were wearing before you started trying things on."))
		{
			UndoTryOn();
		}
		ImGui.SameLine(0f, 6f * scale);
		Vector2 size3 = new Vector2(0f, height);
		icon = plugin.Fonts.Icon;
		icon2 = (FontAwesomeIcon)61639;
		enabled = Items.Ready && !plugin.Outfits.ReadOnly;
		if (EchoButton.Draw("##savecopy", "Save Outfit", size3, null, icon, icon2, selected: false, enabled, "Keeps a copy in the Dressing Room, where you can change it."))
		{
			SaveCopy(entry);
		}
		if (entry.Appearance != null)
		{
			ImGui.Dummy(new Vector2(0f, 6f * scale));
			Vector2 size4 = new Vector2(0f, height);
			icon = plugin.Fonts.Icon;
			icon2 = (FontAwesomeIcon)62719;
			enabled = Appearance.LayoutTrusted;
			string tooltip = (Appearance.LayoutTrusted ? "Changes your race, face, hair and colours to theirs. Undone by the button above." : "The appearance editor is disabled on this build - see the Dressing Room.");
			if (EchoButton.Draw("##applylook", "Also use their appearance", size4, null, icon, icon2, selected: false, enabled, tooltip))
			{
				ApplyAppearance(entry);
			}
		}
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		DrawSocialRow(entry, width);
		string message = saveResult;
		if (message != null && ImGui.GetTime() - saveResultAt < 4.0)
		{
			ImGui.Dummy(new Vector2(0f, 6f * scale));
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
			ImGui.TextColored(ref Theme.Good, ImU8String.op_Implicit(message));
			ImGui.PopTextWrapPos();
		}
	}

	private void DrawSocialRow(GlamourDetail entry, float width)
	{
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float height = 26f * scale;
		if (EchoButton.Draw("##vote", $"{entry.Votes}", new Vector2(0f, height), Theme.Vote, plugin.Fonts.Icon, (FontAwesomeIcon)61444, entry.Voted, !entry.Mine && !busySocial, entry.Mine ? "You can't vote for your own." : (entry.Voted ? "Take your vote back." : "Vote for this glamour.")))
		{
			Vote(entry);
		}
		ImGui.SameLine(0f, 6f * scale);
		if (EchoButton.Draw("##favourite", $"{entry.Favourites}", new Vector2(0f, height), Theme.Favourite, plugin.Fonts.Icon, (FontAwesomeIcon)61445, entry.Favourited, !busySocial, entry.Favourited ? "Remove it from your saved list." : "Keep it on your profile."))
		{
			Favourite(entry);
		}
		ImGui.SameLine(0f, 6f * scale);
		Vector2 size = new Vector2(0f, height);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)61476;
		bool enabled = !entry.Mine;
		string tooltip = (entry.Mine ? "It's yours." : "Report this to moderation.");
		if (EchoButton.Draw("##report", null, size, null, icon, icon2, selected: false, enabled, tooltip))
		{
			ImGui.OpenPopup(ImU8String.op_Implicit("##echoglamreport"), (ImGuiPopupFlags)0);
		}
		DrawReportPopup(entry.Id);
		if (entry.Mine)
		{
			ImGui.SameLine(0f, 6f * scale);
			Vector2 size2 = new Vector2(0f, height);
			icon = plugin.Fonts.Icon;
			icon2 = (FontAwesomeIcon)61508;
			if (EchoButton.Draw("##editmine", "Edit", size2, null, icon, icon2, selected: false, enabled: true, "Change the title, description, tags or screenshots."))
			{
				this.Edit?.Invoke(entry);
			}
		}
	}

	private void DrawReportPopup(string glamourId)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Unknown result type (might be due to invalid IL or missing references)
		if (!ImGui.BeginPopup(ImU8String.op_Implicit("##echoglamreport"), (ImGuiWindowFlags)0))
		{
			return;
		}
		float scale = UiHelpers.Scale;
		Theme.SectionHeader("Report this glamour", 1.6f, 280f * scale);
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("What's wrong with it?"));
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		string[] reportReasons = plugin.Gallery.Settings.ReportReasons;
		bool selected;
		foreach (string reason in reportReasons)
		{
			string id = "##reason" + reason;
			Vector2 size = new Vector2(0f, 22f * scale);
			selected = reportReason == reason;
			if (EchoButton.Draw(id, reason, size, null, null, null, selected))
			{
				reportReason = reason;
			}
		}
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Anything else worth knowing (optional)"));
		ImGui.InputTextMultiline(ImU8String.op_Implicit("##reportnote"), ref reportNote, 300, new Vector2(280f * scale, 52f * scale), (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		string label = (reporting ? "Sending..." : "Send");
		Vector2 size2 = new Vector2(0f, 24f * scale);
		selected = !reporting && !string.IsNullOrEmpty(reportReason);
		if (EchoButton.Draw("##sendreport", label, size2, null, null, null, selected: false, selected))
		{
			SendReport(glamourId);
		}
		string message = reportDone;
		if (message != null)
		{
			ImGui.Dummy(new Vector2(0f, 6f * scale));
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + 280f * scale);
			ImGui.TextColored(ref Theme.Good, ImU8String.op_Implicit(message));
			ImGui.PopTextWrapPos();
		}
		ImGui.EndPopup();
	}

	private void SendReport(string glamourId)
	{
		reporting = true;
		reportDone = null;
		ReportSubmission report = new ReportSubmission
		{
			OwnerKey = plugin.Gallery.OwnerKey,
			TargetId = glamourId,
			Reason = reportReason,
			Note = reportNote
		};
		Task.Run(async delegate
		{
			try
			{
				await GalleryClient.ReportGlamourAsync(report, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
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

	private void Vote(GlamourDetail entry)
	{
		busySocial = true;
		Task.Run(async delegate
		{
			try
			{
				ToggleResult result = await GalleryClient.VoteAsync(entry.Id, plugin.Gallery.OwnerKey, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				entry.Voted = result.Active;
				entry.Votes = result.Count;
				Mirror(entry);
			}
			catch (Exception ex)
			{
				detailError = null;
				Plugin.Log.Warning("[EchoGlam] Vote failed: " + ex.Message, Array.Empty<object>());
				saveResult = ex.Message;
				saveResultAt = ImGui.GetTime();
			}
			finally
			{
				busySocial = false;
			}
		});
	}

	private void Favourite(GlamourDetail entry)
	{
		busySocial = true;
		Task.Run(async delegate
		{
			try
			{
				ToggleResult result = await GalleryClient.FavouriteAsync(entry.Id, plugin.Gallery.OwnerKey, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				entry.Favourited = result.Active;
				entry.Favourites = result.Count;
				Mirror(entry);
			}
			catch (Exception ex)
			{
				Plugin.Log.Warning("[EchoGlam] Favourite failed: " + ex.Message, Array.Empty<object>());
				saveResult = ex.Message;
				saveResultAt = ImGui.GetTime();
			}
			finally
			{
				busySocial = false;
			}
		});
	}

	private void Mirror(GlamourDetail entry)
	{
		GlamourSummary card = page?.Entries.FirstOrDefault((GlamourSummary e) => e.Id == entry.Id);
		if (card != null)
		{
			card.Votes = entry.Votes;
			card.Voted = entry.Voted;
			card.Favourites = entry.Favourites;
			card.Favourited = entry.Favourited;
		}
	}

	private bool DrawGearRow(GlamSlot slot, GlamourSlotDto piece, float width)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_026f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0336: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float iconSize = 30f * scale;
		float rowHeight = MathF.Max(iconSize, ImGui.GetTextLineHeightWithSpacing() * 1.4f);
		Vector2 pos = ImGui.GetCursorScreenPos();
		ImGui.Dummy(new Vector2(width, rowHeight));
		GlamItem item = ((piece.ItemId == 0) ? GlamItem.None : Items.Resolve(piece.ItemId));
		bool blocked = piece.ItemId != 0 && !plugin.CanWear(item);
		Vector2 iconMin = new Vector2(pos.X, pos.Y + (rowHeight - iconSize) / 2f);
		if (item.IconId != 0)
		{
			ITextureProvider textureProvider = Plugin.TextureProvider;
			GameIconLookup val = new GameIconLookup((uint)item.IconId, false, true, (ClientLanguage?)null);
			IDalamudTextureWrap texture = textureProvider.GetFromGameIcon(ref val).GetWrapOrDefault((IDalamudTextureWrap)null);
			if (texture != null)
			{
				((ImDrawListPtr)(ref drawList)).AddImage(texture.Handle, iconMin, iconMin + new Vector2(iconSize, iconSize), Vector2.Zero, Vector2.One, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, blocked ? 0.45f : 1f)));
			}
		}
		else
		{
			((ImDrawListPtr)(ref drawList)).AddRect(iconMin, iconMin + new Vector2(iconSize, iconSize), ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.1f)), 4f * scale, (ImDrawFlags)0, 1f * scale);
		}
		float textX = pos.X + iconSize + 9f * scale;
		float swatch = 15f * scale;
		float swatchGap = 5f * scale;
		int dyeCount = ((piece.Stain1 != 0) ? 2 : ((piece.Stain0 != 0) ? 1 : 0));
		float dyeWidth = ((dyeCount == 0) ? 0f : ((float)dyeCount * swatch + (float)(dyeCount - 1) * swatchGap + 8f * scale));
		string name = ((piece.ItemId == 0) ? "Nothing shown" : (item.IsNone ? $"Item #{piece.ItemId}" : item.Name));
		float nameWidth = width - iconSize - 9f * scale - dyeWidth;
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(textX, pos.Y + 4f * scale), ImGui.GetColorU32(blocked ? Theme.Warning : ((piece.ItemId == 0) ? Theme.TextDisabled : Theme.Text)), ImU8String.op_Implicit(Truncate(name, nameWidth)));
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(textX, pos.Y + 4f * scale + ImGui.GetTextLineHeight()), ImGui.GetColorU32(Theme.TextDim), ImU8String.op_Implicit(slot.Label()));
		bool dyeHovered = false;
		if (dyeCount > 0)
		{
			float x = pos.X + width - (float)dyeCount * swatch - (float)(dyeCount - 1) * swatchGap;
			float top = pos.Y + (rowHeight - swatch) / 2f;
			for (int i = 0; i < dyeCount; i++)
			{
				Dye dye = Dyes.Resolve((i == 0) ? piece.Stain0 : piece.Stain1);
				Vector2 min = new Vector2(x, top);
				bool hovered = ImGui.IsMouseHoveringRect(min, min + new Vector2(swatch, swatch));
				UiHelpers.DrawSwatch(drawList, min, swatch, dye.Colour, hovered ? new Vector4?(Theme.Accent) : ((Vector4?)null));
				if (hovered)
				{
					UiHelpers.WrappedTooltip((dyeCount > 1) ? $"{dye.Name} (dye {i + 1})" : dye.Name);
					dyeHovered = true;
				}
				x += swatch + swatchGap;
			}
		}
		if (blocked && !dyeHovered && ImGui.IsMouseHoveringRect(pos, pos + new Vector2(width, rowHeight)))
		{
			UiHelpers.WrappedTooltip("Your race or gender can't wear this piece. It will show as smallclothes.");
		}
		return blocked;
	}

	private void TryOn(GlamourDetail entry)
	{
		if (beforeTryOn == null)
		{
			beforeTryOn = new Dictionary<GlamSlot, GlamEntry>(Wardrobe.Current);
		}
		if (beforeAppearance == null)
		{
			beforeAppearance = Wardrobe.CurrentAppearance;
		}
		Wardrobe.Wear(ToLook(entry));
		tryingOn = entry.Id;
	}

	private void UndoTryOn()
	{
		Dictionary<GlamSlot, GlamEntry> previous = beforeTryOn;
		if (previous != null)
		{
			if (previous.Count == 0)
			{
				Wardrobe.RevertAll();
			}
			else
			{
				Wardrobe.Wear(previous);
			}
			CustomizeSet appearance = beforeAppearance;
			if (appearance != null)
			{
				Wardrobe.SetAppearance(appearance);
			}
			else
			{
				Wardrobe.ClearAppearance();
			}
			beforeTryOn = null;
			beforeAppearance = null;
			tryingOn = null;
		}
	}

	private void ApplyAppearance(GlamourDetail entry)
	{
		if (entry.Appearance == null)
		{
			return;
		}
		CustomizeSet set = CustomizeSet.FromBase64(entry.Appearance);
		if (set != null)
		{
			if (beforeTryOn == null)
			{
				beforeTryOn = new Dictionary<GlamSlot, GlamEntry>(Wardrobe.Current);
			}
			if (beforeAppearance == null)
			{
				beforeAppearance = Wardrobe.CurrentAppearance;
			}
			Wardrobe.SetAppearance(set);
		}
	}

	private void SaveCopy(GlamourDetail entry)
	{
		string name = UniqueName(entry.Title);
		plugin.Outfits.Save(name, ToLook(entry), (entry.Appearance == null) ? null : CustomizeSet.FromBase64(entry.Appearance));
		saveResult = "Saved as \"" + name + "\" in the Dressing Room.";
		saveResultAt = ImGui.GetTime();
	}

	private string UniqueName(string title)
	{
		string trimmed = (string.IsNullOrWhiteSpace(title) ? "Gallery glamour" : title.Trim());
		if (!plugin.Outfits.Exists(trimmed))
		{
			return trimmed;
		}
		for (int i = 2; i < 100; i++)
		{
			string candidate = $"{trimmed} ({i})";
			if (!plugin.Outfits.Exists(candidate))
			{
				return candidate;
			}
		}
		return trimmed;
	}

	private static Dictionary<GlamSlot, GlamEntry> ToLook(GlamourDetail entry)
	{
		Dictionary<GlamSlot, GlamEntry> look = new Dictionary<GlamSlot, GlamEntry>();
		foreach (GlamourSlotDto piece in entry.Slots)
		{
			int slot = piece.Slot;
			if ((slot >= 0 && slot <= 11) || 1 == 0)
			{
				look[(GlamSlot)piece.Slot] = new GlamEntry(piece.ItemId, piece.Stain0, piece.Stain1);
			}
		}
		return look;
	}

	private void Refresh()
	{
		browsing?.Cancel();
		browsing?.Dispose();
		CancellationTokenSource token = new CancellationTokenSource();
		browsing = token;
		loading = true;
		error = null;
		GalleryQuery asked = query.Clone();
		string owner = plugin.Configuration.EnsureOwnerKey();
		Task.Run(async delegate
		{
			try
			{
				GlamourPage result = await GalleryClient.BrowseAsync(asked, owner, token.Token).ConfigureAwait(continueOnCapturedContext: false);
				if (!token.IsCancellationRequested)
				{
					page = result;
					error = null;
				}
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception ex2)
			{
				if (!token.IsCancellationRequested)
				{
					error = ex2.Message;
					Plugin.Log.Warning("[EchoGlam] Gallery browse failed: " + ex2.Message, Array.Empty<object>());
				}
			}
			finally
			{
				if (!token.IsCancellationRequested)
				{
					loading = false;
				}
			}
		}, token.Token);
	}

	private void Open(string id, Action? back = null)
	{
		detail = null;
		detailError = null;
		detailLoading = true;
		detailImage = 0;
		returnTo = back;
		string owner = plugin.Configuration.EnsureOwnerKey();
		Task.Run(async delegate
		{
			try
			{
				GlamourDetail result = await GalleryClient.DetailAsync(id, owner, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				if (result == null)
				{
					detailError = "It isn't on the board any more.";
					Refresh();
				}
				else
				{
					detail = result;
				}
			}
			catch (Exception ex)
			{
				detailError = ex.Message;
				Plugin.Log.Warning("[EchoGlam] Gallery detail failed: " + ex.Message, Array.Empty<object>());
			}
			finally
			{
				detailLoading = false;
			}
		});
	}

	private void Close()
	{
		detail = null;
		detailError = null;
		detailLoading = false;
		detailImage = 0;
		Action? action = returnTo;
		returnTo = null;
		action?.Invoke();
	}
}
