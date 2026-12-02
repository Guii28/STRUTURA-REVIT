using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32;
using System.Windows.Forms;

namespace StruturaTerreno;

internal sealed class LicensePayload
{
    [JsonPropertyName("Product")] public string Product { get; set; } = LicenseManager.ProductCode;
    [JsonPropertyName("LicenseId")] public string LicenseId { get; set; } = "";
    [JsonPropertyName("Customer")] public string Customer { get; set; } = "";
    [JsonPropertyName("MachineId")] public string MachineId { get; set; } = "";
    [JsonPropertyName("IssuedUtc")] public string IssuedUtc { get; set; } = "";
    [JsonPropertyName("ExpiresUtc")] public string ExpiresUtc { get; set; } = "";
    [JsonPropertyName("Features")] public string Features { get; set; } = "FULL";
}

internal sealed class SignedLicense
{
    [JsonPropertyName("Payload")] public LicensePayload Payload { get; set; } = new();
    [JsonPropertyName("Signature")] public string Signature { get; set; } = "";
}

internal sealed class LicenseStatus
{
    public bool Valid { get; set; }
    public string Message { get; set; } = "";
    public LicensePayload? Payload { get; set; }
}

internal static class LicenseManager
{
    public const string ProductCode = "STRUTURA-REVIT-2027";
    private const string PublicKeyPem = """
-----BEGIN PUBLIC KEY-----
MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAELRY+/9ByofKOYnK82/ctys5mq2fE
w8DK3MiThA+BDFtkY1acnSwFa9UGZZBQMEfY/icXWvCHOSX5eAwQPmgC+w==
-----END PUBLIC KEY-----
""";

    public static string LicenseDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "STRUTURA", "TerrenoRevit2027");
    public static string LicensePath => Path.Combine(LicenseDirectory, "license.strlic");

    public static string GetMachineId()
    {
        string machineGuid = "";
        try
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
            machineGuid = Convert.ToString(key?.GetValue("MachineGuid")) ?? "";
        }
        catch { }
        if (string.IsNullOrWhiteSpace(machineGuid)) machineGuid = Environment.MachineName;

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(ProductCode + "|" + machineGuid.Trim().ToUpperInvariant()));
        string hex = Convert.ToHexString(hash.AsSpan(0, 10));
        return string.Join("-", Enumerable.Range(0, 5).Select(i => hex.Substring(i * 4, 4)));
    }

    public static LicenseStatus Check()
    {
        if (!File.Exists(LicensePath))
            return new LicenseStatus { Valid = false, Message = "Licença não ativada neste computador." };

        try
        {
            string json = File.ReadAllText(LicensePath, Encoding.UTF8);
            SignedLicense? lic = JsonSerializer.Deserialize<SignedLicense>(json, JsonOptions());
            if (lic?.Payload == null || string.IsNullOrWhiteSpace(lic.Signature))
                return new LicenseStatus { Valid = false, Message = "Arquivo de licença inválido." };

            LicensePayload p = lic.Payload;
            if (!string.Equals(p.Product, ProductCode, StringComparison.Ordinal))
                return new LicenseStatus { Valid = false, Message = "A licença pertence a outro produto." };
            if (!string.Equals(p.MachineId, GetMachineId(), StringComparison.OrdinalIgnoreCase))
                return new LicenseStatus { Valid = false, Message = "A licença está vinculada a outro computador." };

            byte[] signature = Convert.FromBase64String(lic.Signature);
            byte[] data = Encoding.UTF8.GetBytes(Canonical(p));
            using ECDsa ecdsa = ECDsa.Create();
            ecdsa.ImportFromPem(PublicKeyPem);
            if (!ecdsa.VerifyData(data, signature, HashAlgorithmName.SHA256))
                return new LicenseStatus { Valid = false, Message = "Assinatura da licença inválida." };

            if (!string.IsNullOrWhiteSpace(p.ExpiresUtc))
            {
                if (!DateTimeOffset.TryParse(p.ExpiresUtc, out DateTimeOffset exp))
                    return new LicenseStatus { Valid = false, Message = "Data de validade da licença inválida." };
                if (DateTimeOffset.UtcNow > exp.ToUniversalTime())
                    return new LicenseStatus { Valid = false, Message = $"Licença expirada em {exp.ToLocalTime():dd/MM/yyyy}." };
            }

            return new LicenseStatus { Valid = true, Payload = p, Message = "Licença válida." };
        }
        catch (Exception ex)
        {
            return new LicenseStatus { Valid = false, Message = "Não foi possível validar a licença: " + ex.Message };
        }
    }

    public static bool EnsureInteractive()
    {
        LicenseStatus status = Check();
        if (status.Valid) return true;
        using var form = new LicenseForm(status.Message);
        form.ShowDialog();
        return Check().Valid;
    }

    public static bool ImportLicense(string sourcePath, out string message)
    {
        try
        {
            Directory.CreateDirectory(LicenseDirectory);
            string temp = Path.Combine(LicenseDirectory, "license.import.tmp");
            File.Copy(sourcePath, temp, true);
            string old = LicensePath + ".old";
            if (File.Exists(LicensePath)) File.Copy(LicensePath, old, true);
            File.Copy(temp, LicensePath, true);
            File.Delete(temp);
            LicenseStatus status = Check();
            if (!status.Valid)
            {
                if (File.Exists(old)) File.Copy(old, LicensePath, true); else File.Delete(LicensePath);
                message = status.Message;
                return false;
            }
            if (File.Exists(old)) File.Delete(old);
            message = $"Licença ativada para {status.Payload?.Customer ?? "cliente"}.";
            return true;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return false;
        }
    }

    public static string Describe(LicenseStatus status)
    {
        if (!status.Valid || status.Payload == null) return status.Message;
        string validity = string.IsNullOrWhiteSpace(status.Payload.ExpiresUtc)
            ? "Vitalícia"
            : DateTimeOffset.TryParse(status.Payload.ExpiresUtc, out DateTimeOffset d) ? d.ToLocalTime().ToString("dd/MM/yyyy") : status.Payload.ExpiresUtc;
        return $"Cliente: {status.Payload.Customer}\r\nLicença: {status.Payload.LicenseId}\r\nMáquina: {status.Payload.MachineId}\r\nValidade: {validity}\r\nRecursos: {status.Payload.Features}";
    }

    internal static string Canonical(LicensePayload p)
        => string.Join("\n", new[] { p.Product ?? "", p.LicenseId ?? "", p.Customer ?? "", p.MachineId ?? "", p.IssuedUtc ?? "", p.ExpiresUtc ?? "", p.Features ?? "" });

    private static JsonSerializerOptions JsonOptions() => new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };
}

internal sealed class LicenseForm : Form
{
    private readonly Label _status = new();

    public LicenseForm(string initialMessage = "")
    {
        Text = "STRUTURA — Licença";
        Width = 620;
        Height = 410;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var title = new Label { Left = 25, Top = 22, Width = 550, Height = 30, Text = "LICENÇA STRUTURA — REVIT 2027", Font = new System.Drawing.Font("Segoe UI", 12, System.Drawing.FontStyle.Bold) };
        Controls.Add(title);

        Controls.Add(new Label { Left = 25, Top = 70, Width = 150, Height = 24, Text = "ID deste computador:" });
        var machine = new TextBox { Left = 175, Top = 66, Width = 400, Height = 28, ReadOnly = true, Text = LicenseManager.GetMachineId() };
        Controls.Add(machine);

        var copy = new Button { Left = 25, Top = 108, Width = 180, Height = 36, Text = "Copiar ID da máquina" };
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

        Controls.Add(new Label
        {
            Left = 25, Top = 305, Width = 550, Height = 45,
            Text = "Envie o ID da máquina ao responsável pela licença. A licença assinada é vinculada a este computador; copiar apenas a DLL/ZIP para outra máquina não ativa o plugin.\r\n" + Credits.CompactLine,
            ForeColor = System.Drawing.Color.DimGray
        });

        if (!string.IsNullOrWhiteSpace(initialMessage)) _status.Text = initialMessage;
        RefreshStatus();
    }

    private void Import()
    {
        using var ofd = new System.Windows.Forms.OpenFileDialog { Filter = "Licença STRUTURA (*.strlic)|*.strlic|Todos os arquivos (*.*)|*.*" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        bool ok = LicenseManager.ImportLicense(ofd.FileName, out string msg);
        MessageBox.Show(msg, "STRUTURA", MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        LicenseStatus status = LicenseManager.Check();
        _status.Text = (status.Valid ? "ATIVADA\r\n" : "NÃO ATIVADA\r\n") + LicenseManager.Describe(status);
        _status.ForeColor = status.Valid ? System.Drawing.Color.DarkGreen : System.Drawing.Color.DarkRed;
    }
}
