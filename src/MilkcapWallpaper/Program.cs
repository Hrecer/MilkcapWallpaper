using System;
using System.Linq;
using Microsoft.VisualBasic.ApplicationServices;
using MilkcapWallpaper.Desktop;

namespace MilkcapWallpaper;

internal static class Program
{
	public static App CurrentApp { get; } = new App();

	[STAThread]
	private static void Main(string[] args)
	{
		SingleInstanceApp.Instance.Startup += (object sender, StartupEventArgs e) =>
		{
			CurrentApp.RunApp(e.CommandLine.ToArray(), isFirst: true);
		};
		SingleInstanceApp.Instance.StartupNextInstance += (object sender, StartupNextInstanceEventArgs e) =>
		{
			CurrentApp.RunApp(e.CommandLine.ToArray(), isFirst: false);
		};
		SingleInstanceApp.Instance.Run(args);
	}
}
