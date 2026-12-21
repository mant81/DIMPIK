namespace DIMPIK.UI;

internal static class AppIcon
{
    public static Icon Load()
    {
        using var stream = typeof(AppIcon).Assembly.GetManifestResourceStream("DIMPIK.Assets.DIMPIK.ico")
            ?? throw new InvalidOperationException(UiText.TheDIMPIKIconIsMissing);
        using var icon = new Icon(stream, new Size(32, 32));
        return (Icon)icon.Clone();
    }
}
