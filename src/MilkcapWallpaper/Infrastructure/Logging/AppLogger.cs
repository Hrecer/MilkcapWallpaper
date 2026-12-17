using System;
using System.IO;
using MilkcapWallpaper.Core.Abstractions;

namespace MilkcapWallpaper.Infrastructure.Logging;

// 文件日志实现，日志写入 AppData\Logs。
public sealed class FileLogger
{
	private readonly object gate = new object();

	private readonly string directory;

	private readonly string name;

	internal FileLogger(string name, string directory)
	{
		this.name = name;
		this.directory = directory;
	}

	public void Debug(string message, string category = null) => Write("DEBUG", category, message);

	public void Info(string message, string category = null) => Write("INFO", category, message);

	public void Warn(string message, string category = null) => Write("WARN", category, message);

	public void Error(string message, string category = null) => Write("ERROR", category, message);

	public void Fatal(string message, string category = null) => Write("FATAL", category, message);

	public long GetTotalBytes()
	{
		try
		{
			lock (gate)
			{
				if (!Directory.Exists(directory))
				{
					return 0;
				}
				long total = 0;
				foreach (string file in Directory.EnumerateFiles(directory))
				{
					try
					{
						total += new FileInfo(file).Length;
					}
					catch
					{
					}
				}
				return total;
			}
		}
		catch
		{
			return 0;
		}
	}

	public void ClearLogs()
	{
		try
		{
			lock (gate)
			{
				if (!Directory.Exists(directory))
				{
					return;
				}
				foreach (string file in Directory.EnumerateFiles(directory))
				{
					try
					{
						File.Delete(file);
					}
					catch
					{
					}
				}
			}
		}
		catch
		{
		}
	}

	private void Write(string level, string category, string message)
	{
		try
		{
			lock (gate)
			{
				Directory.CreateDirectory(directory);
				string file = Path.Combine(directory, $"{DateTime.Now:yyyy-MM-dd}-{name}.log");
				File.AppendAllText(file, $"{DateTime.Now:HH:mm:ss.fff} [{level}] [{category ?? "-"}] {message}\r\n");
			}
		}
		catch
		{
		}
	}
}

public sealed class AppLogger : ILogSink
{
	public static FileLogger Logger { get; } = new FileLogger("app", Path.Combine(App.AppdataDirPath, "Logs"));

	public void Debug(string message, string category = null) => Logger.Debug(message, category);

	public void Info(string message, string category = null) => Logger.Info(message, category);

	public void Warn(string message, string category = null) => Logger.Warn(message, category);

	public void Error(string message, string category = null) => Logger.Error(message, category);

	public void Fatal(string message, string category = null) => Logger.Fatal(message, category);
}
