using System.Runtime.InteropServices;

namespace MilkcapWallpaper.Core.Desktop.Interop;

public static class Shell32
{

	[DllImport("Shell32", CallingConvention = CallingConvention.StdCall)]
	public static extern uint SHAppBarMessage(ABM dwMessage, ref APPBARDATA pData);

}
