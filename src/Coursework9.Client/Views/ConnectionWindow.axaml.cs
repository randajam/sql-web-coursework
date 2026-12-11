using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Npgsql;

namespace Coursework9;

public partial class ConnectionWindow : Window
{
    public event Action<NpgsqlDataSource>? Connected;

    public ConnectionWindow()
    {
        InitializeComponent();
        Opened += (_, _) => PasswordInput.Focus();
    }

        private async void OnConnectClick(
        object? sender,
        RoutedEventArgs e)
    {
        // Проверяем порт.
        if (!int.TryParse(PortInput.Text, out var port)
            || port is < 1 or > 65535)
        {
            StatusText.Text = "Некорректный порт";
            return;
        }

        StatusText.Text = "";
        ConnectButton.IsEnabled = false;

        NpgsqlDataSource? source = null;

        try
        {
            // Формируем параметры подключения.
            var settings = new NpgsqlConnectionStringBuilder
            {
                Host = HostInput.Text ?? "",
                Port = port,
                Database = DatabaseInput.Text ?? "",
                Username = UsernameInput.Text ?? "",
                Password = PasswordInput.Text,
                Timeout = 5
            };

            // Создаём источник подключений.
            source = NpgsqlDataSource.Create(
                settings.ConnectionString
            );

            // Проверяем возможность подключения.
            await using (var connection =
                await source.OpenConnectionAsync())
            {
            }

            // Передаём источник основному приложению.
            var handler = Connected;

            if (IsVisible && handler is not null)
            {
                PasswordInput.Text = "";

                handler(source);
                source = null;
            }
        }
        catch (Exception ex) when (
            ex is NpgsqlException
                or ArgumentException
                or TimeoutException)
        {
            StatusText.Text = ex.Message;
        }
        finally
        {
            // Освобождаем ресурс при неудачном подключении.
            if (source is not null)
                await source.DisposeAsync();

            ConnectButton.IsEnabled = true;
        }
    }
}