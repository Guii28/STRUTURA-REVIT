using System.Globalization;
using System.Windows.Forms;

namespace StruturaTerreno;

internal enum MunicipalityAction { None, SaveLegend, ApplyRules, ExportPdf, ExportExcel, GenerateSheets }

internal sealed class MunicipalityForm : Form
{
    private readonly StudyData _study;
    private List<ZoneRule> _rules;
    private readonly ComboBox _zone = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _city = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _use = Box("Residencial");
    private readonly ComboBox _position = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _floors = new() { Minimum = 1, Maximum = 200, Value = 1 };
    private readonly ComboBox _profile = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _computable = Box();
    private readonly TextBox _upper = Box();
    private readonly TextBox _typical = Box();
    private readonly TextBox _potential = Box();
    private readonly TextBox _authorizedCA = Box();
    private readonly TextBox _authorizedFloors = Box();
    private List<FloorAreaData> _floorAreas = new();
    private readonly TextBox _built = Box("0");
    private readonly TextBox _projection = Box("0");
    private readonly TextBox _impermeable = Box("0");
    private readonly TextBox _permeable = Box("0");
    private readonly TextBox _height = Box("0");
    private readonly NumericUpDown _parking = new() { Minimum = 0, Maximum = 999 };
    private readonly TextBox _retention = Box("0");
    private readonly TextBox _recreation = Box("0");
    private readonly TextBox _roadWidth = Box("0");
    private readonly TextBox _sidewalkWidth = Box("0");
    private readonly TextBox _curbWidth = Box("0");
    private readonly TextBox _levelMin = Box("0");
    private readonly TextBox _levelMax = Box("0");
    private readonly TextBox _slopeMin = Box("0");
    private readonly TextBox _slopeMax = Box("0");
    private readonly TextBox _address = Box();
    private readonly TextBox _owner = Box();
    private readonly TextBox _responsible = Box();
    private readonly TextBox _rtProfession = Box();
    private readonly ComboBox _rtCouncil = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _rtRegistration = Box();
    private readonly ComboBox _rtState = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _rtResponsibilityType = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _rtResponsibilityNumber = Box();
    private readonly TextBox _notes = new() { Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly CheckBox _latOpenings = new() { Text = "Há aberturas voltadas às divisas laterais", Checked = true };
    private readonly CheckBox _rearOpenings = new() { Text = "Há aberturas voltadas à divisa de fundos", Checked = true };
    private readonly Label _ruleSummary = new() { AutoSize = false, BorderStyle = BorderStyle.FixedSingle };

    public MunicipalityAction Action { get; private set; } = MunicipalityAction.None;
    public MunicipalityProjectData ResultData { get; private set; }
    public string? ExportPath { get; private set; }

    public MunicipalityForm(StudyData study)
    {
        _study = study;
        ResultData = study.Municipality ?? new MunicipalityProjectData();
        _rules = ZoningCatalog.Load(ResultData.City);

        Text = "STRUTURA — Prefeitura / Zoneamento Municipal";
        Width = 890;
        Height = 980;
        AutoScroll = true;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        int y = 18;
        AddHeader("IDENTIFICAÇÃO / ZONEAMENTO", ref y);
        _city.Items.AddRange(ZoningCatalog.SupportedCities.Cast<object>().ToArray());
        _city.SelectedIndexChanged += (_, _) => ReloadZonesForCity();
        AddRow("Cidade", _city, ref y);
        AddRow("Zoneamento", _zone, ref y);
        _zone.SelectedIndexChanged += (_, _) => { ReloadProfiles(); RefreshRuleSummary(); };
        _profile.SelectedIndexChanged += (_, _) => RefreshRuleSummary();
        AddRow("Enquadramento na tabela de usos", _profile, ref y);
        AddRow("Uso da edificação", _use, ref y);
        _position.Items.AddRange(new object[] { "Meio de quadra", "Esquina" });
        AddRow("Posição do lote", _position, ref y);
        AddRow("Endereço / referência", _address, ref y);

        AddHeader("DADOS DO PROJETO", ref y);
        AddRow("Número de pavimentos", _floors, ref y);
        AddRow("Área construída total (m²)", _built, ref y);
        AddRow("Área computável para o CA (m²)", _computable, ref y);
        AddRow("Maior projeção superior (m²)", _upper, ref y);
        AddRow("Altura típica do pavimento (m)", _typical, ref y);
        AddRow("Documento de potencial adicional", _potential, ref y);
        AddRow("CA autorizado nesse documento", _authorizedCA, ref y);
        AddRow("Pavimentos autorizados (se houver)", _authorizedFloors, ref y);
        var floorsButton = new Button { Text = "Detalhar áreas e recuos por pavimento", Left=280, Top=y, Width=560, Height=30 };
        floorsButton.Click += (_, _) => EditFloors(); Controls.Add(floorsButton); y += 38;
        AddRow("Área de projeção (m²)", _projection, ref y);
        AddRow("Área impermeabilizada (m²)", _impermeable, ref y);
        AddRow("Área permeável (m²)", _permeable, ref y);
        AddRow("Altura da edificação (m)", _height, ref y);
        AddRow("Vagas projetadas", _parking, ref y);

        AddHeader("DADOS COMPLEMENTARES DA PRANCHA", ref y);
        AddRow("Volume de retenção de água (m³)", _retention, ref y);
        AddRow("Área de recreação (m²)", _recreation, ref y);
        AddRow("Largura da via (m)", _roadWidth, ref y);
        AddRow("Largura do passeio (m)", _sidewalkWidth, ref y);
        AddRow("Largura da guia rebaixada (m)", _curbWidth, ref y);
        AddRow("Desnível do passeio — mínimo (m)", _levelMin, ref y);
        AddRow("Desnível do passeio — máximo (m)", _levelMax, ref y);
        AddRow("Inclinação do passeio — mínima (%)", _slopeMin, ref y);
        AddRow("Inclinação do passeio — máxima (%)", _slopeMax, ref y);

        _latOpenings.Left = 25; _latOpenings.Top = y; _latOpenings.Width = 380;
        _rearOpenings.Left = 430; _rearOpenings.Top = y; _rearOpenings.Width = 380;
        Controls.Add(_latOpenings); Controls.Add(_rearOpenings); y += 34;

        AddHeader("RESPONSÁVEIS / OBSERVAÇÕES", ref y);
        AddRow("Proprietário", _owner, ref y);
        AddRow("Responsável técnico (nome)", _responsible, ref y);
        AddRow("Profissão / título", _rtProfession, ref y);
        _rtCouncil.Items.AddRange(new object[] { "CREA", "CAU", "CFT", "Outro" });
        AddRow("Conselho profissional", _rtCouncil, ref y);
        AddRow("Registro profissional", _rtRegistration, ref y);
        _rtState.Items.AddRange(new object[] { "AC","AL","AP","AM","BA","CE","DF","ES","GO","MA","MT","MS","MG","PA","PB","PR","PE","PI","RJ","RN","RS","RO","RR","SC","SP","SE","TO" });
        AddRow("UF do registro", _rtState, ref y);
        _rtResponsibilityType.Items.AddRange(new object[] { "ART", "RRT", "TRT", "Outro" });
        AddRow("Documento de responsabilidade", _rtResponsibilityType, ref y);
        AddRow("Número ART / RRT / TRT", _rtResponsibilityNumber, ref y);
        Controls.Add(new Label { Left = 25, Top = y + 4, Width = 240, Text = "Observações do projeto" });
        _notes.Left = 280; _notes.Top = y; _notes.Width = 560; _notes.Height = 55; Controls.Add(_notes); y += 68;

        _ruleSummary.Left = 25; _ruleSummary.Top = y; _ruleSummary.Width = 815; _ruleSummary.Height = 130;
        Controls.Add(_ruleSummary); y += 140;

        var config = new Button { Left = 25, Top = y, Width = 190, Height = 40, Text = "Configurar zoneamentos" };
        config.Click += (_, _) => ConfigureZones();
        var apply = new Button { Left = 225, Top = y, Width = 190, Height = 40, Text = "Aplicar norma ao estudo" };
        apply.Click += (_, _) => Finish(MunicipalityAction.ApplyRules);
        var legend = new Button { Left = 425, Top = y, Width = 190, Height = 40, Text = "Gerar / atualizar legenda" };
        legend.Click += (_, _) => Finish(MunicipalityAction.SaveLegend);
        var report = new Button { Left = 625, Top = y, Width = 215, Height = 40, Text = "Gerar relatório PDF" };
        report.Click += (_, _) => ChoosePdfAndFinish();
        Controls.Add(config); Controls.Add(apply); Controls.Add(legend); Controls.Add(report);
        y += 48;
        var excel = new Button { Left=25, Top=y, Width=815, Height=40, Text="GERAR MEMORIAL DE CÁLCULO EM EXCEL (.xlsx)" };
        excel.Click += (_, _) => ChooseExcelAndFinish(); Controls.Add(excel); y+=48;
        var sheets = new Button { Left = 25, Top = y, Width = 815, Height = 42, Text = "GERAR PACOTE COMPLETO NAS FOLHAS — implantação + áreas + memorial + conferência" };
        sheets.Click += (_, _) => Finish(MunicipalityAction.GenerateSheets);
        Controls.Add(sheets);
        y += 52;
        Controls.Add(new Label
        {
            Left = 25, Top = y, Width = 815, Height = 22,
            Text = Credits.CompactLine,
            ForeColor = System.Drawing.Color.DimGray,
            TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        });

        LoadExisting();
        ReloadZones(ResultData.ZoningCode);
        for(int i=0;i<_profile.Items.Count;i++) if(_profile.Items[i] is ZoneUseProfile pr && pr.Id==ResultData.UseProfile) _profile.SelectedIndex=i;
    }

    private void LoadExisting()
    {
        MunicipalityProjectData d = ResultData;
        _city.SelectedItem = ZoningCatalog.NormalizeCity(d.City);
        if (_city.SelectedIndex < 0) _city.SelectedIndex = 0;
        _use.Text = d.Use;
        _position.SelectedItem = d.LotPosition;
        if (_position.SelectedIndex < 0) _position.SelectedIndex = 0;
        _floors.Value = Math.Clamp(d.Floors, 1, 200);
        _built.Text = d.BuiltAreaSqM.ToString(CultureInfo.InvariantCulture);
        _computable.Text = d.ComputableAreaSqM?.ToString(CultureInfo.InvariantCulture) ?? "";
        _upper.Text = d.UpperProjectionAreaSqM?.ToString(CultureInfo.InvariantCulture) ?? "";
        _typical.Text = d.TypicalFloorHeightMeters?.ToString(CultureInfo.InvariantCulture) ?? "";
        _potential.Text = d.PotentialAuthorization;
        _authorizedCA.Text=d.AuthorizedFloorAreaRatio?.ToString(CultureInfo.InvariantCulture)??"";
        _authorizedFloors.Text=d.AuthorizedFloors?.ToString(CultureInfo.InvariantCulture)??"";
        _floorAreas = System.Text.Json.JsonSerializer.Deserialize<List<FloorAreaData>>(System.Text.Json.JsonSerializer.Serialize(d.FloorAreas)) ?? new();
        _projection.Text = d.ProjectionAreaSqM.ToString(CultureInfo.InvariantCulture);
        _impermeable.Text = d.ImpermeableAreaProvided || d.ImpermeableAreaSqM > 0 ? d.ImpermeableAreaSqM.ToString(CultureInfo.InvariantCulture) : "";
        _permeable.Text = d.PermeableAreaProvided || d.PermeableAreaSqM > 0 ? d.PermeableAreaSqM.ToString(CultureInfo.InvariantCulture) : "";
        _height.Text = d.BuildingHeightMeters.ToString(CultureInfo.InvariantCulture);
        _parking.Value = Math.Clamp(d.ParkingSpaces, 0, 999);
        _retention.Text = d.WaterRetentionVolumeM3.ToString(CultureInfo.InvariantCulture);
        _recreation.Text = d.RecreationAreaSqM.ToString(CultureInfo.InvariantCulture);
        _roadWidth.Text = d.RoadWidthMeters.ToString(CultureInfo.InvariantCulture);
        _sidewalkWidth.Text = d.SidewalkWidthMeters.ToString(CultureInfo.InvariantCulture);
        _curbWidth.Text = d.LoweredCurbWidthMeters.ToString(CultureInfo.InvariantCulture);
        _levelMin.Text = d.SidewalkLevelMinMeters.ToString(CultureInfo.InvariantCulture);
        _levelMax.Text = d.SidewalkLevelMaxMeters.ToString(CultureInfo.InvariantCulture);
        _slopeMin.Text = d.SidewalkSlopeMinPercent.ToString(CultureInfo.InvariantCulture);
        _slopeMax.Text = d.SidewalkSlopeMaxPercent.ToString(CultureInfo.InvariantCulture);
        _address.Text = d.Address;
        _owner.Text = d.Owner;
        _responsible.Text = !string.IsNullOrWhiteSpace(d.TechnicalResponsibleName) ? d.TechnicalResponsibleName : d.TechnicalResponsible;
        _rtProfession.Text = d.TechnicalResponsibleProfession;
        _rtCouncil.SelectedItem = string.IsNullOrWhiteSpace(d.TechnicalResponsibleCouncil) ? "CREA" : d.TechnicalResponsibleCouncil;
        if (_rtCouncil.SelectedIndex < 0) _rtCouncil.SelectedItem = "Outro";
        _rtRegistration.Text = d.TechnicalResponsibleRegistration;
        _rtState.SelectedItem = string.IsNullOrWhiteSpace(d.TechnicalResponsibleState) ? "PR" : d.TechnicalResponsibleState;
        if (_rtState.SelectedIndex < 0) _rtState.SelectedItem = "PR";
        _rtResponsibilityType.SelectedItem = string.IsNullOrWhiteSpace(d.TechnicalResponsibilityType) ? "ART" : d.TechnicalResponsibilityType;
        if (_rtResponsibilityType.SelectedIndex < 0) _rtResponsibilityType.SelectedItem = "Outro";
        _rtResponsibilityNumber.Text = d.TechnicalResponsibilityNumber;
        _notes.Text = d.Notes;
        _latOpenings.Checked = d.HasLateralOpenings;
        _rearOpenings.Checked = d.HasRearOpenings;
    }

    private void ReloadZones(string? selectCode)
    {
        _rules = ZoningCatalog.Load(Convert.ToString(_city.SelectedItem));
        _zone.Items.Clear();
        foreach (ZoneRule r in _rules) _zone.Items.Add($"{r.Code} — {r.Name}");
        int idx = _rules.FindIndex(r => r.Code.Equals(selectCode, StringComparison.OrdinalIgnoreCase));
        _zone.SelectedIndex = idx;
        RefreshRuleSummary();
    }

    private void ReloadZonesForCity()
    {
        try { ReloadZones(null); }
        catch(Exception ex) { _rules=new();_zone.Items.Clear();_ruleSummary.Text=ex.Message; MessageBox.Show(ex.Message,"STRUTURA",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
    }

    private void ConfigureZones()
    {
        string? oldCode = CurrentRule()?.Code;
        using var f = new ZoneConfigForm(Convert.ToString(_city.SelectedItem) ?? "Irati - PR", _rules);
        f.ShowDialog(this);
        ReloadZones(oldCode);
    }

    private void RefreshRuleSummary()
    {
        ZoneRule? r = CurrentRule();
        if (r == null) { _ruleSummary.Text = "Nenhum zoneamento selecionado."; return; }
        if (r.IsRetired) { _ruleSummary.Text="Cadastro antigo: selecione uma zona revisada."; return; }
        r = ZoningCatalog.Resolve(r, new MunicipalityProjectData { UseProfile=(_profile.SelectedItem as ZoneUseProfile)?.Id ?? "", LotPosition=Convert.ToString(_position.SelectedItem) ?? "Meio de quadra" });
        string to = F(r.MaxOccupancyGroundPercent, "%");
        string ca = F(r.BasicFloorAreaRatio ?? r.MaxFloorAreaRatio, "");
        string tp = F(r.MinPermeabilityPercent, "%");
        string pav = r.MaxFloors?.ToString() ?? "REVISAR";
        _ruleSummary.Text = $"{r.Code} — {r.Name}\r\nTO máx.: {to}   |   CA básico/adotado: {ca}   |   Permeabilidade mín.: {tp}   |   Pavimentos máx.: {pav}\r\n{r.VerificationStatus} | {r.LegalReference}\r\n{r.Notes}";
    }

    private ZoneRule? CurrentRule()
        => _zone.SelectedIndex >= 0 && _zone.SelectedIndex < _rules.Count ? _rules[_zone.SelectedIndex] : null;

    private void ReloadProfiles()
    {
        _profile.Items.Clear();
        var r=CurrentRule();
        _profile.Items.Add(new ZoneUseProfile { Id="", Name=r?.UseProfiles.Count>0?"Selecione o uso legal (obrigatório)":"Conferência geral — confirmar uso na consulta municipal" });
        if(r!=null) foreach(var p in r.UseProfiles) _profile.Items.Add(p);
        _profile.SelectedIndex=0; _profile.Enabled=r?.UseProfiles.Count>0;
    }
    private void EditFloors()
    {
        using var form=new FloorScheduleForm(_floorAreas,(int)_floors.Value);
        if(form.ShowDialog(this)!=DialogResult.OK) return;
        _floorAreas=form.Result;
        if(_floorAreas.Count==0) return;
        _built.Text=_floorAreas.Sum(f=>f.BuiltAreaSqM).ToString(CultureInfo.InvariantCulture);
        _computable.Text=_floorAreas.Sum(f=>f.ComputableAreaSqM).ToString(CultureInfo.InvariantCulture);
        var first=_floorAreas.FirstOrDefault(f=>f.Number==1);
        if(first!=null) _projection.Text=first.ProjectionAreaSqM.ToString(CultureInfo.InvariantCulture);
    }
    private void ChooseExcelAndFinish()
    {
        try
        {
            ReadForm();
            using var dialog=new SaveFileDialog { Filter="Memorial Excel (*.xlsx)|*.xlsx", FileName=$"Memorial_{SafeFile(ResultData.City)}_{ResultData.ZoningCode}.xlsx", DefaultExt="xlsx", AddExtension=true };
            if(dialog.ShowDialog(this)!=DialogResult.OK) return;
            ExportPath=dialog.FileName; Action=MunicipalityAction.ExportExcel; DialogResult=DialogResult.OK; Close();
        }
        catch(Exception ex) { MessageBox.Show(ex.Message,"STRUTURA",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
    }
    private void ChoosePdfAndFinish()
    {
        try
        {
            ReadForm();
            using var sfd = new SaveFileDialog
            {
                Filter = "Relatório PDF (*.pdf)|*.pdf",
                FileName = $"Relatorio_Prefeitura_{SafeFile(ResultData.City)}_{ResultData.ZoningCode}.pdf",
                AddExtension = true,
                DefaultExt = "pdf"
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;
            ExportPath = sfd.FileName;
            Action = MunicipalityAction.ExportPdf;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "STRUTURA", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void Finish(MunicipalityAction action)
    {
        try
        {
            ReadForm();
            Action = action;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "STRUTURA", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void ReadForm()
    {
        ZoneRule r = CurrentRule() ?? throw new InvalidOperationException("Selecione o zoneamento.");
        if(r.IsRetired) throw new InvalidOperationException("Selecione uma zona do catálogo revisado.");
        if(r.UseProfiles.Count>0 && string.IsNullOrEmpty((_profile.SelectedItem as ZoneUseProfile)?.Id)) throw new InvalidOperationException("Selecione o enquadramento na tabela de usos.");
        ResultData = new MunicipalityProjectData
        {
            UseProfile=(_profile.SelectedItem as ZoneUseProfile)?.Id ?? "",
            ComputableAreaSqM=Optional(_computable.Text,"Área computável"),
            UpperProjectionAreaSqM=Optional(_upper.Text,"Projeção superior"),
            TypicalFloorHeightMeters=Optional(_typical.Text,"Altura típica"),
            PotentialAuthorization=_potential.Text.Trim(),
            AuthorizedFloorAreaRatio=Optional(_authorizedCA.Text,"CA autorizado"),
            AuthorizedFloors=OptionalInteger(_authorizedFloors.Text),
            FloorAreas=_floorAreas,
            PermeableAreaProvided=!string.IsNullOrWhiteSpace(_permeable.Text),
            ImpermeableAreaProvided=!string.IsNullOrWhiteSpace(_impermeable.Text),
            City = Convert.ToString(_city.SelectedItem) ?? "Irati - PR",
            ZoningCode = r.Code,
            Use = _use.Text.Trim(),
            LotPosition = Convert.ToString(_position.SelectedItem) ?? "Meio de quadra",
            Floors = (int)_floors.Value,
            BuiltAreaSqM = NonNegative(_built.Text, "Área construída"),
            ProjectionAreaSqM = NonNegative(_projection.Text, "Área de projeção"),
            ImpermeableAreaSqM = Optional(_impermeable.Text, "Área impermeabilizada") ?? 0,
            PermeableAreaSqM = Optional(_permeable.Text, "Área permeável") ?? 0,
            BuildingHeightMeters = NonNegative(_height.Text, "Altura"),
            ParkingSpaces = (int)_parking.Value,
            WaterRetentionVolumeM3 = NonNegative(_retention.Text, "Volume de retenção"),
            RecreationAreaSqM = NonNegative(_recreation.Text, "Área de recreação"),
            RoadWidthMeters = NonNegative(_roadWidth.Text, "Largura da via"),
            SidewalkWidthMeters = NonNegative(_sidewalkWidth.Text, "Largura do passeio"),
            LoweredCurbWidthMeters = NonNegative(_curbWidth.Text, "Guia rebaixada"),
            SidewalkLevelMinMeters = NonNegative(_levelMin.Text, "Desnível mínimo do passeio"),
            SidewalkLevelMaxMeters = NonNegative(_levelMax.Text, "Desnível máximo do passeio"),
            SidewalkSlopeMinPercent = NonNegative(_slopeMin.Text, "Inclinação mínima do passeio"),
            SidewalkSlopeMaxPercent = NonNegative(_slopeMax.Text, "Inclinação máxima do passeio"),
            Address = _address.Text.Trim(),
            Owner = _owner.Text.Trim(),
            TechnicalResponsible = _responsible.Text.Trim(),
            TechnicalResponsibleName = _responsible.Text.Trim(),
            TechnicalResponsibleProfession = _rtProfession.Text.Trim(),
            TechnicalResponsibleCouncil = Convert.ToString(_rtCouncil.SelectedItem) ?? "CREA",
            TechnicalResponsibleRegistration = _rtRegistration.Text.Trim(),
            TechnicalResponsibleState = Convert.ToString(_rtState.SelectedItem) ?? "PR",
            TechnicalResponsibilityType = Convert.ToString(_rtResponsibilityType.SelectedItem) ?? "ART",
            TechnicalResponsibilityNumber = _rtResponsibilityNumber.Text.Trim(),
            Notes = _notes.Text.Trim(),
            HasLateralOpenings = _latOpenings.Checked,
            HasRearOpenings = _rearOpenings.Checked
        };
        var candidate=System.Text.Json.JsonSerializer.Deserialize<StudyData>(System.Text.Json.JsonSerializer.Serialize(_study))!;
        candidate.Municipality=ResultData;
        MunicipalityEngine.Analyze(candidate,ZoningCatalog.Resolve(r,ResultData));
    }

    private static double? Optional(string s,string field) => string.IsNullOrWhiteSpace(s)?null:NonNegative(s,field);
    private static int? OptionalInteger(string s) { if(string.IsNullOrWhiteSpace(s))return null; if(int.TryParse(s,out int value)&&value>0)return value;throw new InvalidOperationException("Informe um número inteiro positivo de pavimentos autorizados."); }

    private static double NonNegative(string text, string field)
    {
        string s = text.Trim().Replace(',', '.');
        if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) || !double.IsFinite(v) || v < 0)
            throw new InvalidOperationException($"Confira o campo '{field}'.");
        return v;
    }

    private static string SafeFile(string s)
        => string.Concat(s.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch)).Replace(' ', '_');

    private static string F(double? v, string suffix) => v.HasValue ? $"{v.Value:0.##}{suffix}" : "REVISAR";
    private static TextBox Box(string text = "") => new() { Text = text, Height = 26 };
    private void AddHeader(string text, ref int y)
    {
        Controls.Add(new Label { Left = 25, Top = y, Width = 815, Height = 23, Text = text, Font = new System.Drawing.Font("Segoe UI", 9, System.Drawing.FontStyle.Bold) });
        y += 27;
    }
    private void AddRow(string label, Control control, ref int y)
    {
        Controls.Add(new Label { Left = 25, Top = y + 5, Width = 245, Text = label });
        control.Left = 280; control.Top = y; control.Width = 560; control.Height = 26;
        Controls.Add(control); y += 32;
    }
}

internal sealed class ZoneConfigForm : Form
{
    private readonly string _city;
    private readonly List<ZoneRule> _rules;
    private readonly ComboBox _zone = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Dictionary<string, TextBox> _boxes = new();
    private readonly CheckBox _special = new() { Text = "Regra especial / requer revisão" };
    private readonly CheckBox _latExempt = new() { Text = "Até 2 pav.: lateral sem abertura pode dispensar recuo" };
    private readonly CheckBox _rearExempt = new() { Text = "Até 2 pav.: fundos sem abertura pode dispensar recuo" };
    private readonly TextBox _notes = new() { Multiline = true, ScrollBars = ScrollBars.Vertical };
    private int _currentIndex = -1;
    private readonly List<(int Zone,int Profile)> _entries = new();

    public ZoneConfigForm(string city, List<ZoneRule> rules)
    {
        _city = ZoningCatalog.NormalizeCity(city);
        _rules = rules.Select(Clone).ToList();
        Text = $"Configuração de zoneamentos — {_city}";
        Width = 820; Height = 900; AutoScroll = true; StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;

        int y = 20;
        Controls.Add(new Label { Left = 20, Top = y + 5, Width = 220, Text = "Zoneamento" });
        _zone.Left = 250; _zone.Top = y; _zone.Width = 470; Controls.Add(_zone); y += 38;
        BuildEntries();
        _zone.SelectedIndexChanged += (_, _) =>
        {
            if(_zone.SelectedIndex==_currentIndex) return;
            try { if(_currentIndex>=0) SaveCurrentToMemory(); _currentIndex=_zone.SelectedIndex; LoadCurrent(); }
            catch(Exception ex) { _zone.SelectedIndex=_currentIndex; MessageBox.Show(ex.Message,"STRUTURA"); }
        };

        Add("Testada mínima — meio de quadra (m)", "MinFront", ref y);
        Add("Área mínima — meio de quadra (m²)", "MinArea", ref y);
        Add("Testada mínima — esquina (m)", "CornerFront", ref y);
        Add("Área mínima — esquina (m²)", "CornerArea", ref y);
        Add("Pavimentos máximos", "Floors", ref y);
        Add("Coeficiente de aproveitamento básico", "BasicCA", ref y);
        Add("Coeficiente de aproveitamento máximo", "CA", ref y);
        Add("Pavimentos básicos", "BasicFloors", ref y);
        Add("Altura máxima (m)", "MaxHeight", ref y);
        Add("Base legal / artigo / anexo", "Law", ref y);
        Add("Endereço da fonte oficial", "Source", ref y);
        Add("Taxa de ocupação — térreo (%)", "TOGround", ref y);
        Add("Taxa de ocupação — demais (%)", "TOOther", ref y);
        Add("Permeabilidade mínima (%)", "Perm", ref y);
        Add("Recuo frontal (m)", "FrontSet", ref y);
        Add("Recuo lateral até 2 pav. — com abertura (m)", "Lat2", ref y);
        Add("Recuo lateral acima de 2 pav. (m)", "LatMore", ref y);
        Add("Recuo fundos até 2 pav. — com abertura (m)", "Rear2", ref y);
        Add("Recuo fundos acima de 2 pav. (m)", "RearMore", ref y);

        _latExempt.Left = 250; _latExempt.Top = y; _latExempt.Width = 470; Controls.Add(_latExempt); y += 28;
        _rearExempt.Left = 250; _rearExempt.Top = y; _rearExempt.Width = 470; Controls.Add(_rearExempt); y += 28;
        _special.Left = 250; _special.Top = y; _special.Width = 420; Controls.Add(_special); y += 35;
        Controls.Add(new Label { Left = 20, Top = y + 5, Width = 220, Text = "Observações / exceções" });
        _notes.Left = 250; _notes.Top = y; _notes.Width = 470; _notes.Height = 75; Controls.Add(_notes); y += 90;

        var save = new Button { Left = 350, Top = y, Width = 180, Height = 40, Text = "Salvar configurações" };
        save.Click += (_, _) => SaveAll();
        var reset = new Button { Left = 540, Top = y, Width = 180, Height = 40, Text = "Restaurar esta cidade" };
        reset.Click += (_, _) => ResetDefaults();
        Controls.Add(save); Controls.Add(reset);

        if (_zone.Items.Count > 0) _zone.SelectedIndex = 0;
    }

    private void Add(string label, string key, ref int y)
    {
        Controls.Add(new Label { Left = 20, Top = y + 5, Width = 310, Text = label });
        var b = new TextBox { Left = 350, Top = y, Width = 370, Height = 25 };
        _boxes[key] = b; Controls.Add(b); y += 34;
    }

    private void BuildEntries()
    {
        _entries.Clear();_zone.Items.Clear();
        for(int i=0;i<_rules.Count;i++)
        {
            var r=_rules[i];
            if(r.UseProfiles.Count==0){_entries.Add((i,-1));_zone.Items.Add($"{r.Code} — {r.Name}");}
            else for(int n=0;n<r.UseProfiles.Count;n++){_entries.Add((i,n));_zone.Items.Add($"{r.Code} / {r.UseProfiles[n].Name}");}
        }
    }
    private ZoneRule EditableRule()
    { var e=_entries[_currentIndex]; return e.Profile<0?_rules[e.Zone]:_rules[e.Zone].UseProfiles[e.Profile].Rule; }
    private void LoadCurrent()
    {
        if (_currentIndex < 0) return;
        var r = EditableRule();
        Set("MinFront", r.MinFrontageMiddleMeters); Set("MinArea", r.MinAreaMiddleSqM);
        Set("CornerFront", r.MinFrontageCornerMeters); Set("CornerArea", r.MinAreaCornerSqM);
        _boxes["Floors"].Text = r.MaxFloors?.ToString(CultureInfo.InvariantCulture) ?? "";
        Set("BasicCA",r.BasicFloorAreaRatio);Set("BasicFloors",r.BasicFloors);Set("MaxHeight",r.MaxHeightMeters);
        _boxes["Law"].Text=r.LegalReference;_boxes["Source"].Text=r.SourceUrl;
        Set("CA", r.MaxFloorAreaRatio); Set("TOGround", r.MaxOccupancyGroundPercent); Set("TOOther", r.MaxOccupancyOtherPercent);
        Set("Perm", r.MinPermeabilityPercent); Set("FrontSet", r.FrontSetbackMeters); Set("Lat2", r.LateralSetbackUpTo2Meters);
        Set("LatMore", r.LateralSetbackAbove2Meters); Set("Rear2", r.RearSetbackUpTo2Meters); Set("RearMore", r.RearSetbackAbove2Meters);
        _latExempt.Checked = r.LateralNoOpeningExemptUpTo2; _rearExempt.Checked = r.RearNoOpeningExemptUpTo2;
        _special.Checked = r.SpecialRule; _notes.Text = r.Notes;
    }

    private void SaveCurrentToMemory()
    {
        if (_currentIndex < 0) return;
        var previous=EditableRule();
        var r = Clone(previous);
        r.MinFrontageMiddleMeters = NullableDouble("MinFront"); r.MinAreaMiddleSqM = NullableDouble("MinArea");
        r.MinFrontageCornerMeters = NullableDouble("CornerFront"); r.MinAreaCornerSqM = NullableDouble("CornerArea");
        r.BasicFloorAreaRatio=NullableDouble("BasicCA");r.BasicFloors=NullableInt("BasicFloors");r.MaxHeightMeters=NullableDouble("MaxHeight");
        r.LegalReference=_boxes["Law"].Text.Trim();r.SourceUrl=_boxes["Source"].Text.Trim();
        r.MaxFloors = NullableInt("Floors"); r.MaxFloorAreaRatio = NullableDouble("CA");
        r.MaxOccupancyGroundPercent = NullableDouble("TOGround"); r.MaxOccupancyOtherPercent = NullableDouble("TOOther");
        r.MinPermeabilityPercent = NullableDouble("Perm"); r.FrontSetbackMeters = NullableDouble("FrontSet");
        r.LateralSetbackUpTo2Meters = NullableDouble("Lat2"); r.LateralSetbackAbove2Meters = NullableDouble("LatMore");
        r.RearSetbackUpTo2Meters = NullableDouble("Rear2"); r.RearSetbackAbove2Meters = NullableDouble("RearMore");
        r.LateralNoOpeningExemptUpTo2 = _latExempt.Checked; r.RearNoOpeningExemptUpTo2 = _rearExempt.Checked;
        r.SpecialRule = _special.Checked; r.Notes = _notes.Text.Trim();
        ZoningCatalog.Validate(new List<ZoneRule>{r});
        if(System.Text.Json.JsonSerializer.Serialize(previous)!=System.Text.Json.JsonSerializer.Serialize(r))
        {

            r.IsUserOverride=true; r.RequiresManualReview=true;
            if(previous.FrontSetbackMeters!=r.FrontSetbackMeters || previous.LateralSetbackUpTo2Meters!=r.LateralSetbackUpTo2Meters || previous.LateralSetbackAbove2Meters!=r.LateralSetbackAbove2Meters || previous.RearSetbackUpTo2Meters!=r.RearSetbackUpTo2Meters || previous.RearSetbackAbove2Meters!=r.RearSetbackAbove2Meters) r.SetbackMethod="Standard";
            r.VerificationStatus="Configuração local — conferir fonte e vigência";
        }
        var entry=_entries[_currentIndex];
        if(entry.Profile<0)_rules[entry.Zone]=r;
        else { var parent=_rules[entry.Zone];parent.UseProfiles[entry.Profile].Rule=r;if(r.IsUserOverride){parent.IsUserOverride=true;parent.RequiresManualReview=true;} }
    }

    private void SaveAll()
    {
        try
        {
            SaveCurrentToMemory();
            ZoningCatalog.Save(_city, _rules);
            MessageBox.Show("Configurações salvas.", "STRUTURA", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK; Close();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "STRUTURA", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void ResetDefaults()
    {
        if (MessageBox.Show("Restaurar o catálogo de referência desta cidade? A configuração atual será preservada em backup.", "STRUTURA", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        ZoningCatalog.ResetDefaults(_city);
        _currentIndex = -1;
        _rules.Clear(); _rules.AddRange(ZoningCatalog.Load(_city));
        BuildEntries();
        if (_zone.Items.Count > 0) _zone.SelectedIndex = 0;
    }

    private void Set(string key, double? v) => _boxes[key].Text = v?.ToString(CultureInfo.InvariantCulture) ?? "";
    private double? NullableDouble(string key)
    {
        string s = _boxes[key].Text.Trim(); if (string.IsNullOrEmpty(s)) return null;
        s = s.Replace(',', '.');
        if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) || !double.IsFinite(v) || v < 0) throw new InvalidOperationException($"Valor inválido em '{key}'.");
        return v;
    }
    private int? NullableInt(string key)
    {
        string s = _boxes[key].Text.Trim(); if (string.IsNullOrEmpty(s)) return null;
        if (!int.TryParse(s, out int v) || v < 0) throw new InvalidOperationException($"Valor inválido em '{key}'.");
        return v;
    }
    private static ZoneRule Clone(ZoneRule r) => ZoningCatalog.Clone(r);
}
