namespace EchoMix.Shared;

public sealed class SetAutoDjCommand
{
	public bool Enabled { get; set; }

	public float FadeSeconds { get; set; } = 6f;
}
