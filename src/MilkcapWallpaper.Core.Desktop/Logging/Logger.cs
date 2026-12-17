using MilkcapWallpaper.Core.Abstractions;

namespace MilkcapWallpaper.Core.Desktop;

internal static class Logger
{
	public static ILogSink Sink { get; set; }

	public static void Debug(string message, string category = null) => Sink?.Debug(message, category);

	public static void Info(string message, string category = null) => Sink?.Info(message, category);

	public static void Warn(string message, string category = null) => Sink?.Warn(message, category);

	public static void Error(string message, string category = null) => Sink?.Error(message, category);

	public static void Fatal(string message, string category = null) => Sink?.Fatal(message, category);
}
