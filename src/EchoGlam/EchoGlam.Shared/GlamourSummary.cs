using System;

namespace EchoGlam.Shared;

public class GlamourSummary
{
	public string Id { get; set; } = string.Empty;

	public string Title { get; set; } = string.Empty;

	public string AuthorName { get; set; } = string.Empty;

	public string AuthorWorld { get; set; } = string.Empty;

	public string AuthorId { get; set; } = string.Empty;

	public int Votes { get; set; }

	public int Favourites { get; set; }

	public uint JobId { get; set; }

	public byte Race { get; set; }

	public byte Tribe { get; set; }

	public byte Sex { get; set; }

	public string[] Tags { get; set; } = Array.Empty<string>();

	public int ImageCount { get; set; }

	public string ImageStamp { get; set; } = string.Empty;

	public long PublishedUtc { get; set; }

	public long UpdatedUtc { get; set; }

	public bool Voted { get; set; }

	public bool Favourited { get; set; }

	public bool Mine { get; set; }
}
