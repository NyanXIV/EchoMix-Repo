namespace EchoSim.Game;

public static class RelayEndpoints
{
	public const string Live = "https://echoxiv.com/api/echosim";

	public const string Dev = "https://echoxiv.com/api/echosim-dev";

	public const bool CanChoose = false;

	private const string Default = "https://echoxiv.com/api/echosim";

	public static string BaseUrl { get; private set; } = "https://echoxiv.com/api/echosim";

	public static bool UsingLive => BaseUrl == "https://echoxiv.com/api/echosim";

	public static void Choose(bool live)
	{
	}
}
