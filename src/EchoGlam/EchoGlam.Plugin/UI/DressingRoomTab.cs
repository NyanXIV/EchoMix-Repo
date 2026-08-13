using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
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
using EchoGlam.UI.Controls;

namespace EchoGlam.UI;

public sealed class DressingRoomTab
{
	private enum RightPane
	{
		Items,
		Outfits,
		Appearance
	}

	private readonly Plugin plugin;

	private GlamSlot selectedSlot = GlamSlot.Body;

	private string search = string.Empty;

	private uint? selectedJob;

	private bool ownedOnly;

	private byte stickyStain0;

	private byte stickyStain1;

	private GlamSlot? dyeOpenFor;

	private RightPane pane;

	private readonly AppearanceEditor appearance;

	private string outfitName = string.Empty;

	private bool saveAppearance;

	private string outfitSearch = string.Empty;

	private bool outfitsByDate;

	private string? pendingDelete;

	private const float SlotColumnDesign = 210f;

	private const float CellIconDesign = 46f;

	private const float CellDesign = 54f;

	private const float CellGapDesign = 6f;

	private float itemScroll;

	private float? restoreItemScroll;

	private const string JobPopupId = "##echoglamjobs";

	private string dyeSearch = string.Empty;

	private ItemCatalogue Items => plugin.Items;

	private DyeCatalogue Dyes => plugin.Dyes;

	private Wardrobe Wardrobe => plugin.Wardrobe;

	private (byte Stain0, byte Stain1) StainsFor(GlamItem item)
	{
		return (Stain0: (byte)((item.DyeChannels >= 1) ? stickyStain0 : 0), Stain1: (byte)((item.DyeChannels >= 2) ? stickyStain1 : 0));
	}

	public DressingRoomTab(Plugin plugin)
	{
		this.plugin = plugin;
		appearance = new AppearanceEditor(plugin);
	}

	public void Draw()
	{
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		plugin.EnsureCatalogues();
		if (!Items.Ready || !Dyes.Ready)
		{
			DrawBuilding();
			return;
		}
		DrawToolbar();
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		Vector2 available = ImGui.GetContentRegionAvail();
		float slotWidth = 210f * scale;
		if (ImGui.BeginChild(ImU8String.op_Implicit("##slots"), new Vector2(slotWidth, available.Y), false, (ImGuiWindowFlags)0))
		{
			DrawSlotList();
		}
		ImGui.EndChild();
		ImGui.SameLine(0f, 10f * scale);
		if (ImGui.BeginChild(ImU8String.op_Implicit("##picker"), new Vector2(0f, available.Y), false, (ImGuiWindowFlags)0))
		{
			switch (pane)
			{
			case RightPane.Outfits:
				DrawOutfits();
				break;
			case RightPane.Appearance:
				appearance.Draw();
				break;
			default:
				DrawPicker();
				break;
			}
		}
		ImGui.EndChild();
	}

	private void DrawOutfits()
	{
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_02eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_029e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0434: Unknown result type (might be due to invalid IL or missing references)
		//IL_0424: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		OutfitStore store = plugin.Outfits;
		Theme.SectionHeader("Save what you are wearing");
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		if (store.ReadOnly)
		{
			ImGui.TextColored(ref Theme.Bad, ImU8String.op_Implicit("outfits.json could not be read, so nothing will be saved."));
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Move or delete the file and reload the plugin."));
			ImGui.Dummy(new Vector2(0f, 6f * scale));
		}
		string trimmed = outfitName.Trim();
		bool replacing = trimmed.Length > 0 && store.Exists(trimmed);
		float saveWidth = EchoButton.ContentSize(replacing ? "Replace" : "Save").X;
		float gap = 8f * scale;
		ImGui.SetNextItemWidth(MathF.Max(120f * scale, ImGui.GetContentRegionAvail().X - saveWidth - gap));
		ImGui.InputTextWithHint(ImU8String.op_Implicit("##outfitname"), ImU8String.op_Implicit("Name this outfit..."), ref outfitName, 60, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		ImGui.SameLine(0f, gap);
		string label = (replacing ? "Replace" : "Save");
		Vector2 size = new Vector2(0f, 26f * scale);
		bool enabled = trimmed.Length > 0 && Wardrobe.Active && !store.ReadOnly;
		string tooltip = ((!Wardrobe.Active) ? "There is nothing on to save yet." : (replacing ? "An outfit with this name already exists and will be overwritten." : null));
		if (EchoButton.Draw("##outfitsave", label, size, null, null, null, selected: false, enabled, tooltip))
		{
			store.Save(trimmed, Wardrobe.Current, saveAppearance ? appearance.Draft : null);
			outfitName = string.Empty;
		}
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		EchoToggle.Draw("##saveappearance", "Include Appearance", ref saveAppearance, "Saves your face, hair and colours with the gear. Off means the outfit only changes what you are wearing and leaves your character's own look alone.");
		ImGui.Dummy(new Vector2(0f, 12f * scale));
		Theme.SectionHeader($"Saved ({store.Count})");
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		if (store.Count == 0)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Nothing saved yet."));
			return;
		}
		float sortWidth = EchoButton.ContentSize("Newest").X;
		ImGui.SetNextItemWidth(MathF.Max(120f * scale, ImGui.GetContentRegionAvail().X - sortWidth - gap));
		ImGui.InputTextWithHint(ImU8String.op_Implicit("##outfitsearch"), ImU8String.op_Implicit("Search outfits..."), ref outfitSearch, 60, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		ImGui.SameLine(0f, gap);
		string label2 = (outfitsByDate ? "Newest" : "A-Z");
		Vector2 size2 = new Vector2(0f, 26f * scale);
		enabled = outfitsByDate;
		tooltip = (outfitsByDate ? "Sorted by when they were saved." : "Sorted by name.");
		if (EchoButton.Draw("##outfitsort", label2, size2, null, null, null, enabled, enabled: true, tooltip))
		{
			outfitsByDate = !outfitsByDate;
		}
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		IEnumerable<Outfit> visible = store.All.AsEnumerable();
		if (!string.IsNullOrWhiteSpace(outfitSearch))
		{
			visible = visible.Where((Outfit o) => o.Name.Contains(outfitSearch, StringComparison.OrdinalIgnoreCase));
		}
		List<Outfit> list = (outfitsByDate ? visible.OrderByDescending((Outfit o) => o.SavedAtUtc).ToList() : visible.ToList());
		if (list.Count == 0)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("No outfit matches that."));
			return;
		}
		if (ImGui.BeginChild(ImU8String.op_Implicit("##outfitlist"), ImGui.GetContentRegionAvail(), false, (ImGuiWindowFlags)0))
		{
			foreach (Outfit outfit in list)
			{
				DrawOutfitRow(outfit);
			}
		}
		ImGui.EndChild();
	}

	private void DrawOutfitRow(Outfit outfit)
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0375: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a2: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float rowHeight = 34f * scale;
		float gap = 6f * scale;
		float iconWidth = 26f * scale;
		Vector2 origin = ImGui.GetCursorScreenPos();
		float width = ImGui.GetContentRegionAvail().X;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		bool armed = pendingDelete == outfit.Name;
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(5, 1);
		((ImU8String)(ref val)).AppendLiteral("##row");
		((ImU8String)(ref val)).AppendFormatted<string>(outfit.Name);
		ImGui.InvisibleButton(val, new Vector2(width, rowHeight), (ImGuiButtonFlags)1);
		bool hovered = ImGui.IsItemHovered();
		ImGui.SetItemAllowOverlap();
		if (hovered || armed)
		{
			((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(width, rowHeight), ImGui.GetColorU32(armed ? new Vector4(Theme.Bad.X, Theme.Bad.Y, Theme.Bad.Z, 0.18f) : Theme.Tinted(0.12f)), 6f * scale);
		}
		float buttonY = origin.Y + (rowHeight - 24f * scale) / 2f;
		bool overButton = false;
		float x = origin.X + width - iconWidth;
		if (armed)
		{
			ImGui.SetCursorScreenPos(new Vector2(x, buttonY));
			if (EchoButton.BareIcon("##cancel" + outfit.Name, plugin.Fonts.Icon, (FontAwesomeIcon)61453, iconWidth, "Keep it."))
			{
				pendingDelete = null;
			}
			overButton |= ImGui.IsItemHovered();
			x -= iconWidth + gap;
			ImGui.SetCursorScreenPos(new Vector2(x, buttonY));
			if (EchoButton.BareIcon("##confirm" + outfit.Name, plugin.Fonts.Icon, (FontAwesomeIcon)61452, iconWidth, "Delete it for good.", selected: false, Theme.Bad))
			{
				plugin.Outfits.Delete(outfit.Name);
				pendingDelete = null;
			}
			overButton |= ImGui.IsItemHovered();
		}
		else
		{
			ImGui.SetCursorScreenPos(new Vector2(x, buttonY));
			if (EchoButton.BareIcon("##del" + outfit.Name, plugin.Fonts.Icon, (FontAwesomeIcon)62189, iconWidth, "Delete this outfit.", selected: false, Theme.Bad))
			{
				pendingDelete = outfit.Name;
			}
			overButton |= ImGui.IsItemHovered();
			float wearWidth = EchoButton.ContentSize("Wear").X;
			x -= wearWidth + gap;
			ImGui.SetCursorScreenPos(new Vector2(x, buttonY));
			if (EchoButton.Draw("##wear" + outfit.Name, "Wear", new Vector2(0f, 24f * scale), null, null, null, selected: false, enabled: true, "Put this outfit on."))
			{
				WearOutfit(outfit);
			}
			overButton |= ImGui.IsItemHovered();
		}
		float labelWidth = MathF.Max(30f * scale, x - origin.X - gap);
		float textY = origin.Y + (rowHeight - ImGui.GetTextLineHeight()) / 2f;
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(origin.X + 8f * scale, textY), ImGui.GetColorU32(armed ? Theme.Bad : Theme.Text), ImU8String.op_Implicit(UiHelpers.Truncate(armed ? ("Delete \"" + outfit.Name + "\"?") : outfit.Name, labelWidth - 8f * scale)));
		if (!armed && outfit.HasAppearance)
		{
			using (plugin.Fonts.Icon.PushSafe())
			{
				UiHelpers.DrawScaledIcon(drawList, (FontAwesomeIcon)61447, new Vector2(origin.X + labelWidth - 10f * scale, origin.Y + rowHeight / 2f), ImGui.GetColorU32(Theme.TextDim));
			}
		}
		if (hovered && !overButton)
		{
			UiHelpers.WrappedTooltip($"{outfit.Slots.Count} slot{((outfit.Slots.Count == 1) ? "" : "s")}" + (outfit.HasAppearance ? ", with appearance" : ", gear only") + $"\nSaved {outfit.SavedAtUtc.ToLocalTime():d MMM yyyy, HH:mm}");
		}
		ImGui.SetCursorScreenPos(new Vector2(origin.X, origin.Y + rowHeight + 2f * scale));
	}

	private void WearOutfit(Outfit outfit)
	{
		Wardrobe.Wear(outfit.ToLook());
		CustomizeSet set = outfit.ToAppearance();
		if (set != null)
		{
			Wardrobe.SetAppearance(set);
			appearance.Invalidate();
		}
	}

	private void DrawBuilding()
	{
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		ImGui.Dummy(new Vector2(0f, 40f * scale));
		Theme.SectionHeader("Reading the game's item list");
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Every wearable item in the game, straight from its own data. This happens once."));
	}

	private void DrawToolbar()
	{
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float buttonHeight = 26f * scale;
		Vector2 size = new Vector2(0f, buttonHeight);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)62186;
		bool active = Wardrobe.Active;
		if (EchoButton.Draw("##revertall", "Revert All", size, null, icon, icon2, selected: false, active, "Puts your real gear and appearance back."))
		{
			Wardrobe.RevertAll();
			appearance.Invalidate();
		}
		ImGui.SameLine(0f, 8f * scale);
		Vector2 size2 = new Vector2(0f, buttonHeight);
		icon = plugin.Fonts.Icon;
		icon2 = (FontAwesomeIcon)61539;
		if (EchoButton.Draw("##copyworn", "Load Current", size2, null, icon, icon2, selected: false, enabled: true, "Fills the slots with what you are wearing right now, glamour plates and dyes included, so you can edit from there."))
		{
			Dictionary<GlamSlot, GlamEntry> current = Wardrobe.CaptureWorn();
			if (current.Count > 0)
			{
				Wardrobe.Wear(current);
			}
		}
		ImGui.SameLine(0f, 10f * scale);
		int worn = Wardrobe.Current.Count;
		ImGui.AlignTextToFramePadding();
		if (Wardrobe.Active)
		{
			Vector4 accent = Theme.Accent;
			ImGui.TextColored(ref accent, ImU8String.op_Implicit((worn == 1) ? "1 slot glamoured" : $"{worn} slots glamoured"));
		}
		else
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Wearing your own gear."));
		}
		ImGui.SameLine(0f, 0f);
		string note = "Only you see this.";
		float noteWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(note), false, -1f).X;
		ImGui.SameLine(ImGui.GetContentRegionAvail().X - noteWidth + ImGui.GetCursorPosX() - ImGui.GetCursorPosX());
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, ImGui.GetContentRegionAvail().X - noteWidth));
		ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit(note));
		if (ImGui.IsItemHovered())
		{
			UiHelpers.WrappedTooltip("EchoGlam changes what your own client draws. Other players still see the gear you actually have equipped.");
		}
	}

	private void DrawSlotList()
	{
		float scale = UiHelpers.Scale;
		Theme.SectionHeader("Slots");
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		GlamSlot[] all = GlamSlots.All;
		foreach (GlamSlot slot in all)
		{
			DrawSlotRow(slot);
		}
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		DrawPaneRow(RightPane.Outfits, (FontAwesomeIcon)61486, "Outfits", (plugin.Outfits.Count == 0) ? "None saved" : $"{plugin.Outfits.Count} saved", highlight: false);
		DrawPaneRow(RightPane.Appearance, (FontAwesomeIcon)61447, "Appearance", Wardrobe.HasAppearanceOverride ? "Changed" : "—", Wardrobe.HasAppearanceOverride);
	}

	private void DrawPaneRow(RightPane target, FontAwesomeIcon icon, string label, string detail, bool highlight)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float iconSize = 30f * scale;
		float rowHeight = iconSize + 8f * scale;
		Vector2 origin = ImGui.GetCursorScreenPos();
		float width = ImGui.GetContentRegionAvail().X;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		bool selected = pane == target;
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(6, 1);
		((ImU8String)(ref val)).AppendLiteral("##pane");
		((ImU8String)(ref val)).AppendFormatted<RightPane>(target);
		if (ImGui.InvisibleButton(val, new Vector2(width, rowHeight), (ImGuiButtonFlags)1))
		{
			pane = target;
			pendingDelete = null;
		}
		bool hovered = ImGui.IsItemHovered();
		if (selected || hovered)
		{
			((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(width, rowHeight), ImGui.GetColorU32(Theme.Tinted(selected ? 0.24f : 0.12f)), 6f * scale);
		}
		if (selected)
		{
			((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(3f * scale, rowHeight), ImGui.GetColorU32(Theme.Accent), 1.5f * scale);
		}
		Vector2 iconCentre = origin + new Vector2(10f * scale + iconSize / 2f, rowHeight / 2f);
		using (plugin.Fonts.Icon.PushSafe())
		{
			UiHelpers.DrawScaledIcon(drawList, icon, iconCentre, ImGui.GetColorU32(highlight ? Theme.Accent : Theme.TextDim));
		}
		float textX = origin.X + 10f * scale + iconSize + 8f * scale;
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(textX, origin.Y + 4f * scale), ImGui.GetColorU32(highlight ? Theme.Accent : Theme.TextDim), ImU8String.op_Implicit(label));
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(textX, origin.Y + 4f * scale + ImGui.GetTextLineHeight()), ImGui.GetColorU32(highlight ? Theme.Text : Theme.TextDisabled), ImU8String.op_Implicit(detail));
	}

	private void DrawSlotRow(GlamSlot slot)
	{
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_0293: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float iconSize = 30f * scale;
		float rowHeight = iconSize + 8f * scale;
		GlamEntry? entry = Wardrobe.EntryFor(slot);
		GlamItem glamItem;
		if (entry.HasValue)
		{
			GlamEntry e = entry.GetValueOrDefault();
			glamItem = Items.Resolve(e.ItemId);
		}
		else
		{
			glamItem = GlamItem.None;
		}
		GlamItem item = glamItem;
		bool overridden = entry.HasValue;
		Vector2 origin = ImGui.GetCursorScreenPos();
		float width = ImGui.GetContentRegionAvail().X;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(6, 1);
		((ImU8String)(ref val)).AppendLiteral("##slot");
		((ImU8String)(ref val)).AppendFormatted<GlamSlot>(slot);
		bool num = ImGui.InvisibleButton(val, new Vector2(width, rowHeight), (ImGuiButtonFlags)1);
		bool hovered = ImGui.IsItemHovered();
		bool selected = slot == selectedSlot;
		if (num)
		{
			selectedSlot = slot;
			search = string.Empty;
			pane = RightPane.Items;
			pendingDelete = null;
		}
		if (hovered && overridden && !item.IsNone && ImGui.IsMouseClicked((ImGuiMouseButton)1))
		{
			Wardrobe.Set(slot, 0u, 0, 0);
		}
		if (hovered && overridden)
		{
			UiHelpers.WrappedTooltip(item.IsNone ? "Hidden\n\nSelect the slot and press Restore to show your real gear again." : (item.Name + "\n\nRight-click to take it off."));
		}
		if (selected || hovered)
		{
			((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(width, rowHeight), ImGui.GetColorU32(Theme.Tinted(selected ? 0.24f : 0.12f)), 6f * scale);
		}
		if (selected)
		{
			((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(3f * scale, rowHeight), ImGui.GetColorU32(Theme.Accent), 1.5f * scale);
		}
		Vector2 iconMin = origin + new Vector2(10f * scale, 4f * scale);
		DrawItemIcon(drawList, item, iconMin, iconSize);
		float textX = iconMin.X + iconSize + 8f * scale;
		Vector4 labelColour = (overridden ? Theme.Accent : Theme.TextDim);
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(textX, origin.Y + 4f * scale), ImGui.GetColorU32(labelColour), ImU8String.op_Implicit(slot.Label()));
		string name = ((!overridden) ? "—" : (item.IsNone ? "Hidden" : item.Name));
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(textX, origin.Y + 4f * scale + ImGui.GetTextLineHeight()), ImGui.GetColorU32(overridden ? Theme.Text : Theme.TextDisabled), ImU8String.op_Implicit(UiHelpers.Truncate(name, width - (textX - origin.X) - 8f * scale)));
	}

	private void DrawPicker()
	{
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		Theme.SectionHeader(selectedSlot.Label());
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		GlamEntry? dyed = Wardrobe.EntryFor(selectedSlot);
		if (dyeOpenFor == selectedSlot && (!dyed.HasValue || !Items.Resolve(dyed.Value.ItemId).IsDyeable))
		{
			CloseDye();
		}
		bool showingDye = dyeOpenFor == selectedSlot;
		DrawSlotActions(showingDye);
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		if (showingDye)
		{
			ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X);
			ImGui.InputTextWithHint(ImU8String.op_Implicit("##dyesearch"), ImU8String.op_Implicit("Search dyes..."), ref dyeSearch, 40, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			ImGui.Dummy(new Vector2(0f, 6f * scale));
		}
		else
		{
			ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X);
			ImGui.InputTextWithHint(ImU8String.op_Implicit("##search"), ImU8String.op_Implicit("Search this slot..."), ref search, 100, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			if (selectedSlot.IsWeapon())
			{
				ImGui.Dummy(new Vector2(0f, 4f * scale));
				ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Your current job's weapons only. Changing job clears this slot."));
			}
			ImGui.Dummy(new Vector2(0f, 6f * scale));
		}
		if (ImGui.BeginChild(ImU8String.op_Implicit("##pickerscroll"), ImGui.GetContentRegionAvail(), false, (ImGuiWindowFlags)0))
		{
			if (showingDye)
			{
				DrawDyeGrid();
			}
			else
			{
				float? num = restoreItemScroll;
				if (num.HasValue)
				{
					float scroll = num.GetValueOrDefault();
					ImGui.SetScrollY(scroll);
					restoreItemScroll = null;
				}
				DrawItemGrid();
				itemScroll = ImGui.GetScrollY();
			}
		}
		ImGui.EndChild();
	}

	private void OpenDye(GlamSlot slot)
	{
		restoreItemScroll = null;
		dyeOpenFor = slot;
	}

	private void CloseDye()
	{
		dyeOpenFor = null;
		restoreItemScroll = itemScroll;
	}

	private void DrawSlotActions(bool showingDye)
	{
		float scale = UiHelpers.Scale;
		float height = 24f * scale;
		GlamEntry? entry = Wardrobe.EntryFor(selectedSlot);
		GlamItem glamItem;
		if (entry.HasValue)
		{
			GlamEntry e = entry.GetValueOrDefault();
			glamItem = Items.Resolve(e.ItemId);
		}
		else
		{
			glamItem = GlamItem.None;
		}
		GlamItem item = glamItem;
		Vector2 size = new Vector2(0f, height);
		bool selected = entry.HasValue && entry.GetValueOrDefault().ItemId == 0;
		if (EchoButton.Draw("##hide", "Hide", size, null, null, null, selected, enabled: true, "Show nothing in this slot."))
		{
			Wardrobe.Set(selectedSlot, 0u, 0, 0);
		}
		ImGui.SameLine(0f, 6f * scale);
		Vector2 size2 = new Vector2(0f, height);
		selected = entry.HasValue;
		if (EchoButton.Draw("##restore", "Restore", size2, null, null, null, selected: false, selected, "Hand this slot back to the game and show your real gear."))
		{
			Wardrobe.Clear(selectedSlot);
		}
		if (entry.HasValue && item.IsDyeable)
		{
			ImGui.SameLine(0f, 6f * scale);
			bool open = dyeOpenFor == selectedSlot;
			string label = (open ? "Back to items" : "Dye");
			Vector2 size3 = new Vector2(0f, height);
			selected = open;
			if (EchoButton.Draw("##dye", label, size3, null, null, null, selected))
			{
				if (open)
				{
					CloseDye();
				}
				else
				{
					OpenDye(selectedSlot);
				}
			}
		}
		if (!showingDye)
		{
			if (!selectedSlot.IsWeapon())
			{
				DrawJobFilter(height);
			}
			DrawOwnedFilter(height);
		}
	}

	private void DrawOwnedFilter(float rowHeight)
	{
		float scale = UiHelpers.Scale;
		ImGui.SameLine(0f, 8f * scale);
		OwnedItems owned = plugin.Owned;
		Vector2 size = new Vector2(0f, rowHeight);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)62622;
		bool selected = ownedOnly;
		string tooltip = OwnedTooltip(owned);
		if (EchoButton.Draw("##ownedfilter", "Owned", size, null, icon, icon2, selected, enabled: true, tooltip))
		{
			ownedOnly = !ownedOnly;
		}
		if (EchoButton.RightClicked())
		{
			ownedOnly = false;
		}
	}

	private static string OwnedTooltip(OwnedItems owned)
	{
		IReadOnlyList<OwnedSourceRecord> sources = owned.Sources;
		if (sources.Count == 0)
		{
			return "Show only gear you can get at.\n\nNothing scanned yet - it fills in as you play, and reads your retainers, saddlebag, armoire and glamour dresser as you open them.";
		}
		List<string> lines = new List<string>
		{
			$"Showing only gear you can get at - {owned.Count} items.",
			string.Empty,
			"Read from:"
		};
		foreach (OwnedSourceRecord source in sources)
		{
			lines.Add("  " + source.Label + " - " + Ago(source.SeenUtc));
		}
		lines.Add(string.Empty);
		lines.Add("Retainers, the saddlebag, the armoire and the dresser are only readable while open, so anything missing is a container EchoGlam has not seen yet. Open it once and it is remembered.");
		lines.Add(string.Empty);
		lines.Add("Right-click to clear the filter.");
		return string.Join("\n", lines);
	}

	private static string Ago(DateTime utc)
	{
		TimeSpan span = DateTime.UtcNow - utc;
		if (span < TimeSpan.FromMinutes(2L))
		{
			return "just now";
		}
		if (span < TimeSpan.FromHours(1))
		{
			return $"{(int)span.TotalMinutes} minutes ago";
		}
		if (span < TimeSpan.FromDays(1))
		{
			return $"{(int)span.TotalHours} hours ago";
		}
		if (!(span < TimeSpan.FromDays(2)))
		{
			return $"{(int)span.TotalDays} days ago";
		}
		return "yesterday";
	}

	private void DrawJobFilter(float rowHeight)
	{
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		ImGui.SameLine(0f, 12f * scale);
		uint? num = selectedJob;
		JobInfo? jobInfo;
		if (num.HasValue)
		{
			uint id = num.GetValueOrDefault();
			jobInfo = JobList.Find(id);
		}
		else
		{
			jobInfo = null;
		}
		JobInfo? job = jobInfo;
		string label = ((!job.HasValue) ? "All jobs" : job.GetValueOrDefault().Abbreviation);
		Vector2 size = new Vector2(0f, rowHeight);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)61616;
		num = selectedJob;
		bool selected = num.HasValue;
		string tooltip = ((!job.HasValue) ? "Show only gear a particular job can wear." : ("Showing only gear " + job.GetValueOrDefault().Name + " can wear. Click to change, right-click to clear."));
		if (EchoButton.Draw("##jobfilter", label, size, null, icon, icon2, selected, enabled: true, tooltip))
		{
			ImGui.OpenPopup(ImU8String.op_Implicit("##echoglamjobs"), (ImGuiPopupFlags)0);
		}
		if (EchoButton.RightClicked())
		{
			selectedJob = null;
		}
		DrawJobPopup();
	}

	private void DrawJobPopup()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		if (!ImGui.BeginPopup(ImU8String.op_Implicit("##echoglamjobs"), (ImGuiWindowFlags)0))
		{
			return;
		}
		float scale = UiHelpers.Scale;
		float icon = 30f * scale;
		float gap = 4f * scale;
		float width = icon * (float)JobList.LargestGroupSize + gap * (float)(JobList.LargestGroupSize - 1);
		Theme.SectionHeader("Filter by job", 1.6f, width);
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		Vector2 size = new Vector2(width, 24f * scale);
		uint? num = selectedJob;
		bool selected = !num.HasValue;
		if (EchoButton.Draw("##joball", "All jobs", size, null, null, null, selected))
		{
			selectedJob = null;
			ImGui.CloseCurrentPopup();
		}
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		JobGroup[] groups = JobList.Groups;
		foreach (JobGroup group in groups)
		{
			ImGui.Dummy(new Vector2(0f, 8f * scale));
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(JobList.GroupLabel(group)));
			ImGui.Dummy(new Vector2(0f, 2f * scale));
			bool first = true;
			foreach (JobInfo job in JobList.InGroup(group))
			{
				if (!first)
				{
					ImGui.SameLine(0f, gap);
				}
				first = false;
				DrawJobButton(drawList, job, icon);
			}
		}
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		ImGui.EndPopup();
	}

	private void DrawJobButton(ImDrawListPtr drawList, JobInfo job, float size)
	{
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		Vector2 origin = ImGui.GetCursorScreenPos();
		bool selected = selectedJob == job.Id;
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(5, 1);
		((ImU8String)(ref val)).AppendLiteral("##job");
		((ImU8String)(ref val)).AppendFormatted<uint>(job.Id);
		bool num = ImGui.InvisibleButton(val, new Vector2(size, size), (ImGuiButtonFlags)1);
		bool hovered = ImGui.IsItemHovered();
		if (num)
		{
			selectedJob = job.Id;
			ImGui.CloseCurrentPopup();
		}
		if (hovered)
		{
			UiHelpers.WrappedTooltip(job.Name + " (" + job.Abbreviation + ")");
		}
		if (selected || hovered)
		{
			((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(size, size), ImGui.GetColorU32(Theme.Tinted(selected ? 0.32f : 0.16f)), 5f * scale);
		}
		ITextureProvider textureProvider = Plugin.TextureProvider;
		GameIconLookup val2 = new GameIconLookup(job.IconId, false, true, (ClientLanguage?)null);
		IDalamudTextureWrap texture = textureProvider.GetFromGameIcon(ref val2).GetWrapOrDefault((IDalamudTextureWrap)null);
		if (texture != null)
		{
			float inset = 2f * scale;
			((ImDrawListPtr)(ref drawList)).AddImage(texture.Handle, origin + new Vector2(inset, inset), origin + new Vector2(size - inset, size - inset), Vector2.Zero, Vector2.One, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, selected ? 1f : (hovered ? 0.9f : 0.6f))));
		}
		if (selected)
		{
			((ImDrawListPtr)(ref drawList)).AddRect(origin, origin + new Vector2(size, size), ImGui.GetColorU32(Theme.Accent), 5f * scale, (ImDrawFlags)0, 2f * scale);
		}
	}

	private void DrawItemGrid()
	{
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float cell = 54f * scale;
		float gap = 6f * scale;
		float iconSize = 46f * scale;
		List<GlamItem> matches = Matches();
		if (matches.Count == 0)
		{
			object obj;
			if (search.Length <= 0)
			{
				if (!ownedOnly || plugin.Owned.Ready)
				{
					if (!ownedOnly)
					{
						uint? num = selectedJob;
						obj = (num.HasValue ? "Nothing in this slot is equippable by that job." : "Nothing your character can wear fits this slot.");
					}
					else
					{
						obj = "Nothing you can get at fits this slot. Anything in a retainer or container EchoGlam has not seen yet is missing until you open it once.";
					}
				}
				else
				{
					obj = "Nothing scanned yet. Your inventory and armoury are read automatically; open a retainer, your saddlebag, the armoire or the glamour dresser once and their contents are remembered.";
				}
			}
			else
			{
				obj = "Nothing here matches that search.";
			}
			string reason = (string)obj;
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(reason));
			return;
		}
		float available = ImGui.GetContentRegionAvail().X;
		int columns = Math.Max(1, (int)((available + gap) / (cell + gap)));
		int rows = (matches.Count + columns - 1) / columns;
		uint currentId = (uint)(((int?)Wardrobe.EntryFor(selectedSlot)?.ItemId) ?? (-1));
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float rowHeight = cell + ImGui.GetTextLineHeight() + gap;
		ImGuiListClipper clipper = default(ImGuiListClipper);
		((ImGuiListClipper)(ref clipper)).Begin(rows, rowHeight);
		while (((ImGuiListClipper)(ref clipper)).Step())
		{
			for (int row = clipper.DisplayStart; row < clipper.DisplayEnd; row++)
			{
				for (int column = 0; column < columns; column++)
				{
					int index = row * columns + column;
					if (index >= matches.Count)
					{
						break;
					}
					if (column > 0)
					{
						ImGui.SameLine(0f, gap);
					}
					DrawItemCell(drawList, matches[index], cell, iconSize, currentId);
				}
			}
		}
		((ImGuiListClipper)(ref clipper)).End();
	}

	private void DrawItemCell(ImDrawListPtr drawList, GlamItem item, float cell, float iconSize, uint currentId)
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		Vector2 origin = ImGui.GetCursorScreenPos();
		bool selected = item.ItemId == currentId;
		ImGui.BeginGroup();
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(6, 1);
		((ImU8String)(ref val)).AppendLiteral("##item");
		((ImU8String)(ref val)).AppendFormatted<uint>(item.ItemId);
		bool num = ImGui.InvisibleButton(val, new Vector2(cell, cell), (ImGuiButtonFlags)1);
		bool hovered = ImGui.IsItemHovered();
		if (num)
		{
			var (stain0, stain1) = StainsFor(item);
			Wardrobe.Set(selectedSlot, item.ItemId, stain0, stain1);
		}
		if (hovered && ImGui.IsMouseClicked((ImGuiMouseButton)1))
		{
			var (stain2, stain3) = StainsFor(item);
			Wardrobe.Set(selectedSlot, item.ItemId, stain2, stain3);
			if (item.IsDyeable)
			{
				OpenDye(selectedSlot);
			}
		}
		if (hovered)
		{
			UiHelpers.WrappedTooltip(item.IsDyeable ? (item.Name + "\n\nRight-click to wear it and pick its dyes.") : item.Name);
		}
		Vector4 body = (selected ? Theme.Tinted(0.3f) : (hovered ? Theme.Tinted(0.16f) : Theme.Panel));
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(cell, cell), ImGui.GetColorU32(body), 6f * scale);
		float inset = (cell - iconSize) / 2f;
		DrawItemIcon(drawList, item, origin + new Vector2(inset, inset), iconSize);
		if (selected)
		{
			((ImDrawListPtr)(ref drawList)).AddRect(origin, origin + new Vector2(cell, cell), ImGui.GetColorU32(Theme.Accent), 6f * scale, (ImDrawFlags)0, 2f * scale);
		}
		string label = UiHelpers.Truncate(item.Name, cell);
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(origin.X, origin.Y + cell + 2f * scale), ImGui.GetColorU32(selected ? Theme.Accent : Theme.TextDim), ImU8String.op_Implicit(label));
		ImGui.Dummy(new Vector2(cell, ImGui.GetTextLineHeight()));
		ImGui.EndGroup();
	}

	private void DrawDyeGrid()
	{
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_0335: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float swatch = 28f * scale;
		float gap = 5f * scale;
		GlamEntry? entry = Wardrobe.EntryFor(selectedSlot);
		if (!entry.HasValue)
		{
			return;
		}
		GlamEntry current = entry.GetValueOrDefault();
		GlamItem item = Items.Resolve(current.ItemId);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		string filter = dyeSearch.Trim();
		bool filtered = filter.Length > 0;
		ImU8String val2 = default(ImU8String);
		for (int channel = 0; channel < Math.Max(1, (int)item.DyeChannels); channel++)
		{
			Theme.SectionHeader((item.DyeChannels > 1) ? $"Dye channel {channel + 1}" : "Dye");
			ImGui.Dummy(new Vector2(0f, 4f * scale));
			byte active = ((channel == 0) ? current.Stain0 : current.Stain1);
			float available = ImGui.GetContentRegionAvail().X;
			int perRow = Math.Max(1, (int)((available + gap) / (swatch + gap)));
			int column = 0;
			int shown = 0;
			foreach (Dye dye in Dyes.Palette)
			{
				if (filtered && dye.Id != active && !dye.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				if (column > 0 && column % perRow != 0)
				{
					ImGui.SameLine(0f, gap);
				}
				Vector2 origin = ImGui.GetCursorScreenPos();
				ImU8String val = new ImU8String(6, 2);
				((ImU8String)(ref val)).AppendLiteral("##dye");
				((ImU8String)(ref val)).AppendFormatted<int>(channel);
				((ImU8String)(ref val)).AppendLiteral("_");
				((ImU8String)(ref val)).AppendFormatted<byte>(dye.Id);
				bool num = ImGui.InvisibleButton(val, new Vector2(swatch, swatch), (ImGuiButtonFlags)1);
				bool hovered = ImGui.IsItemHovered();
				if (num)
				{
					if (channel == 0)
					{
						Wardrobe.SetDye(selectedSlot, dye.Id, current.Stain1);
					}
					else
					{
						Wardrobe.SetDye(selectedSlot, current.Stain0, dye.Id);
					}
					if (channel == 0)
					{
						stickyStain0 = dye.Id;
					}
					else
					{
						stickyStain1 = dye.Id;
					}
				}
				if (hovered)
				{
					UiHelpers.WrappedTooltip(dye.Name);
				}
				((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(swatch, swatch), ImGui.GetColorU32(dye.Colour), 4f * scale);
				Vector4 ring = ((dye.Id == active) ? Theme.Accent : new Vector4(1f, 1f, 1f, hovered ? 0.55f : 0.15f));
				((ImDrawListPtr)(ref drawList)).AddRect(origin, origin + new Vector2(swatch, swatch), ImGui.GetColorU32(ring), 4f * scale, (ImDrawFlags)0, ((dye.Id == active) ? 2.5f : 1f) * scale);
				column++;
				shown++;
			}
			if (shown == 0)
			{
				((ImU8String)(ref val2))._002Ector(18, 1);
				((ImU8String)(ref val2)).AppendLiteral("No dye matches \"");
				((ImU8String)(ref val2)).AppendFormatted<string>(filter);
				((ImU8String)(ref val2)).AppendLiteral("\".");
				ImGui.TextColored(ref Theme.TextDim, val2);
			}
			ImGui.Dummy(new Vector2(0f, 10f * scale));
		}
	}

	private void DrawItemIcon(ImDrawListPtr drawList, GlamItem item, Vector2 min, float size, float alpha = 1f)
	{
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		Vector2 max = min + new Vector2(size, size);
		if (item.IsNone || item.IconId == 0)
		{
			((ImDrawListPtr)(ref drawList)).AddRect(min, max, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.1f * alpha)), 4f * UiHelpers.Scale, (ImDrawFlags)0, 1f * UiHelpers.Scale);
			return;
		}
		ITextureProvider textureProvider = Plugin.TextureProvider;
		GameIconLookup val = new GameIconLookup((uint)item.IconId, false, true, (ClientLanguage?)null);
		IDalamudTextureWrap texture = textureProvider.GetFromGameIcon(ref val).GetWrapOrDefault((IDalamudTextureWrap)null);
		if (texture != null)
		{
			((ImDrawListPtr)(ref drawList)).AddImage(texture.Handle, min, max, Vector2.Zero, Vector2.One, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, alpha)));
		}
	}

	private List<GlamItem> Matches()
	{
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		IEnumerable<GlamItem> items = Items.ForSlot(selectedSlot);
		items = items.Where(plugin.CanWear);
		if (selectedSlot.IsWeapon())
		{
			IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
			uint current = ((localPlayer != null) ? ((ICharacter)localPlayer).ClassJob.RowId : 0u);
			if (current != 0)
			{
				items = items.Where((GlamItem i) => i.UsableBy(current));
			}
		}
		else
		{
			uint? num = selectedJob;
			if (num.HasValue)
			{
				uint job = num.GetValueOrDefault();
				items = items.Where((GlamItem i) => i.UsableBy(job));
			}
		}
		if (ownedOnly)
		{
			items = items.Where((GlamItem i) => i.IsNone || plugin.Owned.Contains(i.ItemId));
		}
		if (!string.IsNullOrWhiteSpace(search))
		{
			items = items.Where((GlamItem i) => i.Name.Contains(search, StringComparison.OrdinalIgnoreCase));
		}
		return items.ToList();
	}
}
