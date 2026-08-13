using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoMix.Plugin.UI.Controls;

public static class SoundPadButton
{
	private const float Rounding = 6f;

	public static bool Draw(string id, string label, bool hasSound, bool looping, Vector2 size, Vector4 accent, out bool middleClicked)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_021a: Unknown result type (might be due to invalid IL or missing references)
		//IL_026a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_0202: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d2: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 pos = ImGui.GetCursorScreenPos();
		Vector2 center = pos + size / 2f;
		bool clicked = ImGui.InvisibleButton(ImU8String.op_Implicit(id), size, (ImGuiButtonFlags)0);
		bool active = ImGui.IsItemActive();
		bool hovered = ImGui.IsItemHovered();
		middleClicked = ImGui.IsItemClicked((ImGuiMouseButton)2);
		float pressOffset = (active ? 2f : 0f);
		Vector2 faceMin = pos + new Vector2(0f, pressOffset);
		Vector2 faceMax = faceMin + size;
		Vector2 faceCenter = center + new Vector2(0f, pressOffset);
		float shadowScale = (active ? 0.4f : 1f);
		for (int i = 3; i >= 1; i--)
		{
			Vector2 offset = new Vector2(0f, (float)i * 1.2f * shadowScale);
			float shadowAlpha = 0.06f * (float)i;
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos + offset, pos + size + offset, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, shadowAlpha)), 6f);
		}
		Vector4 bodyColor = (active ? Theme.AccentActive : (hovered ? Theme.AccentHover : Theme.Panel));
		((ImDrawListPtr)(ref drawList)).AddRectFilled(faceMin, faceMax, ImGui.GetColorU32(bodyColor), 6f);
		Vector4 ringColor = ((active || hovered) ? accent : (hasSound ? new Vector4(accent.X, accent.Y, accent.Z, 0.55f) : Theme.Border));
		((ImDrawListPtr)(ref drawList)).AddRect(faceMin, faceMax, ImGui.GetColorU32(ringColor), 6f, (ImDrawFlags)0, 1.5f);
		if (hasSound)
		{
			Vector2 textSize = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f);
			Vector2 textPos = faceCenter - textSize / 2f;
			((ImDrawListPtr)(ref drawList)).PushClipRect(faceMin + new Vector2(4f, 2f), faceMax - new Vector2(4f, 2f), true);
			((ImDrawListPtr)(ref drawList)).AddText(textPos, ImGui.GetColorU32(Theme.Text), ImU8String.op_Implicit(label));
			((ImDrawListPtr)(ref drawList)).PopClipRect();
		}
		else
		{
			Vector2 plusSize = ImGui.CalcTextSize(ImU8String.op_Implicit("+"), false, -1f);
			((ImDrawListPtr)(ref drawList)).AddText(faceCenter - plusSize / 2f, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.6f)), ImU8String.op_Implicit("+"));
		}
		if (looping)
		{
			Vector2 dotCenter = faceMax - new Vector2(6f, 6f);
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(dotCenter, 3f, ImGui.GetColorU32(accent));
		}
		if (hovered)
		{
			string tooltip = (hasSound ? (label + "\nRight-click for options\nMiddle-click to toggle looping") : "Click to upload a sound effect");
			if (looping)
			{
				tooltip += "\n(looping)";
			}
			ImGui.SetTooltip(ImU8String.op_Implicit(tooltip));
		}
		return clicked;
	}
}
