using System.Collections.Generic;

namespace EchoSim.Shared;

public sealed class LogReportInfo
{
	public string Code { get; set; } = string.Empty;

	public string Title { get; set; } = string.Empty;

	public List<LogFightSummary> Fights { get; set; } = new List<LogFightSummary>();
}
