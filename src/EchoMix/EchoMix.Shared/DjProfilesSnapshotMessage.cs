using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class DjProfilesSnapshotMessage
{
	public List<DjProfileSummaryDto> Profiles { get; set; } = new List<DjProfileSummaryDto>();

	public string? Error { get; set; }
}
