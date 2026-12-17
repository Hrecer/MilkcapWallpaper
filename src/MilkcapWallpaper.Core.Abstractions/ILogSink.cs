namespace MilkcapWallpaper.Core.Abstractions;

public interface ILogSink
{
	void Debug(string message, string category = null);

	void Info(string message, string category = null);

	void Warn(string message, string category = null);

	void Error(string message, string category = null);

	void Fatal(string message, string category = null);
}
