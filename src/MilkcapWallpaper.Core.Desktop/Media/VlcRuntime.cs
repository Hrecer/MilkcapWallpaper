using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using LibVLCSharp.Shared;
using MilkcapWallpaper.Core.Abstractions.Models;

namespace MilkcapWallpaper.Core.Desktop.Media;

internal static class VlcRuntime
{
	private static readonly object InitializeLock = new object();

	private static bool initialized;

	private static int hardwareDecodingEnabled = 1;

	public static bool IsHardwareDecodingEnabled => Volatile.Read(ref hardwareDecodingEnabled) == 1;

	public static string HardwareDecoderOption => IsHardwareDecodingEnabled ? "--avcodec-hw=any" : "--avcodec-hw=none";

	public static bool TryFallbackToSoftwareDecoding()
	{
		if (Interlocked.Exchange(ref hardwareDecodingEnabled, 0) == 1)
		{
			Logger.Debug("Hardware decoding failed; switching dynamic wallpapers to software decoding.", "DynamicWallpaper");
			return true;
		}
		return false;
	}

	public static bool TryInitialize(out string errorMessage)
	{
		errorMessage = null;
		lock (InitializeLock)
		{
			if (initialized)
			{
				return true;
			}
			string nativeDirectory = GetNativeDirectory();
			string libvlcPath = Path.Combine(nativeDirectory, "libvlc.dll");
			string corePath = Path.Combine(nativeDirectory, "libvlccore.dll");
			if (!File.Exists(libvlcPath) || !File.Exists(corePath))
			{
				errorMessage = BuildMissingNativeLibraryMessage(nativeDirectory);
				return false;
			}
			try
			{
				LibVLCSharp.Shared.Core.Initialize(nativeDirectory);
				initialized = true;
				return true;
			}
			catch (Exception ex)
			{
				errorMessage = "VLC runtime initialization failed: " + ex.Message;
				return false;
			}
		}
	}

	public static LibVLC CreateWallpaperLibVlc(bool keepScreenOn, params string[] options)
	{
		List<string> list = new List<string>();
		if (options != null)
		{
			list.AddRange(options.Where((string option) => !string.IsNullOrWhiteSpace(option)));
		}
		if (!list.Any((string option) => option.StartsWith("--avcodec-hw", StringComparison.OrdinalIgnoreCase)))
		{
			list.Add(HardwareDecoderOption);
		}
		if (!list.Any((string option) => string.Equals(option, "--no-video-title-show", StringComparison.OrdinalIgnoreCase)))
		{
			list.Add("--no-video-title-show");
		}
		if (keepScreenOn)
		{
			list.Add("--no-disable-screensaver");
		}
		Logger.Debug("Create LibVLC with options: " + string.Join(" ", list), "DynamicWallpaper");
		return new LibVLC(list.ToArray());
	}

	private static string GetNativeDirectory()
	{
		string path = (Environment.Is64BitProcess ? "win-x64" : "win-x86");
		return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "libvlc", path);
	}

	private static string BuildMissingNativeLibraryMessage(string nativeDirectory)
	{
		string currentArch = (Environment.Is64BitProcess ? "x64" : "x86");
		string otherArch = (Environment.Is64BitProcess ? "win-x86" : "win-x64");
		string otherArchPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "libvlc", otherArch);
		if (!Environment.Is64BitProcess && Directory.Exists(otherArchPath))
		{
			return "The process is running as x86, but the output folder only contains the x64 VLC runtime. Build as x64, or add libvlc\\win-x86 runtime files to the output folder.";
		}
		return "Missing VLC runtime for the current " + currentArch + " process: " + nativeDirectory + ". Ensure libvlc.dll and libvlccore.dll exist in that directory.";
	}
}
