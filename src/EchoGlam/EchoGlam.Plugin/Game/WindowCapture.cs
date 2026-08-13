using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace EchoGlam.Game;

public static class WindowCapture
{
	private struct Rect
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

	private const uint RenderFullContent = 2u;

	public static nint GameWindow => Process.GetCurrentProcess().MainWindowHandle;

	[DllImport("user32.dll")]
	private static extern bool PrintWindow(nint hwnd, nint hdc, uint flags);

	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(nint hwnd, out Rect rect);

	[DllImport("user32.dll")]
	private static extern bool IsIconic(nint hwnd);

	public static byte[]? Capture(out string? problem)
	{
		problem = null;
		nint hwnd = GameWindow;
		if (hwnd == IntPtr.Zero)
		{
			problem = "Couldn't find the game window.";
			return null;
		}
		if (IsIconic(hwnd))
		{
			problem = "The game window is minimised.";
			return null;
		}
		if (!GetWindowRect(hwnd, out var rect))
		{
			problem = "Couldn't measure the game window.";
			return null;
		}
		int width = rect.Right - rect.Left;
		int height = rect.Bottom - rect.Top;
		if (width <= 0 || height <= 0)
		{
			problem = "The game window has no size.";
			return null;
		}
		try
		{
			using Bitmap bitmap = Render(hwnd, rect, width, height);
			using MemoryStream buffer = new MemoryStream();
			bitmap.Save(buffer, ImageFormat.Png);
			return buffer.ToArray();
		}
		catch (Exception ex)
		{
			problem = "Couldn't capture the window: " + ex.Message;
			return null;
		}
	}

	private static Bitmap Render(nint hwnd, Rect rect, int width, int height)
	{
		Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			nint hdc = graphics.GetHdc();
			try
			{
				PrintWindow(hwnd, hdc, 2u);
			}
			finally
			{
				graphics.ReleaseHdc(hdc);
			}
		}
		if (!IsBlank(bitmap))
		{
			return bitmap;
		}
		bitmap.Dispose();
		Bitmap fromScreen = new Bitmap(width, height, PixelFormat.Format32bppArgb);
		using Graphics graphics2 = Graphics.FromImage(fromScreen);
		graphics2.CopyFromScreen(rect.Left, rect.Top, 0, 0, new Size(width, height), CopyPixelOperation.SourceCopy);
		return fromScreen;
	}

	private static bool IsBlank(Bitmap bitmap)
	{
		for (int x = 0; x < 16; x++)
		{
			for (int y = 0; y < 16; y++)
			{
				Color pixel = bitmap.GetPixel(Math.Min(bitmap.Width - 1, x * bitmap.Width / 16), Math.Min(bitmap.Height - 1, y * bitmap.Height / 16));
				if (pixel.R > 8 || pixel.G > 8 || pixel.B > 8)
				{
					return false;
				}
			}
		}
		return true;
	}
}
