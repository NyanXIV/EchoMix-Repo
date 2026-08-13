namespace EchoMix.Shared;

public sealed class StartExternalInputModeCommand
{
	public string DeviceId { get; set; } = string.Empty;

	public string? ProcessName { get; set; }

	public string? DeviceId2 { get; set; }
}
