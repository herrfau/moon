using System;
using System.Windows;
using System.Windows.Threading;

namespace MebelOrgApp
{
    public partial class App : Application
    {
        public App()
        {
            // Глобальный перехват необработанных исключений — чтобы пользователь
            // видел сообщение, а не падение приложения (требование задания #9).
            DispatcherUnhandledException += App_DispatcherUnhandledException;
        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(
                "Произошла непредвиденная ошибка:\n\n" + e.Exception.Message,
                "Ошибка приложения",
                MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}
