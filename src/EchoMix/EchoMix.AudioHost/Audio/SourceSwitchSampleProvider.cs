using NAudio.Wave;

namespace EchoMix.AudioHost.Audio;

public sealed class SourceSwitchSampleProvider : ISampleProvider
{
	private readonly ISampleProvider primary;

	private volatile ISampleProvider? secondary;

	private volatile bool useSecondary;

	public WaveFormat WaveFormat { get; }

	public ISampleProvider? Secondary
	{
		get
		{
			return secondary;
		}
		set
		{
			secondary = value;
		}
	}

	public bool UseSecondary
	{
		get
		{
			return useSecondary;
		}
		set
		{
			useSecondary = value;
		}
	}

	public SourceSwitchSampleProvider(ISampleProvider primary)
	{
		this.primary = primary;
		WaveFormat = primary.WaveFormat;
	}

	public int Read(float[] buffer, int offset, int count)
	{
		ISampleProvider sampleProvider = (useSecondary ? secondary : null);
		return (sampleProvider ?? primary).Read(buffer, offset, count);
	}
}
