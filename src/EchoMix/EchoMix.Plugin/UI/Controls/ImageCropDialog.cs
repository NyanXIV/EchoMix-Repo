using System;
using System.Drawing;
using System.IO;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;

namespace EchoMix.Plugin.UI.Controls;

public sealed class ImageCropDialog
{
	private const string PopupId = "##imageCropDialog";

	private const float MaxViewportWidth = 360f;

	private const float MaxViewportHeight = 320f;

	private bool openRequested;

	private string sourcePath = string.Empty;

	private int targetWidth;

	private int targetHeight;

	private int sourceWidth;

	private int sourceHeight;

	private Action<byte[]>? onConfirmed;

	private const float MinZoom = 1f;

	private const float MaxZoom = 4f;

	private const float ZoomPerWheelTick = 1.1f;

	private IDalamudTextureWrap? sourceTexture;

	private float panX = 0.5f;

	private float panY = 0.5f;

	private float zoom = 1f;

	private string? error;

	public bool IsOpen { get; private set; }

	public async Task OpenAsync(string sourcePathToOpen, int newTargetWidth, int newTargetHeight, Action<byte[]> confirmedCallback)
	{
		sourcePath = sourcePathToOpen;
		targetWidth = newTargetWidth;
		targetHeight = newTargetHeight;
		onConfirmed = confirmedCallback;
		panX = 0.5f;
		panY = 0.5f;
		zoom = 1f;
		error = null;
		try
		{
			using (Bitmap bitmap = new Bitmap(sourcePath))
			{
				sourceWidth = bitmap.Width;
				sourceHeight = bitmap.Height;
			}
			byte[] bytes = await File.ReadAllBytesAsync(sourcePath);
			IDalamudTextureWrap wrap = await Plugin.TextureProvider.CreateFromImageAsync((ReadOnlyMemory<byte>)bytes, (string)null, default(CancellationToken));
			((IDisposable)sourceTexture)?.Dispose();
			sourceTexture = wrap;
		}
		catch (Exception ex)
		{
			error = "Couldn't load that image: " + ex.Message;
		}
		openRequested = true;
	}

	public void Draw(float scale)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		if (openRequested)
		{
			ImGui.OpenPopup(ImU8String.op_Implicit("##imageCropDialog"), (ImGuiPopupFlags)0);
			openRequested = false;
		}
		if (!ImGui.BeginPopup(ImU8String.op_Implicit("##imageCropDialog"), (ImGuiWindowFlags)0))
		{
			IsOpen = false;
			return;
		}
		IsOpen = true;
		ImGui.SetWindowFontScale(scale);
		ImGui.TextColored(ref Theme.NeutralAccent, ImU8String.op_Implicit("Position Your Image"));
		ImGui.TextDisabled(ImU8String.op_Implicit("Drag inside the frame to reposition, scroll to zoom, then confirm."));
		ImGui.Spacing();
		if (error != null)
		{
			ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit(error));
		}
		else if (sourceTexture != null)
		{
			DrawCropCanvas(scale);
		}
		ImGui.Spacing();
		Vector2 buttonSize = new Vector2(120f, 28f) * scale;
		if (PanelButton.Draw("##cropCancel", null, null, "Cancel", buttonSize, Theme.OrangeAccent))
		{
			Close();
			ImGui.CloseCurrentPopup();
		}
		ImGui.SameLine();
		bool canConfirm = sourceTexture != null && error == null;
		ImGui.BeginDisabled(!canConfirm);
		if (PanelButton.Draw("##cropConfirm", null, null, "Use This", buttonSize, Theme.NeutralAccent) && canConfirm)
		{
			try
			{
				byte[] processed = ShowImageProcessor.ProcessToJpeg(sourcePath, targetWidth, targetHeight, panX, panY, zoom);
				onConfirmed?.Invoke(processed);
				Close();
				ImGui.CloseCurrentPopup();
			}
			catch (Exception ex)
			{
				error = "Couldn't process that image: " + ex.Message;
			}
		}
		ImGui.EndDisabled();
		ImGui.EndPopup();
	}

	private void DrawCropCanvas(float scale)
	{
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		float targetAspect = (float)targetWidth / (float)targetHeight;
		float viewportWidth;
		float viewportHeight;
		if (targetAspect >= 1f)
		{
			viewportWidth = 360f * scale;
			viewportHeight = viewportWidth / targetAspect;
			if (viewportHeight > 320f * scale)
			{
				viewportHeight = 320f * scale;
				viewportWidth = viewportHeight * targetAspect;
			}
		}
		else
		{
			viewportHeight = 320f * scale;
			viewportWidth = viewportHeight * targetAspect;
		}
		float effectiveScale = MathF.Max(viewportWidth / (float)sourceWidth, viewportHeight / (float)sourceHeight) * zoom;
		float scaledWidth = (float)sourceWidth * effectiveScale;
		float scaledHeight = (float)sourceHeight * effectiveScale;
		float maxOffsetX = MathF.Max(0f, scaledWidth - viewportWidth);
		float maxOffsetY = MathF.Max(0f, scaledHeight - viewportHeight);
		Vector2 canvasPos = ImGui.GetCursorScreenPos();
		Vector2 canvasSize = new Vector2(viewportWidth, viewportHeight);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 imageOffset = new Vector2(panX * maxOffsetX, panY * maxOffsetY);
		Vector2 imageMin = canvasPos - imageOffset;
		((ImDrawListPtr)(ref drawList)).PushClipRect(canvasPos, canvasPos + canvasSize, true);
		((ImDrawListPtr)(ref drawList)).AddImage(sourceTexture.Handle, imageMin, imageMin + new Vector2(scaledWidth, scaledHeight));
		((ImDrawListPtr)(ref drawList)).PopClipRect();
		((ImDrawListPtr)(ref drawList)).AddRect(canvasPos, canvasPos + canvasSize, ImGui.GetColorU32(Theme.NeutralAccent), 4f * scale, (ImDrawFlags)0, 1.5f);
		ImGui.InvisibleButton(ImU8String.op_Implicit("##cropCanvas"), canvasSize, (ImGuiButtonFlags)0);
		ImGuiIOPtr iO;
		if (ImGui.IsItemActive())
		{
			iO = ImGui.GetIO();
			Vector2 delta = ((ImGuiIOPtr)(ref iO)).MouseDelta;
			if (maxOffsetX > 0f)
			{
				panX = Math.Clamp(panX - delta.X / maxOffsetX, 0f, 1f);
			}
			if (maxOffsetY > 0f)
			{
				panY = Math.Clamp(panY - delta.Y / maxOffsetY, 0f, 1f);
			}
		}
		if (ImGui.IsItemHovered())
		{
			ImGui.SetMouseCursor((ImGuiMouseCursor)7);
			iO = ImGui.GetIO();
			float wheel = ((ImGuiIOPtr)(ref iO)).MouseWheel;
			if (wheel != 0f)
			{
				zoom = Math.Clamp(zoom * MathF.Pow(1.1f, wheel), 1f, 4f);
			}
		}
	}

	private void Close()
	{
		((IDisposable)sourceTexture)?.Dispose();
		sourceTexture = null;
		IsOpen = false;
	}
}
