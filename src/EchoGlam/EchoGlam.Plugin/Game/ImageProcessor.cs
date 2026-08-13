using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace EchoGlam.Game;

public static class ImageProcessor
{
	public const int ShotWidth = 1200;

	public const int ShotHeight = 1600;

	public const float ShotAspect = 0.75f;

	public const int AvatarSize = 320;

	public const int BannerWidth = 1280;

	public const int BannerHeight = 280;

	private const int MaximumUploadBytes = 512000;

	private static readonly long[] QualityLadder = new long[4] { 84L, 76L, 68L, 60L };

	public static float HeightFor(float width)
	{
		return width / 0.75f;
	}

	public static byte[] ToJpeg(string sourcePath, int targetWidth, int targetHeight, float panX = 0.5f, float panY = 0.5f, float zoom = 1f)
	{
		using Bitmap original = new Bitmap(sourcePath);
		return Encode(original, targetWidth, targetHeight, panX, panY, zoom);
	}

	public static byte[] ToJpeg(byte[] source, int targetWidth, int targetHeight, float panX = 0.5f, float panY = 0.5f, float zoom = 1f)
	{
		using MemoryStream stream = new MemoryStream(source);
		using Bitmap original = new Bitmap(stream);
		return Encode(original, targetWidth, targetHeight, panX, panY, zoom);
	}

	private static byte[] Encode(Bitmap original, int targetWidth, int targetHeight, float panX, float panY, float zoom)
	{
		float targetAspect = (float)targetWidth / (float)targetHeight;
		int cropWidth;
		int cropHeight;
		if ((float)original.Width / (float)original.Height > targetAspect)
		{
			cropHeight = original.Height;
			cropWidth = (int)((float)cropHeight * targetAspect);
		}
		else
		{
			cropWidth = original.Width;
			cropHeight = (int)((float)cropWidth / targetAspect);
		}
		float effectiveZoom = MathF.Max(1f, zoom);
		cropWidth = Math.Max(1, (int)((float)cropWidth / effectiveZoom));
		cropHeight = Math.Max(1, (int)((float)cropHeight / effectiveZoom));
		int cropX = (int)(Math.Clamp(panX, 0f, 1f) * (float)(original.Width - cropWidth));
		int cropY = (int)(Math.Clamp(panY, 0f, 1f) * (float)(original.Height - cropHeight));
		Rectangle cropRect = new Rectangle(cropX, cropY, cropWidth, cropHeight);
		using Bitmap resized = new Bitmap(targetWidth, targetHeight);
		using (Graphics graphics = Graphics.FromImage(resized))
		{
			graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
			graphics.SmoothingMode = SmoothingMode.HighQuality;
			graphics.DrawImage(original, new Rectangle(0, 0, targetWidth, targetHeight), cropRect, GraphicsUnit.Pixel);
		}
		ImageCodecInfo encoder = ImageCodecInfo.GetImageEncoders().First((ImageCodecInfo c) => c.FormatID == ImageFormat.Jpeg.Guid);
		byte[] last = null;
		long[] qualityLadder = QualityLadder;
		foreach (long quality in qualityLadder)
		{
			using MemoryStream buffer = new MemoryStream();
			using EncoderParameters parameters = new EncoderParameters(1);
			parameters.Param[0] = new EncoderParameter(Encoder.Quality, quality);
			resized.Save(buffer, encoder, parameters);
			last = buffer.ToArray();
			if (last.Length <= 512000)
			{
				return last;
			}
		}
		return last;
	}

	public static (int Width, int Height)? Measure(string path)
	{
		try
		{
			using Bitmap bitmap = new Bitmap(path);
			return (bitmap.Width, bitmap.Height);
		}
		catch (Exception)
		{
			return null;
		}
	}
}
