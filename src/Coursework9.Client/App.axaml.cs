using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Coursework9;

public sealed partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            NpgsqlDataSource? dataSource = null;
            var connectionWindow = new ConnectionWindow();
            connectionWindow.Connected += source =>
            {
                var options = new DbContextOptionsBuilder<Coursework9Context>()
                    .UseNpgsql(source)
                    .Options;
                var mainWindow = new MainWindow(
                    new RecordsService(options), new CourseworkQueries(options, source));

                dataSource = source;
                desktop.MainWindow = mainWindow;
                mainWindow.Show();
                connectionWindow.Close();
            };

            desktop.MainWindow = connectionWindow;
            desktop.Exit += (_, _) => dataSource?.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
