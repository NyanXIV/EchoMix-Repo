using System;
using System.IO;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;
using EchoGlam.Game;

namespace EchoGlam.UI.Controls;

public sealed class ImageCropDialog
{
	private const string PopupId = "##echoglamcrop";

	private const float MaximumViewportWidth = 380f;

	private const float MaximumViewportHeight = 440f;

	private const float MinimumZoom = 1f;

	private const float MaximumZoom = 4f;

	private const float ZoomPerTick = 1.1f;

	private bool openRequested;

	private string sourcePath = string.Empty;

	private int targetWidth;

	private int targetHeight;

	private int sourceWidth;

	private int sourceHeight;

	private string title = "Position your screenshot";

	private Action<byte[]>? onConfirmed;

	private IDalamudTextureWrap? sourceTexture;

	private float panX = 0.5f;

	private float panY = 0.5f;

	private float zoom = 1f;

	private string? error;

	private bool working;

	public bool IsOpen { get; private set; }

	public async Task OpenAsync(string path, int width, int height, string heading, Action<byte[]> confirmed)
	{
		sourcePath = path;
		targetWidth = width;
		targetHeight = height;
		title = heading;
		onConfirmed = confirmed;
		panX = 0.5f;
		panY = 0.5f;
		zoom = 1f;
		error = null;
		working = false;
		try
		{
			(int, int) size = ImageProcessor.Measure(path) ?? throw new InvalidOperationException("that file isn't an image");
			sourceWidth = size.Item1;
			sourceHeight = size.Item2;
			byte[] bytes = await File.ReadAllBytesAsync(path).ConfigureAwait(continueOnCapturedContext: false);
			IDalamudTextureWrap wrap = await Plugin.TextureProvider.CreateFromImageAsync((ReadOnlyMemory<byte>)bytes, (string)null, default(CancellationToken)).ConfigureAwait(continueOnCapturedContext: false);
			((IDisposable)sourceTexture)?.Dispose();
			sourceTexture = wrap;
		}
		catch (Exception ex)
		{
			error = "Couldn't open that image: " + ex.Message;
		}
		openRequested = true;
	}

	public void Draw()
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		if (openRequested)
		{
			ImGui.OpenPopup(ImU8String.op_Implicit("##echoglamcrop"), (ImGuiPopupFlags)0);
			openRequested = false;
		}
		if (!ImGui.BeginPopup(ImU8String.op_Implicit("##echoglamcrop"), (ImGuiWindowFlags)0))
		{
			IsOpen = false;
			return;
		}
		IsOpen = true;
		float scale = UiHelpers.Scale;
		Theme.SectionHeader(title, 1.6f, 380f * scale);
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Drag to reposition, scroll to zoom."));
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		string message = error;
		if (message != null)
		{
			ImGui.TextColored(ref Theme.Bad, ImU8String.op_Implicit(message));
		}
		else if (sourceTexture != null)
		{
			DrawCanvas(scale);
		}
		ImGui.Dummy(new Vector2(0f, 10f * scale));
		float height = 26f * scale;
		if (EchoButton.Draw("##cropcancel", "Cancel", new Vector2(0f, height)))
		{
			Close();
			ImGui.CloseCurrentPopup();
		}
		ImGui.SameLine(0f, 6f * scale);
		Vector2 size = new Vector2(0f, height);
		bool enabled = panX != 0.5f || panY != 0.5f || zoom != 1f;
		if (EchoButton.Draw("##cropreset", "Reset", size, null, null, null, selected: false, enabled, "Back to the whole picture, centred."))
		{
			panX = 0.5f;
			panY = 0.5f;
			zoom = 1f;
		}
		ImGui.SameLine(0f, 6f * scale);
		Vector2 size2 = new Vector2(0f, height);
		enabled = sourceTexture != null && error == null && !working;
		if (EchoButton.Draw("##cropconfirm", "Use this", size2, null, null, null, selected: false, enabled))
		{
			working = true;
			try
			{
				onConfirmed?.Invoke(ImageProcessor.ToJpeg(sourcePath, targetWidth, targetHeight, panX, panY, zoom));
				Close();
				ImGui.CloseCurrentPopup();
			}
			catch (Exception ex)
			{
				error = "Couldn't process that image: " + ex.Message;
			}
			finally
			{
				working = false;
			}
		}
		ImGui.EndPopup();
	}

	private void DrawCanvas(float scale)
	{
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_025b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0260: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02de: Unknown result type (might be due to invalid IL or missing references)
		float targetAspect = (float)targetWidth / (float)targetHeight;
		float viewportWidth = 380f * scale;
		float viewportHeight = viewportWidth / targetAspect;
		if (viewportHeight > 440f * scale)
		{
			viewportHeight = 440f * scale;
			viewportWidth = viewportHeight * targetAspect;
		}
		float effective = MathF.Max(viewportWidth / (float)sourceWidth, viewportHeight / (float)sourceHeight) * zoom;
		float scaledWidth = (float)sourceWidth * effective;
		float scaledHeight = (float)sourceHeight * effective;
		float maxOffsetX = MathF.Max(0f, scaledWidth - viewportWidth);
		float maxOffsetY = MathF.Max(0f, scaledHeight - viewportHeight);
		Vector2 origin = ImGui.GetCursorScreenPos();
		Vector2 size = new Vector2(viewportWidth, viewportHeight);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 imageMin = origin - new Vector2(panX * maxOffsetX, panY * maxOffsetY);
		((ImDrawListPtr)(ref drawList)).PushClipRect(origin, origin + size, true);
		((ImDrawListPtr)(ref drawList)).AddImage(sourceTexture.Handle, imageMin, imageMin + new Vector2(scaledWidth, scaledHeight));
		((ImDrawListPtr)(ref drawList)).PopClipRect();
		ImGui.InvisibleButton(ImU8String.op_Implicit("##cropcanvas"), size, (ImGuiButtonFlags)1);
		bool hovered = ImGui.IsItemHovered();
		bool active = ImGui.IsItemActive();
		if (hovered || active)
		{
			uint guide = ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.18f));
			for (int i = 1; i < 3; i++)
			{
				float x = origin.X + size.X * (float)i / 3f;
				float y = origin.Y + size.Y * (float)i / 3f;
				((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(x, origin.Y), new Vector2(x, origin.Y + size.Y), guide, 1f * scale);
				((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(origin.X, y), new Vector2(origin.X + size.X, y), guide, 1f * scale);
			}
		}
		((ImDrawListPtr)(ref drawList)).AddRect(origin, origin + size, ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, (hovered || active) ? 1f : 0.7f)), 6f * scale, (ImDrawFlags)0, 1.5f * scale);
		ImGuiIOPtr iO;
		if (active)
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
		if (hovered)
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
