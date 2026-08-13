using System;
using System.Collections.Generic;

namespace EchoGlam.Shared;

public sealed class GlamourSubmission
{
	public string Id { get; set; } = string.Empty;

	public string OwnerKey { get; set; } = string.Empty;

	public string Title { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	public string AuthorName { get; set; } = string.Empty;

	public string AuthorWorld { get; set; } = string.Empty;

	public uint JobId { get; set; }

	public byte Race { get; set; }

	public byte Tribe { get; set; }

	public byte Sex { get; set; }

	public string[] Tags { get; set; } = Array.Empty<string>();

	public List<GlamourSlotDto> Slots { get; set; } = new List<GlamourSlotDto>();

	public string? Appearance { get; set; }
}
