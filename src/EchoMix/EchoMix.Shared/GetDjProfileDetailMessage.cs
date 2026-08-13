namespace EchoMix.Shared;

public sealed class GetDjProfileDetailMessage
{
	public string Id { get; set; } = string.Empty;

	public string? RequesterCharacterName { get; set; }
}
