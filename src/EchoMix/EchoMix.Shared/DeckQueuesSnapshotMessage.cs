namespace EchoMix.Shared;

public sealed class DeckQueuesSnapshotMessage
{
	public DeckQueueDto QueueA { get; set; } = new DeckQueueDto();

	public DeckQueueDto QueueB { get; set; } = new DeckQueueDto();
}
