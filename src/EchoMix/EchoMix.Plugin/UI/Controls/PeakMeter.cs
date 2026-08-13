using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoMix.Plugin.UI.Controls;

public static class PeakMeter
{
	private static readonly Dictionary<string, float> SmoothedByKey = new Dictionary<string, float>();

	public static void Draw(string id, Vector2 size, float peak)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		ImGuiIOPtr iO = ImGui.GetIO();
		float dt = ((ImGuiIOPtr)(ref iO)).DeltaTime;
		SmoothedByKey.TryGetValue(id, out var level);
		float target = Math.Clamp(peak * 1.4f, 0f, 1f);
		float speed = ((target > level) ? 40f : 6f);
		level = UiHelpers.Lerp(level, target, speed, dt);
		SmoothedByKey[id] = level;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImGui.Dummy(size);
		float segHeight = (size.Y - 39f) / 14f;
		int litCount = (int)MathF.Round(level * 14f);
		for (int i = 0; i < 14; i++)
		{
			float segBottom = origin.Y + size.Y - (float)i * (segHeight + 3f);
			float segTop = segBottom - segHeight;
			float segT = (float)i / 13f;
			Vector4 litColor = ((segT < 0.6f) ? Vector4.Lerp(new Vector4(0.2f, 0.85f, 0.3f, 1f), new Vector4(0.95f, 0.85f, 0.15f, 1f), segT / 0.6f) : Vector4.Lerp(new Vector4(0.95f, 0.85f, 0.15f, 1f), new Vector4(0.95f, 0.2f, 0.2f, 1f), (segT - 0.6f) / 0.4f));
			Vector4 color = ((i >= litCount) ? ((i != 0) ? new Vector4(0.09f, 0.09f, 0.11f, 1f) : new Vector4(litColor.X, litColor.Y, litColor.Z, 0.3f)) : litColor);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(origin.X, segTop), new Vector2(origin.X + size.X, segBottom), ImGui.GetColorU32(color), 1f);
		}
		((ImDrawListPtr)(ref drawList)).AddRect(origin, origin + size, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.6f)), 2f, (ImDrawFlags)0, 1f);
	}
}
