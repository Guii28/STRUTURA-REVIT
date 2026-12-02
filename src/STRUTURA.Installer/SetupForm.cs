using STRUTURA.Licensing;
using STRUTURA.MachineIdentity;

namespace STRUTURA.Installer;

internal sealed class SetupForm : Form
{
    private readonly Label _revit = new() { AutoSize = true };
    private readonly TextBox _machine = new() { ReadOnly = true, Width = 330 };
    private readonly TextBox _license = new() { ReadOnly = true, Width = 330 };
    private readonly Label _licenseStatus = new() { AutoSize = true };
    private readonly Button _install = new() { Text = "Instalar STRUTURA", Width = 190, Height = 42, Enabled = false };
    private string? _revitPath;
    private string? _selectedLicense;

    public SetupForm()
    {
        Text = "STRUTURA Setup - Revit 2027";
        Icon = Branding.LoadIcon();
        Width = 700; Height = 600; StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        BackColor = Color.White;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(28), ColumnCount = 1, RowCount = 11, AutoScroll = true };
        Controls.Add(root);

        var brandImage = Branding.LoadHorizontalLogo();
        if (brandImage != null)
        {
            var brand = new PictureBox { Image = brandImage, SizeMode = PictureBoxSizeMode.Zoom, Width = 420, Height = 105, Margin = new Padding(0, 0, 0, 14) };
            root.Controls.Add(brand);
        }

        root.Controls.Add(new Label { Text = "Bem-vindo ao instalador STRUTURA", AutoSize = true, Font = new Font("Segoe UI", 16, FontStyle.Bold) });
        root.Controls.Add(new Label { Text = "Este instalador detecta o Autodesk Revit 2027, valida sua licença e instala o plugin automaticamente.", AutoSize = true, MaximumSize = new Size(610, 0) });

        var detect = new Button { Text = "Detectar Revit 2027", Width = 180, Height = 34 };
        detect.Click += (_, _) => DetectRevit();
        var detectPanel = new FlowLayoutPanel { AutoSize = true }; detectPanel.Controls.Add(detect); detectPanel.Controls.Add(_revit); root.Controls.Add(detectPanel);

        _machine.Text = MachineIdentityService.GetMachineId();
        var copy = new Button { Text = "Copiar ID da Máquina", Width = 170, Height = 30 };
        copy.Click += (_, _) => { Clipboard.SetText(_machine.Text); MessageBox.Show("ID copiado.", "STRUTURA"); };
        var machinePanel = new FlowLayoutPanel { AutoSize = true }; machinePanel.Controls.Add(new Label { Text = "Machine ID:", AutoSize = true, Padding = new Padding(0, 7, 5, 0) }); machinePanel.Controls.Add(_machine); machinePanel.Controls.Add(copy); root.Controls.Add(machinePanel);

        var choose = new Button { Text = "Selecionar arquivo de licença", Width = 200, Height = 34 };
        choose.Click += (_, _) => ChooseLicense();
        var licPanel = new FlowLayoutPanel { AutoSize = true }; licPanel.Controls.Add(choose); licPanel.Controls.Add(_license); root.Controls.Add(licPanel);
        root.Controls.Add(_licenseStatus);

        _install.Click += (_, _) => InstallNow();
        root.Controls.Add(_install);
        root.Controls.Add(new Label { Text = "A instalação é feita no seu perfil do Windows. Nenhuma DLL ou arquivo .addin precisa ser copiado manualmente.", AutoSize = true, MaximumSize = new Size(610, 0) });
        DetectRevit();
    }

    private void DetectRevit()
    {
        _revitPath = RevitDetector.Find2027();
        _revit.Text = _revitPath == null ? "Não encontrado" : "Encontrado: " + _revitPath;
        _revit.ForeColor = _revitPath == null ? Color.DarkRed : Color.DarkGreen;
        UpdateInstallState();
    }

    private void ChooseLicense()
    {
        using var ofd = new OpenFileDialog { Filter = "Licença STRUTURA (*.strutura.lic;*.strlic)|*.strutura.lic;*.strlic|Todos os arquivos (*.*)|*.*" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        var status = LicenseService.CheckFile(ofd.FileName);
        _selectedLicense = status.Valid ? ofd.FileName : null;
        _license.Text = ofd.FileName;
        _licenseStatus.Text = status.Valid ? "Licença válida: " + status.Payload?.Customer : status.Message;
        _licenseStatus.ForeColor = status.Valid ? Color.DarkGreen : Color.DarkRed;
        UpdateInstallState();
    }

    private void UpdateInstallState() => _install.Enabled = _revitPath != null && _selectedLicense != null;

    private void InstallNow()
    {
        try
        {
            if (_revitPath == null || _selectedLicense == null) return;
            if (!LicenseService.InstallLicense(_selectedLicense, out string message)) throw new InvalidOperationException(message);
            InstallerEngine.Install(_revitPath);
            MessageBox.Show("STRUTURA instalado com sucesso.\r\n\r\nAbra o Revit 2027 e procure a aba STRUTURA.", "STRUTURA", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "STRUTURA", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
