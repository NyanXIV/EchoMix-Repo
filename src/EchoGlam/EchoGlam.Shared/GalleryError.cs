namespace EchoGlam.Shared;

public sealed class GalleryError
{
	public string Message { get; set; } = string.Empty;

	public static GalleryError From(string message)
	{
		return new GalleryError
		{
			Message = message
		};
	}
}
