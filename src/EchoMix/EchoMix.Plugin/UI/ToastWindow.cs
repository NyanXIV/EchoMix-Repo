using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace EchoMix.Plugin.UI;

public abstract class ToastWindow : Window
{
	private const float FadeInSeconds = 0.3f;

	private const float FadeOutSeconds = 0.6f;

	private const float ScreenMargin = 16f;

	protected readonly Plugin plugin;

	private float elapsed;

	private float alpha;

	protected virtual float HoldSeconds => 5f;

	protected abstract Vector2 ToastSize { get; }

	protected virtual Vector4 BorderAccent => Theme.CyanAccent;

	private float TotalSeconds => 0.3f + HoldSeconds + 0.6f;

	protected float Scale => Math.Clamp(plugin.Configuration.UiScale, 0.75f, 1.5f);

	protected ToastWindow(Plugin plugin, string windowId)
		: base(windowId)
	{
		this.plugin = plugin;
	}

	protected void ShowToast()
	{
		elapsed = 0f;
		((Window)this).IsOpen = true;
	}

	protected void DismissNow()
	{
		elapsed = TotalSeconds;
	}

	public override void PreDraw()
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		float num = elapsed;
		ImGuiIOPtr iO = ImGui.GetIO();
		elapsed = num + ((ImGuiIOPtr)(ref iO)).DeltaTime;
		if (elapsed >= TotalSeconds)
		{
			((Window)this).IsOpen = false;
		}
		alpha = Math.Clamp((elapsed < 0.3f) ? (elapsed / 0.3f) : ((elapsed < 0.3f + HoldSeconds) ? 1f : (1f - (elapsed - 0.3f - HoldSeconds) / 0.6f)), 0f, 1f);
		ImGuiViewportPtr viewport = ImGui.GetMainViewport();
		Vector2 size = ToastSize * Scale;
		((Window)this).Position = AnchorPosition(plugin.Configuration.FollowToastAnchor, ((ImGuiViewportPtr)(ref viewport)).WorkPos, ((ImGuiViewportPtr)(ref viewport)).WorkSize, size);
		((Window)this).PositionCondition = (ImGuiCond)1;
		((Window)this).Size = size * UiHelpers.WindowSizeCompensation;
		((Window)this).SizeCondition = (ImGuiCond)1;
		((Window)this).Flags = (ImGuiWindowFlags)790591;
		ImGui.PushStyleVar((ImGuiStyleVar)2, 10f);
		ImGui.PushStyleVar((ImGuiStyleVar)3, 1.5f);
		ImGui.PushStyleColor((ImGuiCol)5, new Vector4(BorderAccent.X, BorderAccent.Y, BorderAccent.Z, 0.6f));
		ImGui.PushStyleColor((ImGuiCol)2, Theme.Panel);
		ImGui.PushStyleVar((ImGuiStyleVar)0, alpha);
	}

	public override void PostDraw()
	{
		ImGui.PopStyleVar(3);
		ImGui.PopStyleColor(2);
	}

	private static Vector2 AnchorPosition(ToastAnchor anchor, Vector2 workPos, Vector2 workSize, Vector2 size)
	{
		float num;
		switch (anchor)
		{
		case ToastAnchor.TopLeft:
		case ToastAnchor.MiddleLeft:
		case ToastAnchor.BottomLeft:
			num = workPos.X + 16f;
			break;
		case ToastAnchor.TopCenter:
		case ToastAnchor.MiddleCenter:
		case ToastAnchor.BottomCenter:
			num = workPos.X + (workSize.X - size.X) / 2f;
			break;
		default:
			num = workPos.X + workSize.X - size.X - 16f;
			break;
		}
		float x = num;
		switch (anchor)
		{
		case ToastAnchor.TopLeft:
		case ToastAnchor.TopCenter:
		case ToastAnchor.TopRight:
			num = workPos.Y + 16f;
			break;
		case ToastAnchor.MiddleLeft:
		case ToastAnchor.MiddleCenter:
		case ToastAnchor.MiddleRight:
			num = workPos.Y + (workSize.Y - size.Y) / 2f;
			break;
		default:
			num = workPos.Y + workSize.Y - size.Y - 16f;
			break;
		}
		float y = num;
		return new Vector2(x, y);
	}
}
