using System;
using System.Security.Cryptography;
using System.Text;

namespace EchoMix.Shared;

public static class PasswordHasher
{
	public static string Hash(string? password)
	{
		return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password ?? string.Empty)));
	}

	public static bool Verify(string hash, string candidateHash)
	{
		return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(hash), Encoding.UTF8.GetBytes(candidateHash));
	}
}
