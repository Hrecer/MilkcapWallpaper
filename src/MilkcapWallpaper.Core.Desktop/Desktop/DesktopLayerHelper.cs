using System;
using System.Threading;
using System.Windows.Forms;
using MilkcapWallpaper.Core.Desktop.Interop;

namespace MilkcapWallpaper.Core.Desktop;

public class DesktopLayerHelper
{
	private static readonly IntPtr HwndBottom = new IntPtr(1);

	private static readonly object workerCreationLock = new object();

	private static long lastWorkerWCreationTick = -1;

	public static bool TrySetWallpaperPerScreen(Screen screen, IntPtr handle, out bool isSpecialModels)
	{
		isSpecialModels = false;
		try
		{
			if (handle == IntPtr.Zero)
			{
				return false;
			}
			IntPtr workerW = GetWorkerW(out isSpecialModels);
			Logger.Debug($"TrySetWallpaperPerScreen: initial workerw={WindowHelper.DescribeWindow(workerW)}, special={isSpecialModels}", "DynamicWallpaper");
			if (workerW == IntPtr.Zero || !User32.IsWindowVisible(workerW))
			{
				Logger.Debug("TrySetWallpaperPerScreen: WorkerW missing or invisible, sending 0x052C to create it", "DynamicWallpaper");
				CreateWorkerW();
				for (int attempt = 0; attempt < 4; attempt++)
				{
					workerW = GetWorkerW(out isSpecialModels);
					if (workerW != IntPtr.Zero && User32.IsWindowVisible(workerW))
					{
						break;
					}
					Thread.Sleep(40);
				}
				Logger.Debug($"TrySetWallpaperPerScreen: workerw after create={WindowHelper.DescribeWindow(workerW)}, special={isSpecialModels}", "DynamicWallpaper");
			}
			if (workerW == IntPtr.Zero || !User32.IsWindowVisible(workerW))
			{
				IntPtr progman = User32.FindWindow("Progman", null);
				if (progman == IntPtr.Zero)
				{
					Logger.Debug("TrySetWallpaperPerScreen failed: WorkerW and Progman not found.", "DynamicWallpaper");
					return false;
				}
				workerW = progman;
				isSpecialModels = true;
				Logger.Debug("TrySetWallpaperPerScreen fallback to Progman.", "DynamicWallpaper");
			}
			uint attachedStyle = (uint)User32.GetWindowLong(handle, GWL.STYLE);
			IntPtr currentParent = User32.GetAncestor(handle, 1u);
			if (currentParent == workerW && (attachedStyle & 0x40000000u) != 0)
			{
				Logger.Debug($"TrySetWallpaperPerScreen: already attached, skipping: window={WindowHelper.DescribeWindow(handle)}, worker={WindowHelper.DescribeWindow(workerW)}", "DynamicWallpaper");
				return true;
			}
			Logger.Debug($"Desktop layer attach begin: window={handle}, worker={workerW}, special={isSpecialModels}, styleBefore=0x{attachedStyle:X8}.", "WallpaperDiagnostic");
			uint childStyle = (attachedStyle & 0x7FFFFFFF) | 0x40000000;
			if (attachedStyle != childStyle)
			{
				User32.SetWindowLong(handle, GWL.STYLE, (IntPtr)(int)childStyle);
				uint styleAfter = (uint)User32.GetWindowLong(handle, GWL.STYLE);
				if ((styleAfter & 0x40000000) == 0 || (styleAfter & 0x80000000u) != 0)
				{
					Logger.Debug("TrySetWallpaperPerScreen failed to apply child window style.", "DynamicWallpaper");
					return false;
				}
			}
			User32.SetParent(handle, workerW);
			IntPtr ancestor = User32.GetAncestor(handle, 1u);
			if (ancestor != workerW)
			{
				Logger.Debug($"TrySetWallpaperPerScreen parent check mismatch: parent={ancestor}, workerw={workerW}.", "DynamicWallpaper");
				return false;
			}
			if (!User32.SetWindowPos(handle, HwndBottom, 0, 0, 0, 0, SWP.NOSIZE | SWP.NOMOVE | SWP.NOACTIVATE | SWP.NOOWNERZORDER))
			{
				Logger.Debug("TrySetWallpaperPerScreen failed to refresh the child window frame.", "DynamicWallpaper");
				return false;
			}
			uint styleFinal = (uint)User32.GetWindowLong(handle, GWL.STYLE);
			Logger.Debug($"TrySetWallpaperPerScreen: attached window={WindowHelper.DescribeWindow(handle)} to worker={WindowHelper.DescribeWindow(workerW)}, special={isSpecialModels}", "DynamicWallpaper");
			Logger.Debug($"Desktop layer attach complete: window={handle}, parent={ancestor}, worker={workerW}, styleAfter=0x{styleFinal:X8}.", "WallpaperDiagnostic");
			return true;
		}
		catch (Exception ex)
		{
			Logger.Debug("TrySetWallpaperPerScreen failed: " + ex.Message, "DynamicWallpaper");
			return false;
		}
	}

	public static void CreateWorkerW()
	{
		lock (workerCreationLock)
		{
			long now = Environment.TickCount64;
			if (lastWorkerWCreationTick >= 0 && now - lastWorkerWCreationTick < 500)
			{
				Logger.Debug("CreateWorkerW skipped by dedupe.", "DynamicWallpaper");
				return;
			}
			lastWorkerWCreationTick = now;
		}
		IntPtr hWND = User32.FindWindow("Progman", null);
		if (hWND != IntPtr.Zero)
		{
			User32.SendMessageTimeout(hWND, 1324u, new IntPtr(13), new IntPtr(1), 0u, 1000u, out _);
		}
	}

	public static IntPtr GetWorkerW(out bool isSpecialModels)
	{
		isSpecialModels = false;
		IntPtr workerw = IntPtr.Zero;
		IntPtr hiddenWorkerw = IntPtr.Zero;
		User32.EnumWindows((IntPtr tophandle, IntPtr topparamhandle) =>
		{
			IntPtr defView = User32.FindWindowEx(tophandle, IntPtr.Zero, "SHELLDLL_DefView", null);
			if (defView == IntPtr.Zero)
			{
				return true;
			}
			IntPtr after = tophandle;
			IntPtr candidate;
			while ((candidate = User32.FindWindowEx(IntPtr.Zero, after, "WorkerW", null)) != IntPtr.Zero)
			{
				after = candidate;
				if (hiddenWorkerw == IntPtr.Zero)
				{
					hiddenWorkerw = candidate;
				}
				if (!User32.IsWindowVisible(candidate))
				{
					continue;
				}
				workerw = candidate;
				Logger.Debug($"GetWorkerW selected visible sibling WorkerW: host={tophandle}, worker={candidate}.", "WallpaperDiagnostic");
				return false;
			}
			return true;
		}, IntPtr.Zero);
		if (workerw == IntPtr.Zero)
		{
			IntPtr progman = User32.FindWindow("Progman", null);
			IntPtr progmanWorker = (progman != IntPtr.Zero) ? User32.FindWindowEx(progman, IntPtr.Zero, "WorkerW", null) : IntPtr.Zero;
			if (progmanWorker != IntPtr.Zero && User32.IsWindowVisible(progmanWorker))
			{
				workerw = progmanWorker;
				isSpecialModels = true;
				Logger.Debug($"GetWorkerW fell back to visible Progman child WorkerW: worker={progmanWorker}.", "WallpaperDiagnostic");
			}
			else
			{
				Logger.Debug($"GetWorkerW found no visible WorkerW: hiddenSibling={WindowHelper.DescribeWindow(hiddenWorkerw)}, progmanChild={WindowHelper.DescribeWindow(progmanWorker)}.", "WallpaperDiagnostic");
			}
		}
		return workerw;
	}

}
