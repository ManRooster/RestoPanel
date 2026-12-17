namespace RestoPanel.UI;

internal static class BrandAssets
{
    // WinForms controls share these images for the lifetime of the application.
    private static readonly Lazy<Bitmap> emblem = new(() =>
    {
        using Stream stream = OpenResource("RestoPanel.Brand.Emblem");
        using var image = new Bitmap(stream);
        return new Bitmap(image);
    });

    private static readonly Lazy<Icon> windowIcon = new(() =>
    {
        using Stream stream = OpenResource("RestoPanel.Brand.Icon");
        using var icon = new Icon(stream);
        return (Icon)icon.Clone();
    });

    public static Bitmap Emblem => emblem.Value;
    public static Icon WindowIcon => windowIcon.Value;

    private static Stream OpenResource(string name) =>
        typeof(BrandAssets).Assembly.GetManifestResourceStream(name)
        ?? throw new InvalidOperationException($"Gömülü uygulama görseli bulunamadı: {name}");
}
