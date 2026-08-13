namespace EchoMix.Shared;

public static class PipeNaming
{
	public static string ForProcess(int processId)
	{
		return $"EchoMixAudioHost_{processId}";
	}
}
