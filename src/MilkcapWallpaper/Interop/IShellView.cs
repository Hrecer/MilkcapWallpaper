using System;
using System.Runtime.InteropServices;
using MilkcapWallpaper.Core.Desktop.Interop;

namespace MilkcapWallpaper.Interop;

[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid("000214E3-0000-0000-C000-000000000046")]
public interface IShellView
{
	[PreserveSig]
	int GetWindow(out IntPtr phwnd);

	[PreserveSig]
	int ContextSensitiveHelp(bool fEnterMode);

	[PreserveSig]
	int TranslateAcceleratorA(IntPtr pmsg);

	[PreserveSig]
	int EnableModeless(bool fEnable);

	[PreserveSig]
	int UIActivate(uint uState);

	[PreserveSig]
	int Refresh();

	[PreserveSig]
	int CreateViewWindow(IShellView psvPrevious, IntPtr pfs, IShellBrowser psb, RECT prcView, out IntPtr phWnd);

	[PreserveSig]
	int DestroyViewWindow();

	[PreserveSig]
	int GetCurrentInfo(IntPtr pfs);

	[PreserveSig]
	int AddPropertySheetPages(uint dwReserved, IntPtr pfn, IntPtr lparam);

	[PreserveSig]
	int SaveViewState();

	[PreserveSig]
	int SelectItem(IntPtr pidlItem, uint uFlags);

	[PreserveSig]
	int GetItemObject(uint aspectOfView, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, out IntPtr ppv);
}
