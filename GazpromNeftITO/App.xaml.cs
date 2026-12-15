using System.Globalization;
using System.Windows;
using System.Windows.Threading;
using GazpromNeftITO.Logic;

namespace GazpromNeftITO;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        CultureInfo culture = new("ru-RU");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;

        base.OnStartup(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Messages.ShowError(
            "Произошла непредвиденная ошибка. Приложение продолжит работу.\n\n" +
            e.Exception.Message);
        e.Handled = true;
    }
}
