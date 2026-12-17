using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.TaskScheduler;
using MilkcapWallpaper.Config;
using MilkcapWallpaper.Infrastructure.Logging;

namespace MilkcapWallpaper.Desktop;

public static class AutoStartHelper
{
	private const string RunValueName = "MilkcapWallpaper";

	private const string RunKeyPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string TaskName = "MilkcapWallpaper";

	public static System.Threading.Tasks.Task<bool> IsAutoStartAsync()
	{
		using TaskService service = new TaskService();
		using TaskCollection tasks = service.RootFolder.GetTasks(new Regex(TaskName));
		if (tasks.Count > 0)
		{
			return System.Threading.Tasks.Task.FromResult(true);
		}
		using RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
		if (key == null)
		{
			return System.Threading.Tasks.Task.FromResult(false);
		}
		string appPath = Application.ExecutablePath;
		foreach (string name in key.GetValueNames())
		{
			if (key.GetValue(name) is string path && path.IndexOf(appPath, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return System.Threading.Tasks.Task.FromResult(true);
			}
		}
		return System.Threading.Tasks.Task.FromResult(false);
	}

	public static async System.Threading.Tasks.Task SetAutoStartAsync(bool autoStart, IConfigService config)
	{
		bool success = false;
		string appPath = Application.ExecutablePath;
		string sysAutoStartPath = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
		try
		{
			ShortCutDelete(appPath, sysAutoStartPath);
			using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true))
			{
				if (key != null && key.GetValue(RunValueName) != null)
				{
					key.DeleteValue(RunValueName);
				}
			}
			using TaskService service = new TaskService();
			using TaskCollection tasks = service.RootFolder.GetTasks(new Regex(TaskName));
			foreach (Microsoft.Win32.TaskScheduler.Task task in tasks)
			{
				service.RootFolder.DeleteTask(task.Name);
			}
			if (autoStart)
			{
				using TaskDefinition taskDef = service.NewTask();
				taskDef.RegistrationInfo.Description = config.ProductName;
				taskDef.Settings.DisallowStartIfOnBatteries = false;
				taskDef.Triggers.Add(new LogonTrigger
				{
					UserId = WindowsIdentity.GetCurrent().Name
				});
				taskDef.Actions.Add(new ExecAction(appPath, "-AutoStart", Application.StartupPath));
				service.RootFolder.RegisterTaskDefinition(TaskName, taskDef);
				success = true;
			}
		}
		catch (Exception ex)
		{
			AppLogger.Logger.Debug("SetAutoStart task scheduler failed: " + ex.Message, "AutoStart");
		}
		using RegistryKey key2 = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
		if (key2 == null)
		{
			return;
		}
		if (!success & autoStart)
		{
			key2.SetValue(RunValueName, "\"" + appPath + "\" -AutoStart");
		}
		else
		{
			foreach (string name in key2.GetValueNames())
			{
				if (key2.GetValue(name) is string path && path.IndexOf(appPath, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					key2.DeleteValue(name, throwOnMissingValue: false);
				}
			}
		}
		config.IsStartup = await IsAutoStartAsync();
	}

	public static bool ShortCutDelete(string appPath, string sysAutoStartPath)
	{
		try
		{
			foreach (string file in Directory.GetFiles(sysAutoStartPath, "*.lnk"))
			{
				if (appPath == GetAppPathViaShortCut(file))
				{
					File.Delete(file);
				}
			}
			return true;
		}
		catch (Exception ex)
		{
			AppLogger.Logger.Debug("ShortCutDelete failed: " + ex.Message, "AutoStart");
			return false;
		}
	}

	public static string GetAppPathViaShortCut(string shortCutPath)
	{
		try
		{
			dynamic wshShell = Activator.CreateInstance(Marshal.GetTypeFromCLSID(new Guid("72C24DD5-D70A-438B-8A42-98424B88AFB8")));
			dynamic wshShortcut = wshShell.CreateShortcut(shortCutPath);
			return wshShortcut.TargetPath;
		}
		catch
		{
			return null;
		}
	}
}
