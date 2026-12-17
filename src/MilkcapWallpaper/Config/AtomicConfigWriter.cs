using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MilkcapWallpaper.Infrastructure.Logging;
using Newtonsoft.Json.Linq;

namespace MilkcapWallpaper.Config;

internal sealed class AtomicConfigWriter
{
	private readonly string filePath;

	private readonly Encoding encoding;

	private readonly object syncRoot = new object();

	private Task<bool> pendingWrite = Task.FromResult(result: true);

	private bool preserveExistingBackup;

	internal bool CanSave { get; private set; } = true;

	internal AtomicConfigWriter(string filePath, Encoding encoding)
	{
		if (string.IsNullOrWhiteSpace(filePath))
		{
			throw new ArgumentException("A configuration path is required.", "filePath");
		}
		if (encoding == null)
		{
			throw new ArgumentNullException("encoding");
		}
		this.filePath = Path.GetFullPath(filePath);
		this.encoding = encoding;
	}

	internal T Load<T>(Func<string, T> deserialize, out bool isNew) where T : class
	{
		if (deserialize == null)
		{
			throw new ArgumentNullException("deserialize");
		}
		CanSave = false;
		isNew = false;
		T val = ReadCandidate(filePath, deserialize, out var missing, out var json);
		if (val != null)
		{
			CanSave = true;
			return val;
		}
		val = ReadCandidate(filePath + ".bak", deserialize, out var backupMissing, out json);
		if (val != null)
		{
			preserveExistingBackup = true;
			CanSave = true;
			SaveAsync(json);
			AppLogger.Logger.Debug("Loaded configuration backup path=" + filePath + ".bak", "Configuration");
			return val;
		}
		isNew = missing & backupMissing;
		CanSave = isNew;
		return null;
	}

	private T ReadCandidate<T>(string path, Func<string, T> deserialize, out bool missing, out string json) where T : class
	{
		missing = false;
		json = null;
		try
		{
			json = File.ReadAllText(path, encoding);
		}
		catch (FileNotFoundException)
		{
			missing = true;
			return null;
		}
		catch (DirectoryNotFoundException)
		{
			missing = true;
			return null;
		}
		catch (Exception readEx)
		{
			AppLogger.Logger.Debug("Read configuration failed path=" + path + ", error=" + readEx.GetType().Name, "Configuration");
			return null;
		}
		try
		{
			JObject.Parse(json);
			T val = deserialize(json);
			if (val == null)
			{
				throw new InvalidDataException("Configuration deserialization returned null.");
			}
			return val;
		}
		catch (Exception parseEx)
		{
			AppLogger.Logger.Debug("Read configuration failed path=" + path + ", error=" + parseEx.GetType().Name, "Configuration");
		}
		return null;
	}

	internal Task<bool> SaveAsync(string content, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (content == null)
		{
			throw new ArgumentNullException("content");
		}
		lock (syncRoot)
		{
			if (!CanSave)
			{
				return Task.FromResult(result: false);
			}
			pendingWrite = pendingWrite.ContinueWith((Task<bool> _) => SaveSnapshot(content, cancellationToken), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
			return pendingWrite;
		}
	}

	internal void FlushPendingWrites()
	{
		Task<bool> task;
		lock (syncRoot)
		{
			task = pendingWrite;
		}
		task.GetAwaiter().GetResult();
	}

	private bool SaveSnapshot(string content, CancellationToken cancellationToken)
	{
		string text = null;
		try
		{
			cancellationToken.ThrowIfCancellationRequested();
			string directoryName = Path.GetDirectoryName(filePath);
			Directory.CreateDirectory(directoryName);
			text = Path.Combine(directoryName, Path.GetFileName(filePath) + "." + Guid.NewGuid().ToString("N") + ".tmp");
			using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				using (StreamWriter streamWriter = new StreamWriter(fileStream, encoding, 4096, leaveOpen: true))
				{
					streamWriter.Write(content);
					streamWriter.Flush();
				}
				cancellationToken.ThrowIfCancellationRequested();
				fileStream.Flush(flushToDisk: true);
			}
			cancellationToken.ThrowIfCancellationRequested();
			if (File.Exists(filePath))
			{
				File.Replace(text, filePath, preserveExistingBackup ? null : (filePath + ".bak"));
			}
			else
			{
				File.Move(text, filePath);
			}
			preserveExistingBackup = false;
			return true;
		}
		catch (Exception saveEx)
		{
			AppLogger.Logger.Debug($"Save configuration failed path={filePath}: {saveEx}", "Configuration");
			return false;
		}
		finally
		{
			if (text != null)
			{
				try
				{
					if (File.Exists(text))
					{
						File.Delete(text);
					}
				}
				catch (Exception cleanupEx)
				{
					AppLogger.Logger.Debug($"Clean configuration temporary file failed path={text}: {cleanupEx}", "Configuration");
				}
			}
		}
	}
}
