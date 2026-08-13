using System;
using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class PublicShowEntryDto
{
	public string RoomCode { get; set; } = string.Empty;

	public string? ShowName { get; set; }

	public string? DjName { get; set; }

	public DateTime LiveSinceUtc { get; set; }

	public int ListenerCount { get; set; }

	public bool IsVenueShow { get; set; }

	public string? VenueName { get; set; }

	public string? VenueDataCenter { get; set; }

	public string? VenueWorld { get; set; }

	public string? VenueHousingArea { get; set; }

	public string? VenueWard { get; set; }

	public string? VenuePlot { get; set; }

	public bool VenueIsApartment { get; set; }

	public bool VenueSubdivision { get; set; }

	public string? HostCharacterName { get; set; }

	public float ProximityRange { get; set; }

	public bool HasPassword { get; set; }

	public string? ImageBase64 { get; set; }

	public List<string> Genres { get; set; } = new List<string>();
}
