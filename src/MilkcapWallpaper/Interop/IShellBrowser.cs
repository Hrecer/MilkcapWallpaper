using System;
using System.Runtime.InteropServices;

namespace MilkcapWallpaper.Interop;

[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid("000214E2-0000-0000-C000-000000000046")]
public interface IShellBrowser
{
	[PreserveSig]
	int GetWindow(out IntPtr phwnd);

	[PreserveSig]
	int ContextSensitiveHelp(bool fEnterMode);

	[PreserveSig]
	int InsertMenusSB(IntPtr hwnd, IntPtr lpMenuWidths);

	[PreserveSig]
	int SetMenuSB(IntPtr hwnd, IntPtr hmenu, IntPtr pidl);

	[PreserveSig]
	int RemoveMenusSB(IntPtr hwnd);

	[PreserveSig]
	int SetStatusTextSB(IntPtr pszStatusText);

	[PreserveSig]
	int EnableModelessSB(bool fEnable);

	[PreserveSig]
	int TranslateAcceleratorSB(IntPtr pmsg, ushort wID);

	[PreserveSig]
	int BrowseObject(IntPtr pidl, uint wFlags);

	[PreserveSig]
	int GetViewStateStream(uint grfMode, IntPtr ppStrm);

	[PreserveSig]
	int GetControlWindow(uint id, out IntPtr phwnd);

	[PreserveSig]
	int SendControlMsg(uint id, uint uMsg, uint wParam, uint lParam, IntPtr pret);

	[PreserveSig]
	int QueryActiveShellView(out IShellView ppshv);

	[PreserveSig]
	int OnViewWindowActive(IntPtr ppshv);

	[PreserveSig]
	int SetToolbarItems(IntPtr lpButtons, uint nButtons, uint uFlags);
}
