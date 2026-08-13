using System;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace EchoMix.Shared;

public static class RelayTls
{
	public static bool ValidatePinnedCertificate(X509Certificate? certificate)
	{
		if (certificate == null || string.IsNullOrEmpty("B596524F96A39FA307DADB0017ED053AD8C1799DA6E32F4AC365F70DC853EE15"))
		{
			return false;
		}
		return string.Equals(Convert.ToHexString(certificate.GetCertHash(HashAlgorithmName.SHA256)), "B596524F96A39FA307DADB0017ED053AD8C1799DA6E32F4AC365F70DC853EE15", StringComparison.OrdinalIgnoreCase);
	}
}
