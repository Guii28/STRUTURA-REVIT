using System.Text;
using STRUTURA.Licensing;
using STRUTURA.Shared;

namespace STRUTURA.LicenseGenerator;

internal sealed class MainForm : Form
{
    private readonly TextBox _customer = new() { Width = 360 };
    private readonly TextBox _clientId = new() { Width = 360 };
    private readonly TextBox _machineId = new() { Width = 360 };
    private readonly TextBox _licenseId = new() { Width = 360 };
    private readonly TextBox _version = new() { Width = 360, Text = ProductInfo.ProductVersion };
    private readonly DateTimePicker _starts = new() { Width = 200, Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker _expires = new() { Width = 200, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddYears(1) };
    private readonly CheckBox _lifetime = new() { Text = "Vitalícia", AutoSize = true };
    private readonly TextBox _features = new() { Width = 360, Text = "FULL" };
    private readonly NumericUpDown _offlineHours = new() { Width = 100, Minimum = 0, Maximum = 720, Value = 48 };
    private readonly Label _keyStatus = new() { AutoSize = true };

    public MainForm()
    {
        Text = "STRUTURA License Manager";
        Icon = Branding.LoadIcon();
        Width = 650; Height = 760; StartPosition = FormStartPosition.CenterScreen; MaximizeBox = false;
        BackColor = Color.White;
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 2, RowCount = 14, AutoScroll = true };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(table);

        var brandImage = Branding.LoadHorizontalLogo();
        if (brandImage != null)
        {
            var brand = new PictureBox { Image = brandImage, SizeMode = PictureBoxSizeMode.Zoom, Width = 440, Height = 100, Margin = new Padding(0, 0, 0, 12) };
            table.Controls.Add(brand, 0, 0);
            table.SetColumnSpan(brand, 2);
        }

        Add(table, 1, "Nome do cliente", _customer);
        Add(table, 2, "ID do cliente", _clientId);
        Add(table, 3, "Machine ID", _machineId);
        Add(table, 4, "ID da licença", _licenseId);
        Add(table, 5, "Versão do produto", _version);
        Add(table, 6, "Data inicial", _starts);
        Add(table, 7, "Data final", _expires);
        Add(table, 8, "Tipo", _lifetime);
        Add(table, 9, "Recursos", _features);
        Add(table, 10, "Offline permitido (h)", _offlineHours);

        var importKey = new Button { Text = "Importar chave privada", AutoSize = true };
        importKey.Click += (_, _) => ImportKey();
        var keyPanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        keyPanel.Controls.Add(importKey); keyPanel.Controls.Add(_keyStatus);
        Add(table, 11, "Assinatura", keyPanel);

        var generate = new Button { Text = "Gerar licença", Width = 180, Height = 44 };
        generate.Click += (_, _) => Generate();
        Add(table, 12, "", generate);

        var note = new Label { AutoSize = true, MaximumSize = new Size(400, 0), Text = "A chave privada fica protegida pelo DPAPI do usuário atual do Windows. Ela nunca é incluída no plugin nem no instalador." };
        Add(table, 13, "Segurança", note);

        _lifetime.CheckedChanged += (_, _) => _expires.Enabled = !_lifetime.Checked;
        _licenseId.Text = "STR-" + DateTime.Now.ToString("yyyyMMdd-HHmm");
        _clientId.Text = "CLI-" + DateTime.Now.ToString("yyyyMMdd");
        RefreshKeyStatus();
    }

    private static void Add(TableLayoutPanel table, int row, string label, Control control)
    {
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(new Label { Text = label, AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, 0, row);
        table.Controls.Add(control, 1, row);
    }

    private void ImportKey()
    {
        using var ofd = new OpenFileDialog { Filter = "Chave privada PEM (*.pem)|*.pem|Todos os arquivos (*.*)|*.*" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        try { PrivateKeyStore.Import(ofd.FileName); MessageBox.Show("Chave privada importada e protegida para este usuário do Windows.", "STRUTURA"); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "STRUTURA", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        RefreshKeyStatus();
    }

    private void RefreshKeyStatus() => _keyStatus.Text = PrivateKeyStore.Exists ? "Chave pronta" : "Chave não importada";

    private void Generate()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_customer.Text) || string.IsNullOrWhiteSpace(_machineId.Text))
                throw new InvalidOperationException("Informe nome do cliente e Machine ID.");

            string issuedUtc = DateTimeOffset.UtcNow.ToString("O");
            string expiresUtc = _lifetime.Checked ? "" : new DateTimeOffset(_expires.Value.Date.AddDays(1).AddTicks(-1)).ToUniversalTime().ToString("O");
            string features = string.IsNullOrWhiteSpace(_features.Text) ? "FULL" : _features.Text.Trim();
            string licenseId = string.IsNullOrWhiteSpace(_licenseId.Text) ? "STR-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") : _licenseId.Text.Trim();
            string customer = _customer.Text.Trim();
            string machineId = _machineId.Text.Trim().ToUpperInvariant();

            string signature = LicenseCryptography.SignLegacyCompatible(
                ProductInfo.ProductCode, licenseId, customer, machineId, issuedUtc, expiresUtc, features, PrivateKeyStore.Load());

            var output = new
            {
                Payload = new
                {
                    Product = ProductInfo.ProductCode,
                    LicenseId = licenseId,
                    Customer = customer,
                    MachineId = machineId,
                    IssuedUtc = issuedUtc,
                    ExpiresUtc = expiresUtc,
                    Features = features
                },
                Signature = signature
            };

            using var sfd = new SaveFileDialog { Filter = "Licença STRUTURA (*.strutura.lic)|*.strutura.lic", FileName = Sanitize(_customer.Text) + ".strutura.lic" };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;
            File.WriteAllText(sfd.FileName, System.Text.Json.JsonSerializer.Serialize(output, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
            MessageBox.Show("Licença gerada. Compatível com o núcleo STRUTURA v2.8 e com o instalador profissional v3.", "STRUTURA", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "STRUTURA", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private static string Sanitize(string value)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_');
        return string.IsNullOrWhiteSpace(value) ? "cliente" : value.Trim();
    }
}
