using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace EchoMix.Plugin;

public static class ShowImageProcessor
{
	public const int TargetWidth = 480;

	public const int TargetHeight = 270;

	public const int DjAvatarSize = 256;

	public const int DjBannerWidth = 1024;

	public const int DjBannerHeight = 199;

	private const long JpegQuality = 80L;

	public static byte[] ProcessToJpeg(string sourcePath)
	{
		return ProcessToJpeg(sourcePath, 480, 270);
	}

	public static byte[] ProcessToJpeg(string sourcePath, int targetWidth, int targetHeight)
	{
		return ProcessToJpeg(sourcePath, targetWidth, targetHeight, 0.5f, 0.5f);
	}

	public static byte[] ProcessToJpeg(string sourcePath, int targetWidth, int targetHeight, float panX, float panY)
	{
		return ProcessToJpeg(sourcePath, targetWidth, targetHeight, panX, panY, 1f);
	}

	public static byte[] ProcessToJpeg(string sourcePath, int targetWidth, int targetHeight, float panX, float panY, float zoom)
	{
		using Bitmap original = new Bitmap(sourcePath);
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
		int maxOffsetX = original.Width - cropWidth;
		int maxOffsetY = original.Height - cropHeight;
		int cropX = (int)(Math.Clamp(panX, 0f, 1f) * (float)maxOffsetX);
		int cropY = (int)(Math.Clamp(panY, 0f, 1f) * (float)maxOffsetY);
		Rectangle cropRect = new Rectangle(cropX, cropY, cropWidth, cropHeight);
		using Bitmap resized = new Bitmap(targetWidth, targetHeight);
		using (Graphics g = Graphics.FromImage(resized))
		{
			g.InterpolationMode = InterpolationMode.HighQualityBicubic;
			g.SmoothingMode = SmoothingMode.HighQuality;
			g.DrawImage(original, new Rectangle(0, 0, targetWidth, targetHeight), cropRect, GraphicsUnit.Pixel);
		}
		using MemoryStream stream = new MemoryStream();
		ImageCodecInfo jpegEncoder = ImageCodecInfo.GetImageEncoders().First((ImageCodecInfo c) => c.FormatID == ImageFormat.Jpeg.Guid);
		using EncoderParameters encoderParams = new EncoderParameters(1);
		encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, 80L);
		resized.Save(stream, jpegEncoder, encoderParams);
		return stream.ToArray();
	}
}
