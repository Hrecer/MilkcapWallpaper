using System.Runtime.InteropServices;

namespace MilkcapWallpaper.Interop;

[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
[Guid("E7A1AF80-4D96-11CF-960C-0080C7F4EE85")]
public interface IShellFolderViewDual
{
	object Application
	{
		[return: MarshalAs(UnmanagedType.IDispatch)]
		get;
	}
}
