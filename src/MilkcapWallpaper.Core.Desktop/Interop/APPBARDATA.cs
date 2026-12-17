using System;

namespace MilkcapWallpaper.Core.Desktop.Interop;

public struct APPBARDATA
{
	public int cbSize;

	public IntPtr hWnd;

	public uint uCallbackMessage;

	public uint uEdge;

	public RECT rc;

	public IntPtr lParam;
}
