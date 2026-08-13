using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace EchoGlam.Game;

public sealed class Screenshots
{
	private volatile bool hiding;

	private static string? resolved;

	public bool Hiding => hiding;

	public static string Directory
	{
		get
		{
			if (resolved != null)
			{
				return resolved;
			}
			foreach (string candidate in Candidates())
			{
				if (System.IO.Directory.Exists(candidate))
				{
					resolved = candidate;
					return resolved;
				}
			}
			return Candidates().First();
		}
	}

	public static bool DirectoryExists => System.IO.Directory.Exists(Directory);

	public bool ShouldDraw()
	{
		return !hiding;
	}

	private static IEnumerable<string> Candidates()
	{
		yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "My Games\\FINAL FANTASY XIV - A Realm Reborn\\screenshots");
		string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
		yield return Path.Combine(profile, "Documents", "My Games\\FINAL FANTASY XIV - A Realm Reborn\\screenshots");
		yield return Path.Combine(profile, "OneDrive", "Documents", "My Games\\FINAL FANTASY XIV - A Realm Reborn\\screenshots");
	}

	public static List<string> Recent(int count)
	{
		try
		{
			if (!DirectoryExists)
			{
				return new List<string>();
			}
			return (from f in (from f in new DirectoryInfo(Directory).EnumerateFiles().Where(delegate(FileInfo f)
					{
						switch (f.Extension)
						{
						case ".png":
						case ".jpg":
						case ".jpeg":
						case ".PNG":
						case ".JPG":
						case ".JPEG":
							return true;
						default:
							return false;
						}
					})
					orderby f.LastWriteTimeUtc descending
					select f).Take(count)
				select f.FullName).ToList();
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning("[EchoGlam] Could not read the screenshots folder: " + ex.Message, Array.Empty<object>());
			return new List<string>();
		}
	}

	private static DateTime NewestWriteTime()
	{
		try
		{
			if (!DirectoryExists)
			{
				return DateTime.MinValue;
			}
			return (from f in new DirectoryInfo(Directory).EnumerateFiles()
				select f.LastWriteTimeUtc).DefaultIfEmpty(DateTime.MinValue).Max();
		}
		catch (Exception)
		{
			return DateTime.MinValue;
		}
	}

	public async Task<(string? Path, string? Problem)> CaptureAsync()
	{
		hiding = true;
		bool uiWasVisible = await Plugin.Framework.RunOnTick<bool>((Func<bool>)(() => SetGameUi(visible: false)), default(TimeSpan), 0, default(CancellationToken)).ConfigureAwait(continueOnCapturedContext: false);
		(string?, string?) result;
		try
		{
			int num;
			_ = num - 1;
			_ = 2;
			try
			{
				await Task.Delay(450).ConfigureAwait(continueOnCapturedContext: false);
				byte[] png = null;
				string problem = null;
				await Plugin.Framework.RunOnTick<byte[]>((Func<byte[]>)(() => png = WindowCapture.Capture(out problem)), default(TimeSpan), 0, default(CancellationToken)).ConfigureAwait(continueOnCapturedContext: false);
				if (png == null)
				{
					Plugin.Log.Warning("[EchoGlam] Screenshot: " + problem, Array.Empty<object>());
					result = (null, problem ?? "The screenshot couldn't be taken.");
				}
				else
				{
					string path = Path.Combine(Path.GetTempPath(), $"echoglam-capture-{DateTime.UtcNow:yyyyMMdd-HHmmss}.png");
					await File.WriteAllBytesAsync(path, png).ConfigureAwait(continueOnCapturedContext: false);
					Plugin.Log.Information($"[EchoGlam] Screenshot: captured {png.Length / 1024}KB to {path}.", Array.Empty<object>());
					result = (path, null);
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.Error(ex, "[EchoGlam] Screenshot capture failed", Array.Empty<object>());
				result = (null, "The screenshot couldn't be taken: " + ex.Message);
			}
		}
		finally
		{
			hiding = false;
			if (uiWasVisible)
			{
				await Plugin.Framework.RunOnTick<bool>((Func<bool>)(() => SetGameUi(visible: true)), default(TimeSpan), 0, default(CancellationToken)).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		return result;
	}

	private unsafe static bool SetGameUi(bool visible)
	{
		try
		{
			RaptureAtkModule* module = RaptureAtkModule.Instance();
			if (module == null)
			{
				return false;
			}
			bool was = ((RaptureAtkModule)module).IsUiVisible;
			((RaptureAtkModule)module).IsUiVisible = visible;
			return was;
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning("[EchoGlam] Couldn't toggle the game UI: " + ex.Message, Array.Empty<object>());
			return false;
		}
	}
}
