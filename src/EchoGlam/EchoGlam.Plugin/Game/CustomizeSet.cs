using System;

namespace EchoGlam.Game;

public sealed class CustomizeSet
{
	public const int Length = 26;

	public byte[] Data { get; }

	public byte this[CustomizeIndex index]
	{
		get
		{
			return Data[(int)index];
		}
		set
		{
			Data[(int)index] = value;
		}
	}

	public CustomizeSet()
	{
		Data = new byte[26];
	}

	public CustomizeSet(byte[] data)
	{
		Data = new byte[26];
		Array.Copy(data, Data, Math.Min(data.Length, 26));
	}

	public CustomizeSet Clone()
	{
		return new CustomizeSet(Data);
	}

	public bool SameAs(CustomizeSet other)
	{
		return ((ReadOnlySpan<byte>)Data.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)other.Data);
	}

	public string ToBase64()
	{
		return Convert.ToBase64String(Data);
	}

	public static CustomizeSet? FromBase64(string text)
	{
		try
		{
			byte[] bytes = Convert.FromBase64String(text);
			return (bytes.Length >= 26) ? new CustomizeSet(bytes) : null;
		}
		catch (FormatException)
		{
			return null;
		}
	}
}
