using Avalonia.Controls;
using Avalonia.Interactivity;

namespace PrintTextToPicture.AvaloniaApp;

public partial class ProgressWindow : Window
{
    private readonly ImageProcessingOptions options;
    private readonly CancellationTokenSource cancellation = new();
    private bool started;
    private bool finished;

    public ProgressWindow() : this(new ImageProcessingOptions("", "", true, true, 1920, 1080, true, 75)) { }

    public ProgressWindow(ImageProcessingOptions options)
    {
        InitializeComponent();
        this.options = options;
        PathsText.Text = $"Quelle : {options.SourceDirectory}{Environment.NewLine}Ziel   : {options.DestinationDirectory}";
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        if (started)
            return;
        started = true;
        _ = ProcessAsync();
    }

    private async Task ProcessAsync()
    {
        var reporter = new Progress<ImageProgress>(progress =>
        {
            ProgressText.Text = progress.FileName;
            CountText.Text = $"{progress.Current} von {progress.Total}";
            ProgressBar.Maximum = progress.Total;
            ProgressBar.Value = progress.Current;
        });

        try
        {
            var completed = await Task.Run(() => new ImageProcessingService(options).Process(reporter, cancellation.Token));
            ProgressText.Text = completed ? "Verarbeitung abgeschlossen." : "Verarbeitung abgebrochen.";
            AbortButton.Content = "Schließen";
        }
        catch (Exception error)
        {
            ProgressText.Text = $"Fehler: {error.Message}";
            AbortButton.Content = "Schließen";
        }
        finished = true;
        AbortButton.IsEnabled = true;
    }

    private void Abort_Click(object? sender, RoutedEventArgs e)
    {
        if (finished)
        {
            Close();
            return;
        }

        cancellation.Cancel();
        AbortButton.IsEnabled = false;
        ProgressText.Text = "Abbruch wird ausgeführt…";
    }
}
