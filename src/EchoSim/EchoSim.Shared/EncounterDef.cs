namespace EchoSim.Shared;

public sealed record EncounterDef(string Key, string Name, string Short, uint TerritoryId, string Category, int Phase = 0);
