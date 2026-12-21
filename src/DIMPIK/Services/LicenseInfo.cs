namespace DIMPIK.Services;

public static class LicenseInfo
{
    public static string Terms
    {
        get
        {
            using var stream = typeof(LicenseInfo).Assembly.GetManifestResourceStream(UiText.English ? "DIMPIK.License.en.txt" : "DIMPIK.License.txt")
                ?? throw new InvalidOperationException(UiText.LicenseResourceMissing);
            using var reader = new StreamReader(stream); return reader.ReadToEnd();
        }
    }
}
