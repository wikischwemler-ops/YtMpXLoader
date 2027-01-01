using System.Windows;
using System.Windows.Threading;

namespace YtMp3Loader;

public partial class App : Application
{
	protected override void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		AppTheme.Start();
		Motion.Attach(() => AppTheme.Colors);
	}

	private void Application_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
	{
		if (MainWindow is YtMp3Loader.MainWindow window)
		{
			window.Log($"UNBEHANDELTER ERROR:{System.Environment.NewLine}{e.Exception}");
			e.Handled = true;
		}
	}
}
