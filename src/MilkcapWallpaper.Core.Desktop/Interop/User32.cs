using System;
using System.Runtime.InteropServices;

namespace MilkcapWallpaper.Core.Desktop.Interop;

public static class User32
{
	public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

	[DllImport("User32")]
	public static extern int GetWindowLong(IntPtr hWnd, GWL nIndex);

	[DllImport("User32")]
	public static extern IntPtr SetWindowLong(IntPtr hWnd, GWL nIndex, IntPtr dwNewLong);

	[DllImport("User32")]
	public static extern bool ShowWindow(IntPtr hWnd, SW nCmdShow);

	[DllImport("User32", SetLastError = true)]
	public static extern bool DestroyWindow(IntPtr hWnd);

	[DllImport("User32")]
	public static extern bool IsWindow(IntPtr hWnd);

	[DllImport("User32")]
	public static extern bool IsWindowVisible(IntPtr hWnd);

	[DllImport("User32")]
	public static extern bool IsZoomed(IntPtr hWnd);

	[DllImport("User32")]
	public static extern bool IsIconic(IntPtr hWnd);

	[DllImport("User32")]
	public static extern IntPtr GetShellWindow();

	[DllImport("User32")]
	public static extern IntPtr GetDesktopWindow();

	[DllImport("User32")]
	public static extern IntPtr GetForegroundWindow();

	[DllImport("User32")]
	public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

	[DllImport("User32")]
	public static extern int GetWindowThreadProcessId(IntPtr hWnd, out int processId);

	[DllImport("User32")]
	public static extern IntPtr FindWindow(string lpszClass, string lpszWindow);

	[DllImport("User32")]
	public static extern IntPtr FindWindowEx(IntPtr hWndParent, IntPtr hWndChildAfter, string lpszClass, string lpszWindow);

	[DllImport("User32")]
	public static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndParent);

	[DllImport("User32", ExactSpelling = true)]
	public static extern IntPtr GetAncestor(IntPtr hWnd, uint gaFlags);

	[DllImport("User32")]
	public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, SWP uFlags);

	[DllImport("User32")]
	public static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

	[DllImport("User32", CharSet = CharSet.Auto)]
	public static extern uint RegisterWindowMessage(string lpString);

	[DllImport("User32")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

	[DllImport("User32", ExactSpelling = true, SetLastError = true)]
	[return: MarshalAs(UnmanagedType.I4)]
	public static extern int MapWindowPoints(IntPtr hWndFrom, IntPtr hWndTo, [In][Out] ref RECT rect, [MarshalAs(UnmanagedType.U4)] int cPoints);

}
