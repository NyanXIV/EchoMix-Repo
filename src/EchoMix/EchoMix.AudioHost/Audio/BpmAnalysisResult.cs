namespace EchoMix.AudioHost.Audio;

public readonly record struct BpmAnalysisResult(float? Bpm, float? BeatGridOffsetSeconds);
