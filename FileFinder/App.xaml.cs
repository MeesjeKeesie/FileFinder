using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace FileFinder
{
	public partial class App : Application
	{
		private Window? _window;

		// Statische dispatcher zodat de ViewModel de UI kan updaten
		public static DispatcherQueue? MainDispatcher { get; private set; }

		public App()
		{
			this.InitializeComponent();
		}

		protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
		{
			_window = new MainWindow();
			MainDispatcher = _window.DispatcherQueue;
			_window.Activate();
		}
	}
}