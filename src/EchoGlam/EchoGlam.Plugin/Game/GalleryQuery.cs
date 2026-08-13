namespace EchoGlam.Game;

public sealed class GalleryQuery
{
	public string Sort { get; set; } = "trending";

	public string? Text { get; set; }

	public uint? JobId { get; set; }

	public byte? Race { get; set; }

	public byte? Sex { get; set; }

	public string? Tag { get; set; }

	public uint? ItemId { get; set; }

	public string? AuthorId { get; set; }

	public int Page { get; set; }

	public GalleryQuery Clone()
	{
		return (GalleryQuery)MemberwiseClone();
	}
}
