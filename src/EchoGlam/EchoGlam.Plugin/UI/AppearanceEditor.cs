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
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoGlam.UI;

public sealed class AppearanceEditor
{
	private readonly Plugin plugin;

	private CustomizeSet? draft;

	private bool dirty;

	private long lastEditTick;

	private const long ApplyDelayMs = 300L;

	private const float TwoColumnMinDesign = 780f;

	private float columnWidth;

	private float contentWidth;

	private const float BlockPadX = 14f;

	private const float BlockPadY = 13f;

	private const float BlockGap = 11f;

	private const float RowGap = 13f;

	private const float LabelGap = 6f;

	private Vector2 blockOrigin;

	private float blockWidth;

	private const float ToggleWidth = 38f;

	private const float OptionIconDesign = 50f;

	private const float SwatchDesign = 26f;

	private static readonly (byte Value, string Name)[] GenderNames = new(byte, string)[2]
	{
		(0, "Masculine"),
		(1, "Feminine")
	};

	private Wardrobe Wardrobe => plugin.Wardrobe;

	public CustomizeSet? Draft => draft;

	public AppearanceEditor(Plugin plugin)
	{
		this.plugin = plugin;
	}

	public void Invalidate()
	{
		draft = null;
	}

	public void Draw()
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		if (!Appearance.LayoutTrusted)
		{
			DrawLayoutFailure();
			return;
		}
		IPlayerCharacter player = Plugin.ObjectTable.LocalPlayer;
		if (player == null)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("No character loaded."));
			return;
		}
		if (draft == null)
		{
			draft = new CustomizeSet(((ICharacter)player).Customize.ToArray());
		}
		CommitIfSettled();
		DrawHeader();
		if (draft != null)
		{
			ImGui.Dummy(new Vector2(0f, 8f * scale));
			DrawBlocks();
		}
	}

	private void DrawBlocks()
	{
		float scale = UiHelpers.Scale;
		float available = ImGui.GetContentRegionAvail().X;
		float gap = 10f * scale;
		if (available < 780f * scale)
		{
			columnWidth = available;
			DrawTallBlocks();
			DrawCompactBlocks();
			return;
		}
		columnWidth = (available - gap) / 2f;
		float cursorPosX = ImGui.GetCursorPosX();
		float startY = ImGui.GetCursorPosY();
		ImGui.BeginGroup();
		DrawTallBlocks();
		ImGui.EndGroup();
		float leftBottom = ImGui.GetCursorPosY();
		ImGui.SetCursorPos(new Vector2(cursorPosX + columnWidth + gap, startY));
		ImGui.BeginGroup();
		DrawCompactBlocks();
		ImGui.EndGroup();
		ImGui.SetCursorPos(new Vector2(cursorPosX, MathF.Max(leftBottom, ImGui.GetCursorPosY())));
	}

	private void DrawTallBlocks()
	{
		IReadOnlyList<CharaMakeMenu> menus = Menus();
		DrawIdentityBlock();
		DrawSkinBlock();
		DrawHairBlock(menus);
		DrawEyesBlock(menus);
	}

	private void DrawCompactBlocks()
	{
		IReadOnlyList<CharaMakeMenu> menus = Menus();
		DrawFaceBlock(menus);
		DrawMouthBlock(menus);
		DrawFeaturesBlock(menus);
		DrawFacePaintBlock(menus);
		DrawBodyBlock(menus);
	}

	private void BeginBlock(string title)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		blockOrigin = ImGui.GetCursorScreenPos();
		blockWidth = columnWidth;
		contentWidth = MathF.Max(40f * scale, blockWidth - 28f * scale);
		((ImDrawListPtr)(ref drawList)).ChannelsSplit(2);
		((ImDrawListPtr)(ref drawList)).ChannelsSetCurrent(1);
		ImGui.BeginGroup();
		ImGui.Dummy(new Vector2(blockWidth, 13f * scale));
		ImGui.Indent(14f * scale);
		DrawBlockTitle(title);
	}

	private void DrawBlockTitle(string title)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		float lineHeight = ImGui.GetTextLineHeight();
		float tickWidth = 3f * scale;
		float tickTop = origin.Y + lineHeight * 0.16f;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(origin.X, tickTop), new Vector2(origin.X + tickWidth, tickTop + lineHeight * 0.68f), ImGui.GetColorU32(Theme.Accent), 1.5f * scale);
		float x = origin.X + tickWidth + 8f * scale;
		uint colour = ImGui.GetColorU32(Theme.Text);
		float tracking = 1.4f * scale;
		string text = title.ToUpperInvariant();
		for (int i = 0; i < text.Length; i++)
		{
			string glyph = text[i].ToString();
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x, origin.Y), colour, ImU8String.op_Implicit(glyph));
			x += ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f).X + tracking;
		}
		ImGui.Dummy(new Vector2(0f, lineHeight + 13f * scale));
	}

	private void EndBlock()
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		ImGui.Unindent(14f * scale);
		ImGui.Dummy(new Vector2(0f, 13f * scale));
		ImGui.EndGroup();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float height = ImGui.GetItemRectMax().Y - blockOrigin.Y;
		Vector2 max = blockOrigin + new Vector2(blockWidth, height);
		float rounding = 8f * scale;
		((ImDrawListPtr)(ref drawList)).ChannelsSetCurrent(0);
		for (int i = 3; i >= 1; i--)
		{
			Vector2 offset = new Vector2(0f, (float)i * 1.5f * scale);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(blockOrigin + offset, max + offset, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.045f * (float)i)), rounding);
		}
		((ImDrawListPtr)(ref drawList)).AddRectFilled(blockOrigin, max, ImGui.GetColorU32(Theme.Panel), rounding);
		((ImDrawListPtr)(ref drawList)).AddRect(blockOrigin, max, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.055f)), rounding, (ImDrawFlags)0, 1f * scale);
		((ImDrawListPtr)(ref drawList)).ChannelsMerge();
		ImGui.Dummy(new Vector2(0f, 11f * scale));
	}

	private void DrawIdentityBlock()
	{
		BeginBlock("Who you are");
		CustomizeSet set = draft;
		if (DrawCombo("Race", RaceNames(), set[CustomizeIndex.Race], out var race))
		{
			set[CustomizeIndex.Race] = race;
			set[CustomizeIndex.Tribe] = (byte)((race - 1) * 2 + 1);
			Touch();
		}
		if (DrawCombo("Clan", TribeNamesFor(set[CustomizeIndex.Race]), set[CustomizeIndex.Tribe], out var tribe))
		{
			set[CustomizeIndex.Tribe] = tribe;
			Touch();
		}
		if (DrawCombo("Gender", GenderNames, set[CustomizeIndex.Sex], out var sex))
		{
			set[CustomizeIndex.Sex] = sex;
			Touch();
		}
		EndBlock();
	}

	private void DrawSkinBlock()
	{
		BeginBlock("Skin");
		DrawColour("Skin Colour", CustomizeIndex.SkinColour);
		EndBlock();
	}

	private void DrawHairBlock(IReadOnlyList<CharaMakeMenu> menus)
	{
		BeginBlock("Hair");
		DrawMenu(menus, CustomizeIndex.Hair, "Style");
		DrawColour("Colour", CustomizeIndex.HairColour);
		CustomizeSet? customizeSet = draft;
		DrawToggleRow("Highlights", CustomizeIndex.HasHighlights);
		if ((customizeSet[CustomizeIndex.HasHighlights] & 0x80) != 0)
		{
			DrawColour("Highlight Colour", CustomizeIndex.HighlightsColour);
		}
		EndBlock();
	}

	private void DrawEyesBlock(IReadOnlyList<CharaMakeMenu> menus)
	{
		BeginBlock("Eyes");
		DrawMenu(menus, CustomizeIndex.EyeShape, "Shape");
		DrawToggleRow("Small Iris", CustomizeIndex.EyeShape);
		DrawMenu(menus, CustomizeIndex.Eyebrows, "Eyebrows");
		DrawColour("Right Eye", CustomizeIndex.EyeColourRight);
		DrawColour("Left Eye", CustomizeIndex.EyeColourLeft);
		EndBlock();
	}

	private void DrawFaceBlock(IReadOnlyList<CharaMakeMenu> menus)
	{
		BeginBlock("Face");
		DrawMenu(menus, CustomizeIndex.Face, "Shape");
		DrawMenu(menus, CustomizeIndex.Nose, "Nose");
		DrawMenu(menus, CustomizeIndex.Jaw, "Jaw");
		EndBlock();
	}

	private void DrawMouthBlock(IReadOnlyList<CharaMakeMenu> menus)
	{
		BeginBlock("Mouth");
		DrawMenu(menus, CustomizeIndex.Mouth, "Shape");
		DrawColour("Lip Colour", CustomizeIndex.LipColour);
		EndBlock();
	}

	private void DrawFacePaintBlock(IReadOnlyList<CharaMakeMenu> menus)
	{
		BeginBlock("Face Paint");
		DrawMenu(menus, CustomizeIndex.Facepaint, "Design");
		DrawColour("Colour", CustomizeIndex.FacepaintColour);
		EndBlock();
	}

	private void DrawFeaturesBlock(IReadOnlyList<CharaMakeMenu> menus)
	{
		BeginBlock("Facial Features");
		int featureCount = CharaMake.FacialFeatureCount(menus);
		for (int bit = 0; bit < featureCount; bit++)
		{
			DrawBitRow((bit == featureCount - 1) ? "Legacy Tattoo" : $"Feature {bit + 1}", CustomizeIndex.FacialFeatures, bit);
		}
		DrawColour("Colour", CustomizeIndex.FacialFeatureColour);
		EndBlock();
	}

	private void DrawBodyBlock(IReadOnlyList<CharaMakeMenu> menus)
	{
		BeginBlock("Build");
		DrawSlider(menus, CustomizeIndex.Height, "Height");
		DrawSlider(menus, CustomizeIndex.BodyType, "Muscle");
		DrawSlider(menus, CustomizeIndex.RaceFeatureSize, "Ear / Tail Size");
		DrawMenu(menus, CustomizeIndex.RaceFeatureType, "Ear / Tail Shape");
		DrawSlider(menus, CustomizeIndex.BustSize, "Bust");
		EndBlock();
	}

	private void DrawSlider(IReadOnlyList<CharaMakeMenu> menus, CustomizeIndex index, string label)
	{
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		CustomizeSet set = draft;
		CharaMakeMenu menu = CharaMake.Menu(menus, index);
		int max = (((object)menu != null && menu.Count > 1) ? (menu.Count - 1) : 255);
		int value = set[index];
		float cursorPosX = ImGui.GetCursorPosX();
		string reading = $"{value}";
		float readingWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(reading), false, -1f).X;
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(label));
		ImGui.SameLine(0f, 0f);
		ImGui.SetCursorPosX(cursorPosX + MathF.Max(0f, contentWidth - readingWidth));
		ImGui.TextColored(ref Theme.Text, ImU8String.op_Implicit(reading));
		ImGui.SetCursorPosX(cursorPosX);
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		ImGui.SetCursorPosX(cursorPosX);
		if (EchoSlider.DrawInt($"##slider{index}", ref value, 0, max, contentWidth, "{0:0}"))
		{
			set[index] = (byte)Math.Clamp(value, 0, 255);
			Touch();
		}
		ImGui.SetCursorPosX(cursorPosX);
		ImGui.Dummy(new Vector2(0f, 13f * scale));
	}

	private void DrawLayoutFailure()
	{
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		ImGui.Dummy(new Vector2(0f, 20f * scale));
		Theme.SectionHeader("Appearance editing is switched off");
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		ImGui.PushTextWrapPos(ImGui.GetContentRegionAvail().X);
		ImGui.TextColored(ref Theme.Bad, ImU8String.op_Implicit("The twenty-six bytes that describe a character no longer sit where EchoGlam expects."));
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		ImGui.TextUnformatted(ImU8String.op_Implicit("This is checked against the game on startup, and the check failed - most likely because a game update moved them. Editing anyway would mean writing to bytes whose meaning is unknown, which is a good way to break a character rather than a reduced feature, so the editor stays off until it is corrected. Your gear is unaffected."));
		ImGui.PopTextWrapPos();
	}

	private void DrawHeader()
	{
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float height = 26f * scale;
		Vector2 size = new Vector2(0f, height);
		IFontHandle icon = plugin.Fonts.Icon;
		FontAwesomeIcon? icon2 = (FontAwesomeIcon)62186;
		bool hasAppearanceOverride = Wardrobe.HasAppearanceOverride;
		if (EchoButton.Draw("##appearancereset", "Revert Appearance", size, null, icon, icon2, selected: false, hasAppearanceOverride, "Puts your own face back and leaves your gear alone. Revert All in the toolbar takes both."))
		{
			Wardrobe.ClearAppearance();
			draft = null;
			dirty = false;
		}
		ImGui.SameLine(0f, 10f * scale);
		ImGui.AlignTextToFramePadding();
		if (dirty)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Applying..."));
		}
		else if (Wardrobe.HasAppearanceOverride)
		{
			Vector4 accent = Theme.Accent;
			ImGui.TextColored(ref accent, ImU8String.op_Implicit("Appearance overridden."));
		}
		else
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Your own appearance."));
		}
	}

	private void CommitIfSettled()
	{
		if (dirty && draft != null && Environment.TickCount64 - lastEditTick >= 300)
		{
			dirty = false;
			Wardrobe.SetAppearance(draft);
		}
	}

	private void Touch()
	{
		dirty = true;
		lastEditTick = Environment.TickCount64;
	}

	private IReadOnlyList<CharaMakeMenu> Menus()
	{
		CustomizeSet set = draft;
		return CharaMake.For(set[CustomizeIndex.Race], set[CustomizeIndex.Tribe], set[CustomizeIndex.Sex]);
	}

	private void DrawMenu(IReadOnlyList<CharaMakeMenu> menus, CustomizeIndex index, string label, Action? trailing = null)
	{
		CharaMakeMenu menu = CharaMake.Menu(menus, index);
		if (menu == null || menu.Options.Count == 0)
		{
			DrawByte(label, index, 255, trailing);
		}
		else if (menu.Options.Any((CharaMakeOption o) => o.IconId != 0))
		{
			DrawIconGrid(menu, label, trailing);
		}
		else
		{
			DrawChips(menu, label, trailing);
		}
	}

	private static void DrawFieldLabel(string label, int? count, Action? trailing)
	{
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		object obj;
		if (count.HasValue)
		{
			int n = count.GetValueOrDefault();
			obj = $"{label}  ({n})";
		}
		else
		{
			obj = label;
		}
		string text = (string)obj;
		if (trailing == null)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(text));
			return;
		}
		float lineHeight = ImGui.GetTextLineHeight();
		float toggleHeight = EchoToggle.Height;
		float rowHeight = MathF.Max(lineHeight, toggleHeight);
		float cursorPosY = ImGui.GetCursorPosY();
		ImGui.SetCursorPosY(cursorPosY + (rowHeight - lineHeight) / 2f);
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(text));
		ImGui.SameLine(0f, 14f * UiHelpers.Scale);
		ImGui.SetCursorPosY(cursorPosY + (rowHeight - toggleHeight) / 2f);
		trailing();
		ImGui.SetCursorPosY(cursorPosY + rowHeight);
	}

	private void DrawFlagToggle(string id, string label, CustomizeIndex index)
	{
		CustomizeSet set = draft;
		bool on = (set[index] & 0x80) != 0;
		if (EchoToggle.Draw(id, label, ref on))
		{
			set[index] = (on ? ((byte)(set[index] | 0x80)) : ((byte)(set[index] & -129)));
			Touch();
		}
	}

	private void DrawToggleRow(string label, CustomizeIndex index)
	{
		float scale = UiHelpers.Scale;
		DrawRightAligned(label, 38f * scale, EchoToggle.Height, delegate
		{
			DrawFlagToggle($"##flag{index}", string.Empty, index);
		});
	}

	private void DrawBitRow(string label, CustomizeIndex index, int bit)
	{
		float scale = UiHelpers.Scale;
		CustomizeSet set = draft;
		DrawRightAligned(label, 38f * scale, EchoToggle.Height, delegate
		{
			byte b = set[index];
			bool value = (b & (1 << bit)) != 0;
			if (EchoToggle.Draw($"##bit{index}_{bit}", string.Empty, ref value))
			{
				set[index] = (value ? ((byte)(b | (1 << bit))) : ((byte)(b & ~(1 << bit))));
				Touch();
			}
		});
	}

	private static byte ValueOf(CustomizeSet set, CustomizeIndex index)
	{
		if (!Appearance.HasFlagBit(index))
		{
			return set[index];
		}
		return (byte)(set[index] & 0x7F);
	}

	private static void SetValue(CustomizeSet set, CustomizeIndex index, byte value)
	{
		set[index] = (Appearance.HasFlagBit(index) ? ((byte)((set[index] & 0x80) | (value & 0x7F))) : value);
	}

	private void DrawIconGrid(CharaMakeMenu menu, string label, Action? trailing = null)
	{
		float scale = UiHelpers.Scale;
		float size = 50f * scale;
		CustomizeSet set = draft;
		DrawStacked(label, menu.Options.Count, trailing, delegate
		{
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			//IL_003f: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
			//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
			//IL_0219: Unknown result type (might be due to invalid IL or missing references)
			(int PerRow, float Gap) tuple = GridMetrics(size, 5f * scale, menu.Options.Count);
			int item = tuple.PerRow;
			float item2 = tuple.Gap;
			ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
			byte b = ValueOf(set, menu.Index);
			float num = 5f * scale;
			ImGui.PushStyleVar((ImGuiStyleVar)13, new Vector2(item2, 5f * scale));
			ImU8String val = default(ImU8String);
			for (int i = 0; i < menu.Options.Count; i++)
			{
				if (i % item != 0)
				{
					ImGui.SameLine(0f, item2);
				}
				CharaMakeOption charaMakeOption = menu.Options[i];
				Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
				bool flag = charaMakeOption.Value == b;
				((ImU8String)(ref val))._002Ector(3, 2);
				((ImU8String)(ref val)).AppendLiteral("##");
				((ImU8String)(ref val)).AppendFormatted<CustomizeIndex>(menu.Index);
				((ImU8String)(ref val)).AppendLiteral("_");
				((ImU8String)(ref val)).AppendFormatted<int>(i);
				bool num2 = ImGui.InvisibleButton(val, new Vector2(size, size), (ImGuiButtonFlags)1);
				bool flag2 = ImGui.IsItemHovered();
				if (num2)
				{
					SetValue(set, menu.Index, charaMakeOption.Value);
					Touch();
				}
				if (flag2)
				{
					UiHelpers.WrappedTooltip($"{label} {charaMakeOption.Value}");
				}
				Vector2 vector = cursorScreenPos + new Vector2(size, size);
				((ImDrawListPtr)(ref windowDrawList)).AddRectFilled(cursorScreenPos, vector, ImGui.GetColorU32(flag ? Theme.Tinted(0.26f) : (flag2 ? Theme.Tinted(0.14f) : Theme.Background)), num);
				ITextureProvider textureProvider = Plugin.TextureProvider;
				GameIconLookup val2 = new GameIconLookup(charaMakeOption.IconId, false, true, (ClientLanguage?)null);
				IDalamudTextureWrap wrapOrDefault = textureProvider.GetFromGameIcon(ref val2).GetWrapOrDefault((IDalamudTextureWrap)null);
				if (wrapOrDefault != null)
				{
					float num3 = 3f * scale;
					((ImDrawListPtr)(ref windowDrawList)).AddImage(wrapOrDefault.Handle, cursorScreenPos + new Vector2(num3, num3), vector - new Vector2(num3, num3));
				}
				((ImDrawListPtr)(ref windowDrawList)).AddRect(cursorScreenPos, vector, ImGui.GetColorU32(flag ? Theme.Accent : new Vector4(1f, 1f, 1f, flag2 ? 0.22f : 0.07f)), num, (ImDrawFlags)0, (flag ? 2f : 1f) * scale);
			}
			ImGui.PopStyleVar();
		});
	}

	private void DrawChips(CharaMakeMenu menu, string label, Action? trailing = null)
	{
		float scale = UiHelpers.Scale;
		float size = 30f * scale;
		CustomizeSet set = draft;
		DrawStacked(label, menu.Options.Count, trailing, delegate
		{
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			//IL_003f: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
			//IL_0253: Unknown result type (might be due to invalid IL or missing references)
			(int PerRow, float Gap) tuple = GridMetrics(size, 5f * scale, menu.Options.Count);
			int item = tuple.PerRow;
			float item2 = tuple.Gap;
			ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
			byte b = ValueOf(set, menu.Index);
			float num = 5f * scale;
			ImGui.PushStyleVar((ImGuiStyleVar)13, new Vector2(item2, 5f * scale));
			ImU8String val = default(ImU8String);
			for (int i = 0; i < menu.Options.Count; i++)
			{
				if (i % item != 0)
				{
					ImGui.SameLine(0f, item2);
				}
				CharaMakeOption charaMakeOption = menu.Options[i];
				Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
				bool flag = charaMakeOption.Value == b;
				((ImU8String)(ref val))._002Ector(7, 2);
				((ImU8String)(ref val)).AppendLiteral("##");
				((ImU8String)(ref val)).AppendFormatted<CustomizeIndex>(menu.Index);
				((ImU8String)(ref val)).AppendLiteral("_chip");
				((ImU8String)(ref val)).AppendFormatted<int>(i);
				bool num2 = ImGui.InvisibleButton(val, new Vector2(size, size), (ImGuiButtonFlags)1);
				bool flag2 = ImGui.IsItemHovered();
				if (num2)
				{
					SetValue(set, menu.Index, charaMakeOption.Value);
					Touch();
				}
				Vector2 vector = cursorScreenPos + new Vector2(size, size);
				((ImDrawListPtr)(ref windowDrawList)).AddRectFilled(cursorScreenPos, vector, ImGui.GetColorU32(flag ? Theme.Tinted(0.26f) : (flag2 ? Theme.Tinted(0.14f) : Theme.Background)), num);
				((ImDrawListPtr)(ref windowDrawList)).AddRect(cursorScreenPos, vector, ImGui.GetColorU32(flag ? Theme.Accent : new Vector4(1f, 1f, 1f, flag2 ? 0.22f : 0.07f)), num, (ImDrawFlags)0, (flag ? 2f : 1f) * scale);
				string text = (i + 1).ToString();
				Vector2 vector2 = ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f);
				((ImDrawListPtr)(ref windowDrawList)).AddText(cursorScreenPos + (new Vector2(size, size) - vector2) / 2f, ImGui.GetColorU32(flag ? Theme.Accent : Theme.TextDim), ImU8String.op_Implicit(text));
			}
			ImGui.PopStyleVar();
		});
	}

	private void DrawColour(string label, CustomizeIndex index)
	{
		CustomizeSet set = draft;
		IReadOnlyList<(byte, Vector4)> swatches = ColourPalette.For(index, set[CustomizeIndex.Tribe], set[CustomizeIndex.Sex]);
		if (swatches.Count == 0)
		{
			DrawByte(label, index);
			return;
		}
		float scale = UiHelpers.Scale;
		float height = 26f * scale;
		float width = 46f * scale;
		byte current = set[index];
		Vector4 colour = ColourFor(swatches, current);
		DrawRightAligned(label, width, height, delegate
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0053: Unknown result type (might be due to invalid IL or missing references)
			//IL_0098: Unknown result type (might be due to invalid IL or missing references)
			Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
			ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
			Vector2 vector = cursorScreenPos + new Vector2(width, height);
			float num = 4f * scale;
			ImU8String val = default(ImU8String);
			((ImU8String)(ref val))._002Ector(8, 1);
			((ImU8String)(ref val)).AppendLiteral("##swatch");
			((ImU8String)(ref val)).AppendFormatted<CustomizeIndex>(index);
			bool num2 = ImGui.InvisibleButton(val, new Vector2(width, height), (ImGuiButtonFlags)1);
			bool flag = ImGui.IsItemHovered();
			if (num2)
			{
				ImU8String val2 = default(ImU8String);
				((ImU8String)(ref val2))._002Ector(9, 1);
				((ImU8String)(ref val2)).AppendLiteral("##palette");
				((ImU8String)(ref val2)).AppendFormatted<CustomizeIndex>(index);
				ImGui.OpenPopup(val2, (ImGuiPopupFlags)0);
			}
			((ImDrawListPtr)(ref windowDrawList)).AddRectFilled(cursorScreenPos, vector, ImGui.GetColorU32(Theme.Background), num);
			float num3 = 2f * scale;
			((ImDrawListPtr)(ref windowDrawList)).AddRectFilled(cursorScreenPos + new Vector2(num3, num3), vector - new Vector2(num3, num3), ImGui.GetColorU32(colour), num * 0.6f);
			((ImDrawListPtr)(ref windowDrawList)).AddRect(cursorScreenPos, vector, ImGui.GetColorU32(flag ? Theme.Accent : new Vector4(1f, 1f, 1f, 0.12f)), num, (ImDrawFlags)0, (flag ? 2f : 1f) * scale);
			if (flag)
			{
				UiHelpers.WrappedTooltip($"{label} {current}\n{Hex(colour)}\n\nClick to change.");
			}
		});
		DrawPalettePopup(label, index, swatches);
	}

	private void DrawRightAligned(string label, float width, float height, Action draw)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float gap = 8f * scale;
		float cursorPosX = ImGui.GetCursorPosX();
		float top = ImGui.GetCursorPosY();
		float labelWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f).X;
		float lineHeight = ImGui.GetTextLineHeight();
		float rowHeight = MathF.Max(lineHeight, height);
		ImGui.SetCursorPosY(top + (rowHeight - lineHeight) / 2f);
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(label));
		ImGui.SameLine(0f, 0f);
		ImGui.SetCursorPosX(cursorPosX + MathF.Max(labelWidth + gap, contentWidth - width));
		ImGui.SetCursorPosY(top + (rowHeight - height) / 2f);
		draw();
		ImGui.SetCursorPos(new Vector2(cursorPosX, top + rowHeight + 13f * scale));
	}

	private void DrawStacked(string label, int? count, Action? trailing, Action draw)
	{
		float scale = UiHelpers.Scale;
		float cursorPosX = ImGui.GetCursorPosX();
		DrawFieldLabel(label, count, trailing);
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		ImGui.SetCursorPosX(cursorPosX);
		draw();
		ImGui.SetCursorPosX(cursorPosX);
		ImGui.Dummy(new Vector2(0f, 13f * scale));
	}

	private (int PerRow, float Gap) GridMetrics(float cell, float gap, int count)
	{
		int perRow = Math.Max(1, (int)((contentWidth + gap) / (cell + gap)));
		if (count < perRow || perRow < 2)
		{
			return (PerRow: perRow, Gap: gap);
		}
		float used = (float)perRow * cell + (float)(perRow - 1) * gap;
		float slack = MathF.Max(0f, contentWidth - used);
		return (PerRow: perRow, Gap: gap + slack / (float)(perRow - 1));
	}

	private void DrawPalettePopup(string label, CustomizeIndex index, IReadOnlyList<(byte Value, Vector4 Colour)> swatches)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(9, 1);
		((ImU8String)(ref val)).AppendLiteral("##palette");
		((ImU8String)(ref val)).AppendFormatted<CustomizeIndex>(index);
		if (!ImGui.BeginPopup(val, (ImGuiWindowFlags)0))
		{
			return;
		}
		float scale = UiHelpers.Scale;
		float size = 26f * scale;
		float gap = 4f * scale;
		Theme.SectionHeader(label, 1.6f, size * 12f + gap * 11f);
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		CustomizeSet set = draft;
		byte current = set[index];
		ImU8String val2 = default(ImU8String);
		for (int i = 0; i < swatches.Count; i++)
		{
			if (i % 12 != 0)
			{
				ImGui.SameLine(0f, gap);
			}
			(byte Value, Vector4 Colour) tuple = swatches[i];
			byte value = tuple.Value;
			Vector4 colour = tuple.Colour;
			Vector2 origin = ImGui.GetCursorScreenPos();
			bool selected = value == current;
			((ImU8String)(ref val2))._002Ector(4, 2);
			((ImU8String)(ref val2)).AppendLiteral("##");
			((ImU8String)(ref val2)).AppendFormatted<CustomizeIndex>(index);
			((ImU8String)(ref val2)).AppendLiteral("_c");
			((ImU8String)(ref val2)).AppendFormatted<int>(i);
			bool num = ImGui.InvisibleButton(val2, new Vector2(size, size), (ImGuiButtonFlags)1);
			bool hovered = ImGui.IsItemHovered();
			if (num)
			{
				set[index] = value;
				Touch();
				ImGui.CloseCurrentPopup();
			}
			if (hovered)
			{
				UiHelpers.WrappedTooltip($"{value}\n{Hex(colour)}");
			}
			((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(size, size), ImGui.GetColorU32(colour), 4f * scale);
			Vector4 ring = (selected ? Theme.Accent : new Vector4(1f, 1f, 1f, hovered ? 0.55f : 0.15f));
			((ImDrawListPtr)(ref drawList)).AddRect(origin, origin + new Vector2(size, size), ImGui.GetColorU32(ring), 4f * scale, (ImDrawFlags)0, (selected ? 2.5f : 1f) * scale);
		}
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		ImGui.EndPopup();
	}

	private static Vector4 ColourFor(IReadOnlyList<(byte Value, Vector4 Colour)> swatches, byte value)
	{
		foreach (var (candidate, colour) in swatches)
		{
			if (candidate == value)
			{
				return colour;
			}
		}
		return new Vector4(0.18f, 0.18f, 0.22f, 1f);
	}

	private static string Hex(Vector4 colour)
	{
		return $"#{(int)(colour.X * 255f):X2}{(int)(colour.Y * 255f):X2}{(int)(colour.Z * 255f):X2}";
	}

	private void DrawByte(string label, CustomizeIndex index, int max = 255, Action? trailing = null)
	{
		float scale = UiHelpers.Scale;
		CustomizeSet set = draft;
		bool flagged = Appearance.HasFlagBit(index);
		DrawFieldLabel(label, null, trailing);
		byte stored = set[index];
		int value = (flagged ? (stored & 0x7F) : stored);
		if (EchoSlider.DrawInt($"##{index}", ref value, 0, flagged ? Math.Min(max, 127) : max, contentWidth, "{0:0}"))
		{
			byte clamped = (byte)Math.Clamp(value, 0, flagged ? 127 : 255);
			set[index] = (flagged ? ((byte)((stored & 0x80) | clamped)) : clamped);
			Touch();
		}
		ImGui.Dummy(new Vector2(0f, 2f * scale));
	}

	private bool DrawCombo(string label, IReadOnlyList<(byte Value, string Name)> options, byte current, out byte chosen)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		chosen = current;
		float left = ImGui.GetCursorPosX();
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(label));
		ImGui.Dummy(new Vector2(0f, 6f * UiHelpers.Scale));
		ImGui.SetCursorPosX(left);
		ImGui.SetNextItemWidth(contentWidth);
		string currentName = "Unknown";
		foreach (var (value, name) in options)
		{
			if (value == current)
			{
				currentName = name;
				break;
			}
		}
		bool picked = false;
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(2, 1);
		((ImU8String)(ref val)).AppendLiteral("##");
		((ImU8String)(ref val)).AppendFormatted<string>(label);
		if (ImGui.BeginCombo(val, ImU8String.op_Implicit(currentName), (ImGuiComboFlags)0))
		{
			foreach (var option in options)
			{
				var (value2, _) = option;
				if (ImGui.Selectable(ImU8String.op_Implicit(option.Name), value2 == current, (ImGuiSelectableFlags)0, default(Vector2)))
				{
					chosen = value2;
					picked = value2 != current;
				}
			}
			ImGui.EndCombo();
		}
		ImGui.SetCursorPosX(left);
		ImGui.Dummy(new Vector2(0f, 13f * UiHelpers.Scale));
		return picked;
	}

	private static List<(byte Value, string Name)> RaceNames()
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		List<(byte, string)> names = new List<(byte, string)>();
		try
		{
			Enumerator<Race> enumerator = Plugin.DataManager.GetExcelSheet<Race>((ClientLanguage?)null, (string)null).GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					Race row = enumerator.Current;
					uint rowId = ((Race)(ref row)).RowId;
					if ((rowId <= 255 && rowId != 0) || 1 == 0)
					{
						ReadOnlySeString masculine = ((Race)(ref row)).Masculine;
						string name = ((ReadOnlySeString)(ref masculine)).ExtractText();
						if (!string.IsNullOrWhiteSpace(name))
						{
							names.Add(((byte)((Race)(ref row)).RowId, name));
						}
					}
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "[EchoGlam] Could not read the race sheet", Array.Empty<object>());
		}
		return names;
	}

	private static List<(byte Value, string Name)> TribeNamesFor(byte race)
	{
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		List<(byte, string)> names = new List<(byte, string)>();
		if (race == 0)
		{
			return names;
		}
		byte first = (byte)((race - 1) * 2 + 1);
		try
		{
			ExcelSheet<Tribe> sheet = Plugin.DataManager.GetExcelSheet<Tribe>((ClientLanguage?)null, (string)null);
			Tribe row = default(Tribe);
			for (byte id = first; id <= first + 1; id++)
			{
				if (sheet.TryGetRow((uint)id, ref row))
				{
					ReadOnlySeString masculine = ((Tribe)(ref row)).Masculine;
					string name = ((ReadOnlySeString)(ref masculine)).ExtractText();
					if (!string.IsNullOrWhiteSpace(name))
					{
						names.Add((id, name));
					}
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "[EchoGlam] Could not read the tribe sheet", Array.Empty<object>());
		}
		return names;
	}
}
