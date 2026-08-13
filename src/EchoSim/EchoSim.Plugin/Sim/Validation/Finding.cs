namespace EchoSim.Sim.Validation;

public readonly record struct Finding(Severity Severity, string Check, string Message, string? Subject = null);
