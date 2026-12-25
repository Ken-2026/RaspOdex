using System.Windows;

namespace Renombra;

public partial class App : Application
{
#if STORE_BUILD
    protected override async void OnStartup(StartupEventArgs e)
    {
        if (e.Args.Length == 2 && e.Args[0] == "--pdf-ocr" && int.TryParse(e.Args[1], out var page))
        {

            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            try
            {
                var path = await Console.In.ReadLineAsync();
                var text = await Core.PhotoOcr.RenderAndReadAsync(path!, page);
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                await Console.Out.WriteAsync(text);
                Shutdown(0);
            }
            catch (Exception error)
            {
                await Console.Error.WriteAsync(error.Message);
                Shutdown(1);
            }
            return;
        }
        StartupUri = new Uri("MainWindow.xaml", UriKind.Relative);
        base.OnStartup(e);
    }
#else
    protected override void OnStartup(StartupEventArgs e)
    {
        StartupUri = new Uri("MainWindow.xaml", UriKind.Relative);
        base.OnStartup(e);
    }
#endif
}
