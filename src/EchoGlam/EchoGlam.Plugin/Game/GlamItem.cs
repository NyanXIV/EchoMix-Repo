namespace EchoGlam.Game;

public sealed record GlamItem(uint ItemId, string Name, ushort IconId, ushort ModelId, ushort ModelType, byte ModelVariant, ushort SubModelId, ushort SubModelType, byte SubModelVariant, int ItemLevel, byte DyeChannels, ushort RaceCategory, ulong JobMask)
{
	public bool IsNone => ItemId == 0;

	public bool HasPairedOffHand => SubModelId != 0;

	public bool IsDyeable => DyeChannels > 0;

	public static readonly GlamItem None = new GlamItem(0u, "Nothing", 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0uL);

	public bool UsableBy(uint jobId)
	{
		if (jobId < 64)
		{
			return (JobMask & (ulong)(1L << (int)jobId)) != 0;
		}
		return false;
	}
}
