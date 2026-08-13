using System.Collections.Generic;
using System.Linq;

namespace EchoSim.Sim.Validation;

public static class FindingExtensions
{
	public static int ErrorCount(this IEnumerable<Finding> findings)
	{
		return findings.Count((Finding f) => f.Severity == Severity.Error);
	}

	public static int WarningCount(this IEnumerable<Finding> findings)
	{
		return findings.Count((Finding f) => f.Severity == Severity.Warning);
	}
}
