using System.Windows.Forms;
using STRUTURA.Licensing;
using STRUTURA.MachineIdentity;
using STRUTURA.Shared;

namespace StruturaTerreno;

// Fachada compatível com o código v2.8. O núcleo foi movido para STRUTURA.Licensing.
internal static class LicenseManager
{
    public const string ProductCode = ProductInfo.ProductCode;
    public static string LicenseDirectory => ProductInfo.LicenseDirectory;
    public static string LicensePath => ProductInfo.LicensePath;
    public static string GetMachineId() => MachineIdentityService.GetMachineId();
    public static LicenseStatus Check() => LicenseService.CheckInstalled();
    public static bool ImportLicense(string sourcePath, out string message) => LicenseService.InstallLicense(sourcePath, out message);
    public static string Describe(LicenseStatus status) => LicenseService.Describe(status);

    public static bool EnsureInteractive()
    {
        var status = Check();
        if (status.Valid) return true;
        using var form = new LicenseForm(status.Message);
        form.ShowDialog();
        return Check().Valid;
    }
}

internal sealed class LicenseForm : Form
{
    private readonly Label _status = new();

    public LicenseForm(string initialMessage = "")
    {
        Text = "STRUTURA - Licença";
        Width = 620;
        Height = 410;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        Controls.Add(new Label { Left = 25, Top = 22, Width = 550, Height = 30, Text = "LICENÇA STRUTURA - REVIT 2027", Font = new System.Drawing.Font("Segoe UI", 12, System.Drawing.FontStyle.Bold) });
        Controls.Add(new Label { Left = 25, Top = 70, Width = 150, Height = 24, Text = "ID deste computador:" });
        var machine = new TextBox { Left = 175, Top = 66, Width = 400, Height = 28, ReadOnly = true, Text = LicenseManager.GetMachineId() };
        Controls.Add(machine);

        var copy = new Button { Left = 25, Top = 108, Width = 180, Height = 36, Text = "Copiar ID da Máquina" };
        copy.Click += (_, _) => { Clipboard.SetText(machine.Text); MessageBox.Show("ID copiado.", "STRUTURA"); };
        Controls.Add(copy);

        var import = new Button { Left = 215, Top = 108, Width = 180, Height = 36, Text = "Importar licença" };
        import.Click += (_, _) => Import();
        Controls.Add(import);

        var refresh = new Button { Left = 405, Top = 108, Width = 170, Height = 36, Text = "Atualizar status" };
        refresh.Click += (_, _) => RefreshStatus();
        Controls.Add(refresh);

        _status.Left = 25; _status.Top = 165; _status.Width = 550; _status.Height = 125; _status.BorderStyle = BorderStyle.FixedSingle; _status.Padding = new Padding(10);
        Controls.Add(_status);
        Controls.Add(new Label { Left = 25, Top = 305, Width = 550, Height = 45, Text = "A licença é assinada digitalmente e vinculada a este computador. Copiar somente os arquivos do plugin não ativa o produto.\r\n" + Credits.CompactLine, ForeColor = System.Drawing.Color.DimGray });

        if (!string.IsNullOrWhiteSpace(initialMessage)) _status.Text = initialMessage;
        RefreshStatus();
    }

    private void Import()
    {
        using var ofd = new OpenFileDialog { Filter = "Licença STRUTURA (*.strutura.lic;*.strlic)|*.strutura.lic;*.strlic|Todos os arquivos (*.*)|*.*" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        bool ok = LicenseManager.ImportLicense(ofd.FileName, out string msg);
        MessageBox.Show(msg, "STRUTURA", MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        var status = LicenseManager.Check();
        _status.Text = (status.Valid ? "ATIVADA\r\n" : "NÃO ATIVADA\r\n") + LicenseManager.Describe(status);
        _status.ForeColor = status.Valid ? System.Drawing.Color.DarkGreen : System.Drawing.Color.DarkRed;
    }
}
