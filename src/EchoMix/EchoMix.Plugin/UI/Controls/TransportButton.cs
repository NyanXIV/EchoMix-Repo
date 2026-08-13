using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;

namespace EchoMix.Plugin.UI.Controls;

public static class TransportButton
{
	private const float Rounding = 10f;

	public static bool Draw(string id, IFontHandle iconFont, FontAwesomeIcon icon, string tooltip, float size, Vector4 accent, bool primary, bool toggledOn = false)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 pos = ImGui.GetCursorScreenPos();
		Vector2 sizeVec = new Vector2(size, size);
		Vector2 center = pos + sizeVec / 2f;
		bool clicked = ImGui.InvisibleButton(ImU8String.op_Implicit(id), sizeVec, (ImGuiButtonFlags)0);
		bool num = ImGui.IsItemActive();
		bool hovered = ImGui.IsItemHovered();
		bool active = num || toggledOn;
		float pressOffset = (num ? 2f : 0f);
		Vector2 faceMin = pos + new Vector2(0f, pressOffset);
		Vector2 faceMax = faceMin + sizeVec;
		Vector2 faceCenter = center + new Vector2(0f, pressOffset);
		float shadowScale = (num ? 0.4f : 1f);
		for (int i = 3; i >= 1; i--)
		{
			Vector2 offset = new Vector2(0f, (float)i * 1.3f * shadowScale);
			float shadowAlpha = 0.07f * (float)i;
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos + offset, pos + sizeVec + offset, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, shadowAlpha)), 10f);
		}
		Vector4 bodyColor = (active ? Theme.AccentActive : (hovered ? Theme.AccentHover : Theme.Panel));
		((ImDrawListPtr)(ref drawList)).AddRectFilled(faceMin, faceMax, ImGui.GetColorU32(bodyColor), 10f);
		float ringAlpha = ((active || hovered) ? 1f : (primary ? 0.85f : 0.55f));
		((ImDrawListPtr)(ref drawList)).AddRect(faceMin, faceMax, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, ringAlpha)), 10f, (ImDrawFlags)0, 1.5f);
		using (iconFont.PushSafe())
		{
			UiHelpers.DrawScaledIcon(drawList, icon, faceCenter, ImGui.GetColorU32(accent));
		}
		if (hovered)
		{
			ImGui.SetTooltip(ImU8String.op_Implicit(tooltip));
		}
		return clicked;
	}
}
