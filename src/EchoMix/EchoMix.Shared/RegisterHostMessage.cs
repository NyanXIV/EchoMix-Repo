namespace EchoMix.Shared;

public sealed class RegisterHostMessage
{
	public string? RoomCode { get; set; }

	public bool IsCoHostJoin { get; set; }

	public string PasswordHash { get; set; } = string.Empty;

	public string HostPasswordHash { get; set; } = string.Empty;

	public string DjName { get; set; } = string.Empty;

	public string CharacterName { get; set; } = string.Empty;

	public bool IsProximityAudio { get; set; } = true;

	public float ProximityRange { get; set; } = 30f;

	public int SampleRate { get; set; }

	public bool IsPubliclyListed { get; set; }

	public string? ShowName { get; set; }

	public string? VenueName { get; set; }

	public string? VenueDataCenter { get; set; }

	public string? VenueWorld { get; set; }

	public string? VenueHousingArea { get; set; }

	public string? VenueWard { get; set; }

	public string? VenuePlot { get; set; }

	public bool VenueIsApartment { get; set; }

	public bool VenueSubdivision { get; set; }
}
