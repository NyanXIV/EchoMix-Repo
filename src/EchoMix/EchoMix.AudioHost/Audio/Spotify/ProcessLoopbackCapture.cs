using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using EchoMix.AudioHost.Audio.ExternalInput;
using NAudio.Wave;

namespace EchoMix.AudioHost.Audio.Spotify;

public sealed class ProcessLoopbackCapture : IExternalAudioSource, IDisposable
{
	private struct WAVEFORMATEX
	{
		public ushort wFormatTag;

		public ushort nChannels;

		public uint nSamplesPerSec;

		public uint nAvgBytesPerSec;

		public ushort nBlockAlign;

		public ushort wBitsPerSample;

		public ushort cbSize;
	}

	private enum AUDIOCLIENT_ACTIVATION_TYPE
	{
		AUDIOCLIENT_ACTIVATION_TYPE_DEFAULT,
		AUDIOCLIENT_ACTIVATION_TYPE_PROCESS_LOOPBACK
	}

	private enum PROCESS_LOOPBACK_MODE
	{
		PROCESS_LOOPBACK_MODE_INCLUDE_TARGET_PROCESS_TREE,
		PROCESS_LOOPBACK_MODE_EXCLUDE_TARGET_PROCESS_TREE
	}

	private struct AUDIOCLIENT_PROCESS_LOOPBACK_PARAMS
	{
		public uint TargetProcessId;

		public PROCESS_LOOPBACK_MODE ProcessLoopbackMode;
	}

	private struct AUDIOCLIENT_ACTIVATION_PARAMS
	{
		public AUDIOCLIENT_ACTIVATION_TYPE ActivationType;

		public AUDIOCLIENT_PROCESS_LOOPBACK_PARAMS ProcessLoopbackParams;
	}

	private struct PROPVARIANT_BLOB
	{
		public ushort vt;

		public ushort wReserved1;

		public ushort wReserved2;

		public ushort wReserved3;

		public uint cbSize;

		public uint padding;

		public nint pBlobData;
	}

	[ComImport]
	[Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IActivateAudioInterfaceCompletionHandler
	{
		[PreserveSig]
		int ActivateCompleted(IActivateAudioInterfaceAsyncOperation activateOperation);
	}

	[ComImport]
	[Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IActivateAudioInterfaceAsyncOperation
	{
		void GetActivateResult(out int activateResult, [MarshalAs(UnmanagedType.IUnknown)] out object activatedInterface);
	}

	[ComImport]
	[Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IAudioClient
	{
		void Initialize(int shareMode, int streamFlags, long bufferDuration, long periodicity, nint format, nint audioSessionGuid);

		void GetBufferSize(out uint numBufferFrames);

		void GetStreamLatency(out long latency);

		void GetCurrentPadding(out uint numPaddingFrames);

		void IsFormatSupported(int shareMode, nint format, out nint closestMatch);

		void GetMixFormat(out nint deviceFormat);

		void GetDevicePeriod(out long defaultDevicePeriod, out long minimumDevicePeriod);

		void Start();

		void Stop();

		void Reset();

		void SetEventHandle(nint eventHandle);

		void GetService([In] ref Guid interfaceId, [MarshalAs(UnmanagedType.IUnknown)] out object service);
	}

	[ComImport]
	[Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IAudioCaptureClient
	{
		void GetBuffer(out nint dataBuffer, out uint numFramesToRead, out uint flags, out ulong devicePosition, out ulong qpcPosition);

		void ReleaseBuffer(uint numFramesRead);

		void GetNextPacketSize(out uint numFramesInNextPacket);
	}

	private sealed class ActivationCompletionHandler : IActivateAudioInterfaceCompletionHandler
	{
		private readonly TaskCompletionSource<(int Hr, object? Iface)> tcs = new TaskCompletionSource<(int, object)>(TaskCreationOptions.RunContinuationsAsynchronously);

		public Task<(int Hr, object? Iface)> Task => tcs.Task;

		public int ActivateCompleted(IActivateAudioInterfaceAsyncOperation activateOperation)
		{
			try
			{
				activateOperation.GetActivateResult(out int hr, out object iface);
				tcs.TrySetResult((hr, iface));
			}
			catch (Exception exception)
			{
				tcs.TrySetException(exception);
			}
			return 0;
		}
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct PROCESSENTRY32
	{
		public uint dwSize;

		public uint cntUsage;

		public uint th32ProcessID;

		public nint th32DefaultHeapID;

		public uint th32ModuleID;

		public uint cntThreads;

		public uint th32ParentProcessID;

		public int pcPriClassBase;

		public uint dwFlags;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
		public string szExeFile;
	}

	private const int SampleRate = 44100;

	private const int Channels = 2;

	private const int BitsPerSample = 32;

	private const int BlockAlign = 8;

	private readonly int targetProcessId;

	private IAudioClient? audioClient;

	private IAudioCaptureClient? captureClient;

	private nint formatPtr;

	private Thread? captureThread;

	private volatile bool running;

	private const float NearFullThreshold = 0.9f;

	private static readonly TimeSpan OverflowRecoveryWindow = TimeSpan.FromSeconds(2L);

	private DateTime? nearFullSinceUtc;

	private static readonly TimeSpan DiscardLogInterval = TimeSpan.FromSeconds(30L);

	private DateTime discardLogWindowStartUtc = DateTime.UtcNow;

	private int packetsDiscardedInWindow;

	private int packetsProcessedInWindow;

	private const string VirtualAudioDeviceProcessLoopback = "VAD\\Process_Loopback";

	private const ushort WAVE_FORMAT_IEEE_FLOAT = 3;

	private const int AUDCLNT_SHAREMODE_SHARED = 0;

	private const int AUDCLNT_STREAMFLAGS_LOOPBACK = 131072;

	private const uint AUDCLNT_BUFFERFLAGS_SILENT = 2u;

	private const ushort VT_BLOB = 65;

	private const uint TH32CS_SNAPPROCESS = 2u;

	public WaveFormat WaveFormat { get; } = NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);

	public BufferedWaveProvider WaveProvider { get; } = new BufferedWaveProvider(NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(44100, 2))
	{
		BufferDuration = TimeSpan.FromSeconds(1L),
		DiscardOnBufferOverflow = true
	};

	public bool IsRunning => running;

	public bool IsAlive => IsRunning;

	public string SourceName { get; }

	public ProcessLoopbackCapture(int targetProcessId, string sourceName)
	{
		this.targetProcessId = targetProcessId;
		SourceName = sourceName;
	}

	public static bool TryFindProcessId(string processName, out int processId, out string? error)
	{
		Process[] candidates;
		try
		{
			candidates = Process.GetProcessesByName(processName);
		}
		catch
		{
			candidates = Array.Empty<Process>();
		}
		if (candidates.Length == 0)
		{
			processId = 0;
			error = processName + " isn't running - launch it and try again.";
			return false;
		}
		try
		{
			Dictionary<int, int> parentById = GetParentProcessIds(candidates.Select((Process p) => p.Id));
			HashSet<int> candidateIds = candidates.Select((Process p) => p.Id).ToHashSet();
			Process[] array = candidates;
			foreach (Process candidate in array)
			{
				if (!parentById.TryGetValue(candidate.Id, out var parentId) || !candidateIds.Contains(parentId))
				{
					processId = candidate.Id;
					error = null;
					return true;
				}
			}
		}
		catch
		{
		}
		processId = candidates.Min((Process p) => p.Id);
		error = null;
		return true;
	}

	public async Task<(bool Ok, string? Error)> StartAsync()
	{
		try
		{
			AUDIOCLIENT_ACTIVATION_PARAMS activationParams = new AUDIOCLIENT_ACTIVATION_PARAMS
			{
				ActivationType = AUDIOCLIENT_ACTIVATION_TYPE.AUDIOCLIENT_ACTIVATION_TYPE_PROCESS_LOOPBACK,
				ProcessLoopbackParams = new AUDIOCLIENT_PROCESS_LOOPBACK_PARAMS
				{
					TargetProcessId = (uint)targetProcessId,
					ProcessLoopbackMode = PROCESS_LOOPBACK_MODE.PROCESS_LOOPBACK_MODE_INCLUDE_TARGET_PROCESS_TREE
				}
			};
			nint activationParamsPtr = Marshal.AllocHGlobal(Marshal.SizeOf<AUDIOCLIENT_ACTIVATION_PARAMS>());
			try
			{
				Marshal.StructureToPtr(activationParams, activationParamsPtr, fDeleteOld: false);
				PROPVARIANT_BLOB propvariant = new PROPVARIANT_BLOB
				{
					vt = 65,
					cbSize = (uint)Marshal.SizeOf<AUDIOCLIENT_ACTIVATION_PARAMS>(),
					pBlobData = activationParamsPtr
				};
				nint propvariantPtr = Marshal.AllocHGlobal(Marshal.SizeOf<PROPVARIANT_BLOB>());
				try
				{
					Marshal.StructureToPtr(propvariant, propvariantPtr, fDeleteOld: false);
					ActivationCompletionHandler handler = new ActivationCompletionHandler();
					Guid riid = typeof(IAudioClient).GUID;
					ActivateAudioInterfaceAsync("VAD\\Process_Loopback", ref riid, propvariantPtr, handler, out IActivateAudioInterfaceAsyncOperation _);
					var (hr, iface) = await handler.Task.ConfigureAwait(continueOnCapturedContext: false);
					if (hr != 0 || iface == null)
					{
						return (Ok: false, Error: $"Windows denied audio capture for this process (0x{hr:X8}).");
					}
					audioClient = (IAudioClient)iface;
				}
				finally
				{
					Marshal.FreeHGlobal(propvariantPtr);
				}
			}
			finally
			{
				Marshal.FreeHGlobal(activationParamsPtr);
			}
			WAVEFORMATEX structure = new WAVEFORMATEX
			{
				wFormatTag = 3,
				nChannels = 2,
				nSamplesPerSec = 44100u,
				wBitsPerSample = 32,
				nBlockAlign = 8,
				nAvgBytesPerSec = 352800u,
				cbSize = 0
			};
			formatPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WAVEFORMATEX>());
			Marshal.StructureToPtr(structure, formatPtr, fDeleteOld: false);
			audioClient.Initialize(0, 131072, 2000000L, 0L, formatPtr, IntPtr.Zero);
			Guid captureGuid = typeof(IAudioCaptureClient).GUID;
			audioClient.GetService(ref captureGuid, out object captureObj);
			captureClient = (IAudioCaptureClient)captureObj;
			audioClient.Start();
			running = true;
			captureThread = new Thread(CaptureLoop)
			{
				IsBackground = true,
				Name = "EchoMix-ProcessCapture-" + SourceName
			};
			captureThread.Start();
			return (Ok: true, Error: null);
		}
		catch (DllNotFoundException)
		{
			return (Ok: false, Error: "This needs Windows 10 (2004) or later.");
		}
		catch (EntryPointNotFoundException)
		{
			return (Ok: false, Error: "This needs Windows 10 (2004) or later.");
		}
		catch (Exception ex3)
		{
			return (Ok: false, Error: "Couldn't start capturing " + SourceName + "'s audio: " + ex3.Message);
		}
	}

	private void CaptureLoop()
	{
		byte[] buffer = new byte[352800];
		while (running)
		{
			try
			{
				captureClient.GetNextPacketSize(out var framesAvailable);
				if (framesAvailable == 0)
				{
					Thread.Sleep(5);
					continue;
				}
				captureClient.GetBuffer(out var dataPtr, out var numFrames, out var flags, out var _, out var _);
				int byteCount = checked((int)numFrames * 8);
				if (buffer.Length < byteCount)
				{
					buffer = new byte[byteCount];
				}
				if ((flags & 2) != 0)
				{
					Array.Clear(buffer, 0, byteCount);
				}
				else
				{
					Marshal.Copy(dataPtr, buffer, 0, byteCount);
				}
				captureClient.ReleaseBuffer(numFrames);
				packetsProcessedInWindow++;
				if (WaveProvider.BufferedBytes + byteCount > WaveProvider.BufferLength)
				{
					packetsDiscardedInWindow++;
				}
				WaveProvider.AddSamples(buffer, 0, byteCount);
				CheckBufferHealth();
				LogDiscardsIfDue();
			}
			catch
			{
				running = false;
			}
		}
	}

	private void CheckBufferHealth()
	{
		TimeSpan nearFullCeiling = TimeSpan.FromTicks((long)((float)WaveProvider.BufferDuration.Ticks * 0.9f));
		if (WaveProvider.BufferedDuration < nearFullCeiling)
		{
			nearFullSinceUtc = null;
			return;
		}
		DateTime valueOrDefault = nearFullSinceUtc.GetValueOrDefault();
		if (!nearFullSinceUtc.HasValue)
		{
			valueOrDefault = DateTime.UtcNow;
			nearFullSinceUtc = valueOrDefault;
		}
		if (!(DateTime.UtcNow - nearFullSinceUtc.Value < OverflowRecoveryWindow))
		{
			Console.WriteLine("[EchoMix.AudioHost] " + SourceName + "'s capture buffer looked stuck (chronic overflow) - resetting it.");
			WaveProvider.ClearBuffer();
			nearFullSinceUtc = null;
		}
	}

	private void LogDiscardsIfDue()
	{
		DateTime now = DateTime.UtcNow;
		if (!(now - discardLogWindowStartUtc < DiscardLogInterval))
		{
			if (packetsDiscardedInWindow > 0)
			{
				Console.WriteLine($"[EchoMix.AudioHost] {SourceName}'s capture buffer discarded {packetsDiscardedInWindow} of {packetsProcessedInWindow} incoming audio packet(s) in the last ~{DiscardLogInterval.TotalSeconds:0}s (buffer running full - producer/consumer clock drift).");
			}
			discardLogWindowStartUtc = now;
			packetsDiscardedInWindow = 0;
			packetsProcessedInWindow = 0;
		}
	}

	public void Dispose()
	{
		running = false;
		captureThread?.Join();
		try
		{
			audioClient?.Stop();
		}
		catch
		{
		}
		if (captureClient != null)
		{
			Marshal.ReleaseComObject(captureClient);
		}
		if (audioClient != null)
		{
			Marshal.ReleaseComObject(audioClient);
		}
		if (formatPtr != IntPtr.Zero)
		{
			Marshal.FreeHGlobal(formatPtr);
		}
	}

	[DllImport("Mmdevapi.dll", ExactSpelling = true, PreserveSig = false)]
	private static extern void ActivateAudioInterfaceAsync([MarshalAs(UnmanagedType.LPWStr)] string deviceInterfacePath, [In] ref Guid riid, nint activationParams, IActivateAudioInterfaceCompletionHandler completionHandler, out IActivateAudioInterfaceAsyncOperation activationOperation);

	private static Dictionary<int, int> GetParentProcessIds(IEnumerable<int> pids)
	{
		Dictionary<int, int> result = new Dictionary<int, int>();
		HashSet<int> wanted = pids.ToHashSet();
		nint snapshot = CreateToolhelp32Snapshot(2u, 0u);
		if (snapshot == IntPtr.Zero || snapshot == new IntPtr(-1))
		{
			return result;
		}
		try
		{
			PROCESSENTRY32 entry = new PROCESSENTRY32
			{
				dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32>()
			};
			if (Process32First(snapshot, ref entry))
			{
				do
				{
					if (wanted.Contains((int)entry.th32ProcessID))
					{
						result[(int)entry.th32ProcessID] = (int)entry.th32ParentProcessID;
					}
				}
				while (Process32Next(snapshot, ref entry));
			}
		}
		finally
		{
			CloseHandle(snapshot);
		}
		return result;
	}

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern nint CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

	[DllImport("kernel32.dll")]
	private static extern bool Process32First(nint hSnapshot, ref PROCESSENTRY32 lppe);

	[DllImport("kernel32.dll")]
	private static extern bool Process32Next(nint hSnapshot, ref PROCESSENTRY32 lppe);

	[DllImport("kernel32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool CloseHandle(nint hObject);
}
