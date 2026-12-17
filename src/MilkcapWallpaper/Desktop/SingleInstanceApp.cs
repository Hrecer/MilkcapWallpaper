using Microsoft.VisualBasic.ApplicationServices;

namespace MilkcapWallpaper.Desktop;

public sealed class SingleInstanceApp : WindowsFormsApplicationBase
{
	public static readonly SingleInstanceApp Instance = new SingleInstanceApp();

	private SingleInstanceApp()
	{
		IsSingleInstance = true;
		EnableVisualStyles = true;
		Log.TraceSource.Listeners.Clear();
	}

	protected override bool OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		return false;
	}

	protected override bool OnUnhandledException(UnhandledExceptionEventArgs e)
	{
		e.ExitApplication = false;
		return base.OnUnhandledException(e);
	}
}
