using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace PrintTextToPicture.AvaloniaApp;

public partial class MainWindow : Window
{
    private bool loadingSettings = true;

    public MainWindow()
    {
        InitializeComponent();
        var settings = AppSettingsStore.Load();
        SourceDirectory.Text = settings.SourceDirectory ?? string.Empty;
        DestinationDirectory.Text = settings.DestinationDirectory ?? string.Empty;
        OverwriteCheck.IsChecked = settings.Overwrite;
        CompressCheck.IsChecked = settings.ResizeToFit;
        AddTextCheck.IsChecked = settings.AddText;
        WidthValue.Value = Math.Clamp(settings.MaxWidth, 1, 100000);
        HeightValue.Value = Math.Clamp(settings.MaxHeight, 1, 100000);
        QualityValue.Value = Math.Clamp(settings.Quality, 1, 100);
        loadingSettings = false;
        OptionsChanged(this, new RoutedEventArgs());
    }

    private async void BrowseSource_Click(object? sender, RoutedEventArgs e) =>
        SourceDirectory.Text = await ChooseFolderAsync(SourceDirectory.Text) ?? SourceDirectory.Text;

    private async void BrowseDestination_Click(object? sender, RoutedEventArgs e) =>
        DestinationDirectory.Text = await ChooseFolderAsync(DestinationDirectory.Text) ?? DestinationDirectory.Text;

    private async Task<string?> ChooseFolderAsync(string? currentPath)
    {
        var options = new FolderPickerOpenOptions { AllowMultiple = false, Title = "Ordner auswählen" };
        if (!string.IsNullOrWhiteSpace(currentPath) && Directory.Exists(currentPath))
            options.SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(currentPath);
        var folders = await StorageProvider.OpenFolderPickerAsync(options);
        return folders.Count > 0 ? folders[0].Path.LocalPath : null;
    }

    private void OptionsChanged(object? sender, RoutedEventArgs e)
    {
        if (loadingSettings)
            return;

        var compression = CompressCheck.IsChecked == true;
        var text = AddTextCheck.IsChecked == true;
        WidthValue.IsEnabled = compression;
        HeightValue.IsEnabled = compression;
        QualityValue.IsEnabled = compression || text;
        SaveSettingsAfterChange();
    }

    private void SettingsChanged(object? sender, RoutedEventArgs e)
    {
        if (!loadingSettings)
            SaveSettingsAfterChange();
    }

    private void SaveSettingsAfterChange()
    {
        try
        {
            AppSettingsStore.Save(ReadSettings());
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceError($"Einstellungen konnten nicht gespeichert werden: {error}");
        }
    }

    private AppSettings ReadSettings() => new()
    {
        SourceDirectory = SourceDirectory.Text ?? string.Empty,
        DestinationDirectory = DestinationDirectory.Text ?? string.Empty,
        Overwrite = OverwriteCheck.IsChecked == true,
        ResizeToFit = CompressCheck.IsChecked == true,
        AddText = AddTextCheck.IsChecked == true,
        MaxWidth = Convert.ToInt32(WidthValue.Value ?? 1920),
        MaxHeight = Convert.ToInt32(HeightValue.Value ?? 1080),
        Quality = Convert.ToInt32(QualityValue.Value ?? 75)
    };

    private async void Start_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SourceDirectory.Text) || string.IsNullOrWhiteSpace(DestinationDirectory.Text))
        {
            await ShowMessageAsync("Bitte Quell- und Ziel-Verzeichnis auswählen.");
            return;
        }

        try
        {
            AppSettingsStore.Save(ReadSettings());
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            await ShowMessageAsync($"Einstellungen konnten nicht gespeichert werden: {error.Message}");
            return;
        }

        var progress = new ProgressWindow(new ImageProcessingOptions(
            SourceDirectory.Text,
            DestinationDirectory.Text,
            OverwriteCheck.IsChecked == true,
            CompressCheck.IsChecked == true,
            Convert.ToInt32(WidthValue.Value ?? 1920),
            Convert.ToInt32(HeightValue.Value ?? 1080),
            AddTextCheck.IsChecked == true,
            Convert.ToInt32(QualityValue.Value ?? 75)));
        await progress.ShowDialog(this);
    }

    private async Task ShowMessageAsync(string message)
    {
        var dialog = new Window
        {
            Title = "Eingabe prüfen",
            Width = 360,
            Height = 150,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Avalonia.Thickness(20),
                Spacing = 16,
                Children =
                {
                    new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                    new Button { Content = "OK", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right }
                }
            }
        };
        var button = (Button)((StackPanel)dialog.Content!).Children[1];
        button.Click += (_, _) => dialog.Close();
        await dialog.ShowDialog(this);
    }
}
