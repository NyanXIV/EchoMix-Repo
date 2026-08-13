using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class SaveDjProfileMessage
{
	public string CharacterName { get; set; } = string.Empty;

	public string DjName { get; set; } = string.Empty;

	public string? Bio { get; set; }

	public List<SavedVenueDto> SavedVenues { get; set; } = new List<SavedVenueDto>();

	public List<string> Genres { get; set; } = new List<string>();

	public List<DjAvailabilityDayDto> Availability { get; set; } = new List<DjAvailabilityDayDto>();

	public float FrameColorR { get; set; } = 0.25f;

	public float FrameColorG { get; set; } = 0.85f;

	public float FrameColorB { get; set; } = 0.95f;

	public string FrameStyle { get; set; } = "Solid";

	public string NameEffect { get; set; } = "None";

	public float NameColorR { get; set; } = 0.25f;

	public float NameColorG { get; set; } = 0.85f;

	public float NameColorB { get; set; } = 0.95f;

	public string? AetherphoneNumber { get; set; }
}
