namespace EchoMix.Shared;

public sealed class SavedVenueDto
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string DataCenter { get; set; } = string.Empty;

	public string World { get; set; } = string.Empty;

	public string HousingArea { get; set; } = string.Empty;

	public string Ward { get; set; } = string.Empty;

	public string Plot { get; set; } = string.Empty;

	public bool IsApartment { get; set; }

	public bool Subdivision { get; set; }
}
