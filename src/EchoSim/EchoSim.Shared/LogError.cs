namespace EchoSim.Shared;

public sealed class LogError
{
	public string Message { get; set; } = string.Empty;

	public static LogError From(string message)
	{
		return new LogError
		{
			Message = message
		};
	}
}
