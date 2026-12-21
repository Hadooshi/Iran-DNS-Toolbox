using System;
using System.Threading;
using System.Windows;

namespace DNSChangerApp
{
    public partial class App : Application
    {
        private static Mutex? _mutex = null;
        private static bool _ownsMutex = false;

        protected override void OnStartup(StartupEventArgs e)
        {
            DispatcherUnhandledException += (s, args) =>
            {
                MessageBox.Show($"خطای سیستمی رخ داد:\n{args.Exception.Message}", "خطا", MessageBoxButton.OK, MessageBoxImage.Error);
                args.Handled = true;
            };

            const string appName = "DNSChanger_Hadooshi_SingleInstanceMutex";
            _mutex = new Mutex(true, appName, out _ownsMutex);

            if (!_ownsMutex)
            {
                // App is already running!
                MessageBox.Show("نرم‌افزار DNS Changer در حال حاضر در حال اجرا است.", "اطلاع", MessageBoxButton.OK, MessageBoxImage.Information);
                Current.Shutdown();
                return;
            }

            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (_ownsMutex && _mutex != null)
            {
                try
                {
                    _mutex.ReleaseMutex();
                }
                catch (ApplicationException)
                {
                    // Mutex was not owned by this thread
                }
                _ownsMutex = false;
            }

            _mutex?.Dispose();
            _mutex = null;
            base.OnExit(e);
        }
    }
}
