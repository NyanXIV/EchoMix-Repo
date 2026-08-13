using System;
using System.Threading;
using System.Threading.Tasks;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace EchoMix.AudioHost.Audio.ExternalInput;

public sealed class ExternalInputCapture : IExternalAudioSource, IDisposable
{
	private const int MaxRecoveryAttempts = 5;

	private static readonly TimeSpan[] RecoveryDelays = new TimeSpan[5]
	{
		TimeSpan.Zero,
		TimeSpan.FromMilliseconds(150L),
		TimeSpan.FromMilliseconds(300L),
		TimeSpan.FromMilliseconds(600L),
		TimeSpan.FromMilliseconds(1200L)
	};

	private readonly MMDevice device;

	private readonly object captureGate = new object();

	private readonly ManualResetEventSlim stoppedSignal = new ManualResetEventSlim(initialState: false);

	private WasapiCapture capture;

	private volatile bool running;

	private volatile bool recovering;

	private volatile bool disposed;

	public string DeviceName { get; }

	public string SourceName => DeviceName;

	public WaveFormat WaveFormat { get; }

	public bool IsRunning => running;

	public bool IsAlive
	{
		get
		{
			if (!running)
			{
				return recovering;
			}
			return true;
		}
	}

	public BufferedWaveProvider WaveProvider { get; }

	public ExternalInputCapture(MMDevice device)
	{
		this.device = device;
		DeviceName = device.FriendlyName;
		capture = new WasapiCapture(device);
		WaveFormat = capture.WaveFormat;
		WaveProvider = new BufferedWaveProvider(WaveFormat)
		{
			BufferDuration = TimeSpan.FromSeconds(1L),
			DiscardOnBufferOverflow = true
		};
		AttachHandlers(capture);
	}

	private void AttachHandlers(WasapiCapture target)
	{
		target.DataAvailable += delegate(object? _, WaveInEventArgs e)
		{
			if (running && e.BytesRecorded > 0 && target.WaveFormat.Equals(WaveFormat))
			{
				WaveProvider.AddSamples(e.Buffer, 0, e.BytesRecorded);
			}
		};
		target.RecordingStopped += delegate(object? _, StoppedEventArgs e)
		{
			OnRecordingStopped(target, e.Exception);
		};
	}

	public void Start()
	{
		running = true;
		capture.StartRecording();
	}

	private void OnRecordingStopped(WasapiCapture stopped, Exception? error)
	{
		bool isCurrent;
		lock (captureGate)
		{
			isCurrent = stopped == capture;
		}
		if (isCurrent)
		{
			bool wasRunning = running;
			running = false;
			if (disposed)
			{
				stoppedSignal.Set();
			}
			else if (wasRunning)
			{
				recovering = true;
				TryRecoverAsync(error);
			}
		}
	}

	private async Task TryRecoverAsync(Exception? firstError)
	{
		try
		{
			for (int attempt = 0; attempt < 5; attempt++)
			{
				if (disposed)
				{
					break;
				}
				TimeSpan delay = RecoveryDelays[Math.Min(attempt, RecoveryDelays.Length - 1)];
				if (delay > TimeSpan.Zero)
				{
					await Task.Delay(delay);
				}
				lock (captureGate)
				{
					if (disposed)
					{
						break;
					}
					try
					{
						WasapiCapture fresh = new WasapiCapture(device);
						AttachHandlers(fresh);
						fresh.StartRecording();
						WasapiCapture old = capture;
						capture = fresh;
						try
						{
							old.Dispose();
						}
						catch
						{
						}
						running = true;
						break;
					}
					catch
					{
					}
				}
			}
		}
		finally
		{
			recovering = false;
		}
	}

	public void Dispose()
	{
		disposed = true;
		bool wasRunning = running;
		running = false;
		WasapiCapture toStop;
		lock (captureGate)
		{
			toStop = capture;
		}
		if (wasRunning)
		{
			stoppedSignal.Reset();
			try
			{
				toStop.StopRecording();
			}
			catch
			{
			}
			if (!stoppedSignal.Wait(TimeSpan.FromSeconds(2L)))
			{
				Console.WriteLine("[EchoMix.AudioHost] " + DeviceName + ": capture thread didn't confirm it stopped within 2s - disposing anyway.");
			}
		}
		lock (captureGate)
		{
			try
			{
				toStop.Dispose();
			}
			catch
			{
			}
			try
			{
				device.Dispose();
			}
			catch
			{
			}
		}
		stoppedSignal.Dispose();
	}
}
