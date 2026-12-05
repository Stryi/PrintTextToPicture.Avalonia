using ImageMagick;
using ImageMagick.Drawing;

namespace PrintTextToPicture.AvaloniaApp;

internal sealed class ImageProcessingService
{
    private readonly ImageProcessingOptions options;

    public ImageProcessingService(ImageProcessingOptions options) => this.options = options;

    public bool Process(IProgress<ImageProgress>? progress, CancellationToken cancellationToken)
    {
        var sourceRoot = Path.GetFullPath(options.SourceDirectory);
        var destinationRoot = Path.GetFullPath(options.DestinationDirectory);
        if (!Directory.Exists(sourceRoot))
            throw new DirectoryNotFoundException($"Das Quell-Verzeichnis wurde nicht gefunden: {sourceRoot}");
        if (PathsEqual(sourceRoot, destinationRoot))
            throw new InvalidOperationException("Quell- und Ziel-Verzeichnis müssen unterschiedlich sein.");
        if (IsWithin(destinationRoot, sourceRoot))
            throw new InvalidOperationException("Das Ziel-Verzeichnis darf nicht innerhalb des Quell-Verzeichnisses liegen.");

        var files = Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories)
            .Where(path => string.Equals(Path.GetExtension(path), ".jpg", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (files.Length == 0)
            throw new InvalidOperationException("Im Quell-Verzeichnis wurden keine JPG-Bilder gefunden.");

        Directory.CreateDirectory(destinationRoot);
        for (var index = 0; index < files.Length; index++)
        {
            if (cancellationToken.IsCancellationRequested)
                return false;

            var sourcePath = files[index];
            var relativePath = Path.GetRelativePath(sourceRoot, sourcePath);
            var destinationPath = Path.Combine(destinationRoot, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);

            var text = Path.GetDirectoryName(relativePath);
            if (string.IsNullOrEmpty(text) || text == ".")
                text = Path.GetFileName(sourcePath);

            if (options.Overwrite || !File.Exists(destinationPath))
                ProcessPicture(sourcePath, destinationPath, text);

            progress?.Report(new ImageProgress(index + 1, files.Length, relativePath));
        }

        return !cancellationToken.IsCancellationRequested;
    }

    private void ProcessPicture(string sourcePath, string destinationPath, string text)
    {
        if (!options.ResizeToFit && !options.AddText)
        {
            File.Copy(sourcePath, destinationPath, options.Overwrite);
            return;
        }

        using var image = new MagickImage(sourcePath);
        image.AutoOrient();

        if (options.ResizeToFit)
        {
            var geometry = new MagickGeometry((uint)options.MaxWidth, (uint)options.MaxHeight)
            {
                Greater = true
            };
            image.Resize(geometry);
        }

        if (options.AddText && !string.IsNullOrWhiteSpace(text))
            DrawCaption(image, text);

        image.Format = MagickFormat.Jpeg;
        image.Quality = (uint)options.Quality;
        image.Write(destinationPath);
    }

    private static void DrawCaption(MagickImage image, string text)
    {
        var size = Math.Max(1, (int)(image.Height / 40));
        var x = (int)(size * 0.25f);
        var y = (int)(image.Height - size * 1.2f);

        DrawText(image, text, x - 2, y - 2, size, "black");
        DrawText(image, text, x - 2, y + 2, size, "black");
        DrawText(image, text, x + 2, y - 2, size, "black");
        DrawText(image, text, x + 2, y + 2, size, "black");
        DrawText(image, text, x, y, size, "white");
    }

    private static void DrawText(MagickImage image, string text, int x, int y, int size, string color)
    {
        var fontName = OperatingSystem.IsWindows() ? "Consolas" : "Liberation Sans";
        image.Draw(
            new DrawableText(x, y, text),
            new DrawableFont(fontName),
            DrawableTextAntialias.Enabled,
            new DrawableFontPointSize(size),
            new DrawableFillColor(new MagickColor(color)));
    }

    private static bool PathsEqual(string left, string right) =>
        string.Equals(Path.TrimEndingDirectorySeparator(left), Path.TrimEndingDirectorySeparator(right), GetPathComparison());

    private static bool IsWithin(string candidate, string parent)
    {
        var relative = Path.GetRelativePath(parent, candidate);
        return relative != "." && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            && !Path.IsPathRooted(relative);
    }

    private static StringComparison GetPathComparison() => OperatingSystem.IsWindows()
        ? StringComparison.OrdinalIgnoreCase
        : StringComparison.Ordinal;
}

public sealed record ImageProcessingOptions(
    string SourceDirectory,
    string DestinationDirectory,
    bool Overwrite,
    bool ResizeToFit,
    int MaxWidth,
    int MaxHeight,
    bool AddText,
    int Quality);

internal sealed record ImageProgress(int Current, int Total, string FileName);
