using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace EchoSim.Game;

public sealed record SlotDiff
{
	public required string Slot { get; init; }

	public GearPiece? From { get; init; }

	public GearPiece? To { get; init; }

	public string FromMelds { get; init; } = string.Empty;

	public string ToMelds { get; init; } = string.Empty;

	public string FromRelic { get; init; } = string.Empty;

	public string ToRelic { get; init; } = string.Empty;

	public bool ItemChanged => (From?.ItemId ?? 0) != (To?.ItemId ?? 0);

	public bool MeldsChanged => !string.Equals(FromMelds, ToMelds, StringComparison.Ordinal);

	public bool RelicChanged => !string.Equals(FromRelic, ToRelic, StringComparison.Ordinal);

	public bool AnyChange
	{
		get
		{
			if (!ItemChanged && !MeldsChanged)
			{
				return RelicChanged;
			}
			return true;
		}
	}

	[CompilerGenerated]
	[SetsRequiredMembers]
	private SlotDiff(SlotDiff original)
	{
		Slot = original.Slot;
		From = original.From;
		To = original.To;
		FromMelds = original.FromMelds;
		ToMelds = original.ToMelds;
		FromRelic = original.FromRelic;
		ToRelic = original.ToRelic;
	}
}
