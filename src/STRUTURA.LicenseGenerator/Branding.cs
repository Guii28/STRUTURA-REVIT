using System.Reflection;

namespace STRUTURA.LicenseGenerator;

internal static class Branding
{
    public static Image? LoadHorizontalLogo()
    {
        using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("STRUTURA.Brand.Horizontal.png");
        if (stream == null) return null;
        using Image source = Image.FromStream(stream);
        return new Bitmap(source);
    }

    public static Icon? LoadIcon()
    {
        using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("STRUTURA.Brand.Icon.ico");
        if (stream == null) return null;
        using var source = new Icon(stream);
        return (Icon)source.Clone();
    }
}
