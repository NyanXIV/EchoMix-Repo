namespace EchoMix.Shared;

public sealed class ExternalInputModeStatusMessage
{
	public bool IsActive { get; set; }

	public string? Error { get; set; }

	public string? DeviceName { get; set; }

	public bool IsSecondActive { get; set; }

	public string? DeviceName2 { get; set; }
}
