using System.Runtime.InteropServices;

namespace MilkcapWallpaper.Interop;

[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
[Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85")]
public interface IShellWindows
{
	[return: MarshalAs(UnmanagedType.IDispatch)]
	object FindWindowSW([MarshalAs(UnmanagedType.Struct)] object pvarloc, [MarshalAs(UnmanagedType.Struct)] object pvarlocRoot, int swClass, out int pHWND, int swfwOptions);
}
