namespace STRUTURA.Shared;

public static class ProductInfo
{
    public const string ProductCode = "STRUTURA-REVIT-2027";
    public const string ProductName = "STRUTURA para Revit 2027";
    public const string ProductVersion = "3.0.9";
    public const string RevitYear = "2027";
    public const string AddInId = "8D5F10CF-7CA2-4D31-9E56-A7EE6BB9578C";
    public const string FullClassName = "StruturaTerreno.App";
    public const string LiveComplianceAddInId = "1E764A56-8DC6-4E35-A365-C85FC49E6E55";
    public const string LiveComplianceFullClassName = "STRUTURA.LiveCompliance.LiveComplianceApp";
    public const string VendorId = "STR0";
    public const string VendorDescription = "STRUTURA - Guilherme Jose Taborda";

    public static string LicenseDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "STRUTURA", "TerrenoRevit2027");

    public static string LicensePath => Path.Combine(LicenseDirectory, "license.strlic");
    public static string ProductDataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "STRUTURA", "Revit2027");
    public static string PluginDirectory => Path.Combine(ProductDataDirectory, "Plugin");
    public static string InstallStatePath => Path.Combine(ProductDataDirectory, "install-state.json");
}
