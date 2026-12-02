using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Forms;
using System.Windows.Media.Imaging;

namespace STRUTURA.LiveCompliance;

[System.Reflection.Obfuscation(Exclude = true, ApplyToMembers = true)]
public sealed class LiveComplianceApp : Autodesk.Revit.UI.IExternalApplication
{
    private static System.Windows.Forms.Timer? _timer;

    public Autodesk.Revit.UI.Result OnStartup(Autodesk.Revit.UI.UIControlledApplication application)
    {
        // O núcleo v2.8 cria os botões do Ribbon. Este complemento aplica os ícones
        // depois que o painel já existe, sem alterar a DLL funcional do plugin principal.
        RibbonBranding.Apply(application);

        _timer = new System.Windows.Forms.Timer { Interval = 350 };
        _timer.Tick += (_, _) => FormWatcher.Scan();
        _timer.Start();
        return Autodesk.Revit.UI.Result.Succeeded;
    }

    public Autodesk.Revit.UI.Result OnShutdown(Autodesk.Revit.UI.UIControlledApplication application)
    {
        if (_timer != null)
        {
            _timer.Stop();
            _timer.Dispose();
            _timer = null;
        }
        LiveContextStore.Current = null;
        return Autodesk.Revit.UI.Result.Succeeded;
    }
}

internal static class RibbonBranding
{
    private const string TabName = "STRUTURA";
    private const string PanelName = "Implantação";

    public static void Apply(Autodesk.Revit.UI.UIControlledApplication application)
    {
        try
        {
            Autodesk.Revit.UI.RibbonPanel? panel = application.GetRibbonPanels(TabName)
                .FirstOrDefault(p => string.Equals(p.Name, PanelName, StringComparison.OrdinalIgnoreCase));
            if (panel == null) return;

            foreach (Autodesk.Revit.UI.RibbonItem item in panel.GetItems())
            {
                if (item is not Autodesk.Revit.UI.PushButton button) continue;

                string? icon = button.Name switch
                {
                    "StruturaTerrenoCommand" => "Terrain",
                    "StruturaMunicipalityCommand" => "CityHall",
                    "StruturaLicenseCommand" => "License",
                    "StruturaCreditsCommand" => "Credits",
                    _ => null
                };

                if (icon != null) ApplyIcon(button, icon);
            }
        }
        catch
        {
            // Falha visual nunca deve impedir o carregamento do plugin.
        }
    }

    private static void ApplyIcon(Autodesk.Revit.UI.PushButton button, string iconName)
    {
        BitmapImage? small = LoadImage($"STRUTURA.LiveCompliance.Resources.{iconName}16.png");
        BitmapImage? large = LoadImage($"STRUTURA.LiveCompliance.Resources.{iconName}32.png");
        if (small != null) button.Image = small;
        if (large != null) button.LargeImage = large;
    }

    private static BitmapImage? LoadImage(string resourceName)
    {
        using Stream? stream = typeof(RibbonBranding).Assembly.GetManifestResourceStream(resourceName);
        if (stream == null) return null;

        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }
}

internal static class FormWatcher
{
    private static readonly ConditionalWeakTable<Form, LiveMunicipalityOverlay> Municipality = new();
    private static readonly ConditionalWeakTable<Form, LiveFloorOverlay> Floors = new();

    public static void Scan()
    {
        try
        {
            foreach (Form form in System.Windows.Forms.Application.OpenForms.Cast<Form>().ToArray())
            {
                if (form.IsDisposed) continue;
                string fullName = form.GetType().FullName ?? string.Empty;
                if (fullName == "StruturaTerreno.MunicipalityForm" || form.Text.Contains("Prefeitura / Zoneamento Municipal", StringComparison.OrdinalIgnoreCase))
                {
                    Municipality.GetValue(form, f => new LiveMunicipalityOverlay(f)).RefreshFromTimer();
                }
                else if (fullName == "StruturaTerreno.FloorScheduleForm" || form.Text.Contains("áreas e recuos por pavimento", StringComparison.OrdinalIgnoreCase))
                {
                    Floors.GetValue(form, f => new LiveFloorOverlay(f)).RefreshFromTimer();
                }
            }
        }
        catch
        {
            // O complemento nunca deve impedir o funcionamento do plugin principal.
        }
    }
}

internal enum LiveState { Neutral, Good, Warning, Bad }

internal sealed class InlineIndicator
{
    public required Label Text { get; init; }
    public required Label Star { get; init; }
}

internal sealed class LiveContextSnapshot
{
    public double TerrainAreaSqM { get; init; }
    public int ProjectFloors { get; init; }
    public double? GroundOccupancyPercent { get; init; }
    public double? UpperOccupancyPercent { get; init; }
    public int UpperOccupancyStartFloor { get; init; } = 2;
    public int? UpperOccupancyKnownThroughFloor { get; init; }
    public double? FrontSetbackMeters { get; init; }
    public double? LateralSetbackUpTo2Meters { get; init; }
    public double? LateralSetbackAbove2Meters { get; init; }
    public double? RearSetbackUpTo2Meters { get; init; }
    public double? RearSetbackAbove2Meters { get; init; }
    public bool LateralNoOpeningExempt { get; init; }
    public bool RearNoOpeningExempt { get; init; }
    public int NoOpeningExemptionMaxFloors { get; init; } = 2;
    public bool HasLateralOpenings { get; init; }
    public bool HasRearOpenings { get; init; }
    public string SetbackMethod { get; init; } = "Standard";
}

internal static class LiveContextStore
{
    public static LiveContextSnapshot? Current { get; set; }
}

internal sealed class LiveMunicipalityOverlay
{
    private static readonly BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly System.Drawing.Color BrandNavy = System.Drawing.Color.FromArgb(7, 31, 64);
    private static readonly System.Drawing.Color BrandOrange = System.Drawing.Color.FromArgb(255, 103, 0);

    private readonly Form _form;
    private readonly object? _study;
    private readonly ComboBox? _city;
    private readonly ComboBox? _zone;
    private readonly ComboBox? _profile;
    private readonly ComboBox? _position;
    private readonly NumericUpDown? _floors;
    private readonly TextBox? _built;
    private readonly TextBox? _computable;
    private readonly TextBox? _upper;
    private readonly TextBox? _potential;
    private readonly TextBox? _authorizedCA;
    private readonly TextBox? _authorizedFloors;
    private readonly TextBox? _projection;
    private readonly TextBox? _impermeable;
    private readonly TextBox? _permeable;
    private readonly TextBox? _height;
    private readonly CheckBox? _latOpenings;
    private readonly CheckBox? _rearOpenings;
    private readonly Label? _ruleSummary;
    private readonly ToolTip _toolTip = new() { AutoPopDelay = 10000, InitialDelay = 250, ReshowDelay = 100 };
    private readonly Dictionary<string, InlineIndicator> _indicators = new(StringComparer.OrdinalIgnoreCase);
    private readonly Label _terrainInfo;
    private readonly Label _terrainStar;
    private bool _pending;
    private bool _disposed;

    public LiveMunicipalityOverlay(Form form)
    {
        _form = form;
        _study = GetFieldObject("_study");
        _city = GetField<ComboBox>("_city");
        _zone = GetField<ComboBox>("_zone");
        _profile = GetField<ComboBox>("_profile");
        _position = GetField<ComboBox>("_position");
        _floors = GetField<NumericUpDown>("_floors");
        _built = GetField<TextBox>("_built");
        _computable = GetField<TextBox>("_computable");
        _upper = GetField<TextBox>("_upper");
        _potential = GetField<TextBox>("_potential");
        _authorizedCA = GetField<TextBox>("_authorizedCA");
        _authorizedFloors = GetField<TextBox>("_authorizedFloors");
        _projection = GetField<TextBox>("_projection");
        _impermeable = GetField<TextBox>("_impermeable");
        _permeable = GetField<TextBox>("_permeable");
        _height = GetField<TextBox>("_height");
        _latOpenings = GetField<CheckBox>("_latOpenings");
        _rearOpenings = GetField<CheckBox>("_rearOpenings");
        _ruleSummary = GetField<Label>("_ruleSummary");

        AddIndicator("floors", _floors);
        AddIndicator("built", _built);
        AddIndicator("computable", _computable);
        AddIndicator("upper", _upper);
        AddIndicator("authorizedCA", _authorizedCA);
        AddIndicator("authorizedFloors", _authorizedFloors);
        AddIndicator("projection", _projection);
        AddIndicator("impermeable", _impermeable);
        AddIndicator("permeable", _permeable);
        AddIndicator("height", _height);

        Label? projectHeader = _form.Controls.OfType<Label>().FirstOrDefault(l => string.Equals(l.Text?.Trim(), "DADOS DO PROJETO", StringComparison.OrdinalIgnoreCase));
        int headerTop = projectHeader?.Top ?? (_floors?.Top - 28 ?? 215);
        _terrainInfo = new Label
        {
            Left = 365,
            Top = headerTop,
            Width = 450,
            Height = 23,
            TextAlign = System.Drawing.ContentAlignment.MiddleRight,
            Font = new System.Drawing.Font("Segoe UI", 8.5f, System.Drawing.FontStyle.Bold),
            ForeColor = BrandNavy,
            BackColor = _form.BackColor
        };
        _terrainStar = new Label
        {
            Left = 820,
            Top = headerTop - 1,
            Width = 20,
            Height = 24,
            Text = "*",
            Font = new System.Drawing.Font("Segoe UI", 13f, System.Drawing.FontStyle.Bold),
            ForeColor = System.Drawing.Color.Red,
            Visible = false,
            TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
            BackColor = _form.BackColor
        };
        _form.Controls.Add(_terrainInfo);
        _form.Controls.Add(_terrainStar);
        _terrainInfo.BringToFront();
        _terrainStar.BringToFront();

        Wire(_city); Wire(_zone); Wire(_profile); Wire(_position); Wire(_floors);
        Wire(_built); Wire(_computable); Wire(_upper); Wire(_potential); Wire(_authorizedCA); Wire(_authorizedFloors);
        Wire(_projection); Wire(_impermeable); Wire(_permeable); Wire(_height); Wire(_latOpenings); Wire(_rearOpenings);

        _form.FormClosed += (_, _) => { _disposed = true; LiveContextStore.Current = null; };
        RequestUpdate();
    }

    public void RefreshFromTimer()
    {
        if (_disposed || _form.IsDisposed) return;
        RequestUpdate();
    }

    private void Wire(Control? control)
    {
        if (control == null) return;
        switch (control)
        {
            case TextBox t: t.TextChanged += (_, _) => RequestUpdate(); break;
            case ComboBox c: c.SelectedIndexChanged += (_, _) => RequestUpdate(); break;
            case NumericUpDown n: n.ValueChanged += (_, _) => RequestUpdate(); break;
            case CheckBox c: c.CheckedChanged += (_, _) => RequestUpdate(); break;
        }
    }

    private void RequestUpdate()
    {
        if (_pending || _disposed || _form.IsDisposed || !_form.IsHandleCreated) return;
        _pending = true;
        try
        {
            _form.BeginInvoke(new Action(() =>
            {
                _pending = false;
                if (!_disposed && !_form.IsDisposed) UpdateNow();
            }));
        }
        catch { _pending = false; }
    }

    private void AddIndicator(string key, Control? control)
    {
        if (control == null) return;
        int originalRight = control.Right;
        int infoLeft = Math.Min(control.Left + 350, originalRight - 210);
        int newWidth = Math.Max(180, infoLeft - control.Left - 8);
        control.Width = newWidth;

        var info = new Label
        {
            Left = infoLeft,
            Top = control.Top + 2,
            Width = 180,
            Height = 22,
            TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
            ForeColor = System.Drawing.Color.DimGray,
            BackColor = _form.BackColor,
            Font = new System.Drawing.Font("Segoe UI", 8.25f, System.Drawing.FontStyle.Regular)
        };
        var star = new Label
        {
            Left = Math.Min(info.Left + info.Width + 2, 820),
            Top = control.Top - 1,
            Width = 20,
            Height = 25,
            Text = "*",
            Font = new System.Drawing.Font("Segoe UI", 13f, System.Drawing.FontStyle.Bold),
            ForeColor = System.Drawing.Color.Red,
            Visible = false,
            TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
            BackColor = _form.BackColor
        };
        _form.Controls.Add(info);
        _form.Controls.Add(star);
        info.BringToFront();
        star.BringToFront();
        _indicators[key] = new InlineIndicator { Text = info, Star = star };
    }

    private void UpdateNow()
    {
        try
        {
            object? rule = CurrentRule();
            TerrainMetrics metrics = ReadTerrainMetrics();
            int floors = _floors == null ? 1 : Decimal.ToInt32(_floors.Value);

            if (rule == null || metrics.AreaSqM <= 0)
            {
                foreach (var i in _indicators.Values) SetIndicator(i, "Aguardando zoneamento", LiveState.Neutral, null);
                _terrainInfo.Text = metrics.AreaSqM > 0 ? $"Terreno detectado: {M2(metrics.AreaSqM)}" : "Terreno não identificado";
                _terrainStar.Visible = false;
                LiveContextStore.Current = null;
                return;
            }

            string city = Convert.ToString(_city?.SelectedItem) ?? PropString(rule, "City");
            string zoneCode = PropString(rule, "Code");
            string zoneName = PropString(rule, "Name");
            bool corner = (Convert.ToString(_position?.SelectedItem) ?? "").Contains("Esquina", StringComparison.OrdinalIgnoreCase);
            bool latOpen = _latOpenings?.Checked ?? true;
            bool rearOpen = _rearOpenings?.Checked ?? true;

            double? basicCa = PropDouble(rule, "BasicFloorAreaRatio");
            double? maxCa = PropDouble(rule, "MaxFloorAreaRatio");
            int? basicFloors = PropInt(rule, "BasicFloors");
            int? maxFloors = PropInt(rule, "MaxFloors");
            double? toGround = PropDouble(rule, "MaxOccupancyGroundPercent");
            double? toUpper = PropDouble(rule, "MaxOccupancyOtherPercent");
            double? minPerm = PropDouble(rule, "MinPermeabilityPercent");
            double? maxHeight = PropDouble(rule, "MaxHeightMeters");
            int upperStart = PropInt(rule, "UpperOccupancyStartFloor") ?? 2;
            int? upperKnownThrough = PropInt(rule, "UpperOccupancyKnownThroughFloor");
            string setbackMethod = PropString(rule, "SetbackMethod");
            int noOpeningMaxFloors = PropInt(rule, "NoOpeningExemptionMaxFloors") ?? 2;
            bool latExempt = PropBool(rule, "LateralNoOpeningExemptUpTo2");
            bool rearExempt = PropBool(rule, "RearNoOpeningExemptUpTo2");

            string potentialDoc = _potential?.Text.Trim() ?? "";
            double? authCa = ReadNumber(_authorizedCA?.Text);
            int? authFloors = ReadInteger(_authorizedFloors?.Text);
            bool validAuthorizedCa = !string.IsNullOrWhiteSpace(potentialDoc) && authCa.HasValue && maxCa.HasValue && authCa.Value <= maxCa.Value + 1e-9;
            bool validAuthorizedFloors = !string.IsNullOrWhiteSpace(potentialDoc) && authFloors.HasValue && maxFloors.HasValue && authFloors.Value <= maxFloors.Value;
            double? allowedCa = validAuthorizedCa ? authCa : basicCa ?? maxCa;
            int? allowedFloors = validAuthorizedFloors ? authFloors : basicFloors ?? maxFloors;

            double? maxProjection = toGround.HasValue ? metrics.AreaSqM * toGround.Value / 100.0 : null;
            double? maxComputable = allowedCa.HasValue ? metrics.AreaSqM * allowedCa.Value : null;
            double? minPermeable = minPerm.HasValue ? metrics.AreaSqM * minPerm.Value / 100.0 : null;
            double? maxImpermeable = minPermeable.HasValue ? Math.Max(0, metrics.AreaSqM - minPermeable.Value) : null;
            double? maxUpperProjection = toUpper.HasValue ? metrics.AreaSqM * toUpper.Value / 100.0 : null;

            double? frontRequired = EffectiveFront(rule, floors);
            double? lateralRequired = EffectiveSide(rule, floors, latOpen, true);
            double? rearRequired = EffectiveSide(rule, floors, rearOpen, false);

            var violations = new List<string>();

            SetFloorIndicator(allowedFloors, floors, violations);
            SetBuiltIndicator(maxComputable, violations);
            SetMaxAreaIndicator("computable", _computable, maxComputable, "Área computável", violations);
            SetUpperIndicator(floors, upperStart, upperKnownThrough, toUpper, maxUpperProjection, violations);
            SetAuthorizationIndicators(maxCa, maxFloors, potentialDoc, authCa, authFloors, violations);
            SetMaxAreaIndicator("projection", _projection, maxProjection, "Área de projeção", violations, toGround);
            SetImpermeableIndicator(maxImpermeable, minPerm, metrics.AreaSqM, violations);
            SetPermeableIndicator(minPermeable, minPerm, metrics.AreaSqM, violations);
            SetHeightIndicator(maxHeight, violations);

            CheckAreaConsistency(metrics.AreaSqM, violations);

            double? minLotArea = corner ? PropDouble(rule, "MinAreaCornerSqM") : PropDouble(rule, "MinAreaMiddleSqM");
            double? minFrontage = corner ? PropDouble(rule, "MinFrontageCornerMeters") : PropDouble(rule, "MinFrontageMiddleMeters");
            var terrainProblems = new List<string>();
            if (minLotArea.HasValue && metrics.AreaSqM + 0.01 < minLotArea.Value)
                terrainProblems.Add($"Área do lote abaixo do mínimo em {M2(minLotArea.Value - metrics.AreaSqM)}.");
            if (minFrontage.HasValue && metrics.FrontageMeters.HasValue && metrics.FrontageMeters.Value + 0.001 < minFrontage.Value)
                terrainProblems.Add($"Testada abaixo do mínimo em {M(minFrontage.Value - metrics.FrontageMeters.Value)}.");

            _terrainInfo.Text = $"Terreno: {M2(metrics.AreaSqM)}" + (metrics.FrontageMeters.HasValue ? $"   |   Testada: {M(metrics.FrontageMeters.Value)}" : "   |   Testada: REVISAR");
            _terrainInfo.ForeColor = terrainProblems.Count > 0 ? System.Drawing.Color.DarkRed : BrandNavy;
            _terrainStar.Visible = terrainProblems.Count > 0;
            _toolTip.SetToolTip(_terrainStar, string.Join("\r\n", terrainProblems));
            violations.AddRange(terrainProblems);

            CheckSetback("Recuo frontal", metrics.FrontSetbackMeters, frontRequired, violations);
            CheckSetback("Recuo lateral", metrics.LateralSetbackMeters, lateralRequired, violations);
            CheckSetback("Recuo de fundos", metrics.RearSetbackMeters, rearRequired, violations);

            double? projection = ReadNumber(_projection?.Text);
            double? computable = ReadNumber(_computable?.Text);
            double? permeable = EffectivePermeable(metrics.AreaSqM);
            string liveTo = projection.HasValue && metrics.AreaSqM > 0 ? Percent(projection.Value / metrics.AreaSqM * 100) : "-";
            string liveCa = computable.HasValue && metrics.AreaSqM > 0 ? (computable.Value / metrics.AreaSqM).ToString("N2", PtBr) : "-";
            string liveTp = permeable.HasValue && metrics.AreaSqM > 0 ? Percent(permeable.Value / metrics.AreaSqM * 100) : "-";

            string setbacks = $"Frente {ShowCurrentMin(metrics.FrontSetbackMeters, frontRequired)} | Lateral {ShowCurrentMin(metrics.LateralSetbackMeters, lateralRequired)} | Fundos {ShowCurrentMin(metrics.RearSetbackMeters, rearRequired)}";
            bool ruleNeedsReview = PropBool(rule, "RequiresManualReview");
            if (ruleNeedsReview)
            {
                foreach (var indicator in _indicators.Values)
                    if (!indicator.Star.Visible && indicator.Text.ForeColor == System.Drawing.Color.DarkGreen) indicator.Text.ForeColor = System.Drawing.Color.DarkOrange;
            }
            string legalStatus = PropString(rule, "VerificationStatus");
            string legalRef = PropString(rule, "LegalReference");
            string overall = violations.Count == 0
                ? (ruleNeedsReview ? "Sem estouro numérico nos campos preenchidos, mas o enquadramento exige REVISÃO." : "Sem irregularidade automática nos dados preenchidos.")
                : $"{violations.Count} item(ns) com alerta automático. Veja os * vermelhos.";

            if (_ruleSummary != null)
            {
                _ruleSummary.Text = $"{zoneCode} — {zoneName}\r\n" +
                    $"Limites: TO {FmtPercent(toGround)} = {FmtArea(maxProjection)} | CA adotado {Fmt(allowedCa)} = {FmtArea(maxComputable)} | TP mín. {FmtPercent(minPerm)} = {FmtArea(minPermeable)} | Pav. máx. {FmtInt(allowedFloors)} | Altura máx. {FmtMeters(maxHeight)}\r\n" +
                    $"Recuos exigidos: {FmtMeters(frontRequired)} frente | {FmtMeters(lateralRequired)} lateral | {FmtMeters(rearRequired)} fundos\r\n" +
                    $"Projeto agora: TO {liveTo} | CA {liveCa} | TP {liveTp} | {setbacks}\r\n" +
                    $"{overall}  {legalStatus} | {legalRef}";
                _ruleSummary.ForeColor = violations.Count > 0 ? System.Drawing.Color.DarkRed : ruleNeedsReview ? System.Drawing.Color.DarkOrange : System.Drawing.Color.FromArgb(45, 45, 45);
                _ruleSummary.BackColor = System.Drawing.Color.FromArgb(248, 249, 251);
            }

            LiveContextStore.Current = new LiveContextSnapshot
            {
                TerrainAreaSqM = metrics.AreaSqM,
                ProjectFloors = floors,
                GroundOccupancyPercent = toGround,
                UpperOccupancyPercent = toUpper,
                UpperOccupancyStartFloor = upperStart,
                UpperOccupancyKnownThroughFloor = upperKnownThrough,
                FrontSetbackMeters = PropDouble(rule, "FrontSetbackMeters"),
                LateralSetbackUpTo2Meters = PropDouble(rule, "LateralSetbackUpTo2Meters"),
                LateralSetbackAbove2Meters = PropDouble(rule, "LateralSetbackAbove2Meters"),
                RearSetbackUpTo2Meters = PropDouble(rule, "RearSetbackUpTo2Meters"),
                RearSetbackAbove2Meters = PropDouble(rule, "RearSetbackAbove2Meters"),
                LateralNoOpeningExempt = latExempt,
                RearNoOpeningExempt = rearExempt,
                NoOpeningExemptionMaxFloors = noOpeningMaxFloors,
                HasLateralOpenings = latOpen,
                HasRearOpenings = rearOpen,
                SetbackMethod = setbackMethod
            };
        }
        catch
        {
            // Enquanto o usuário digita, valores podem ficar temporariamente incompletos.
            // O complemento não deve abrir mensagens nem bloquear o formulário.
        }
    }

    private void SetFloorIndicator(int? allowed, int value, List<string> violations)
    {
        var i = _indicators.GetValueOrDefault("floors"); if (i == null) return;
        if (!allowed.HasValue) { SetIndicator(i, "Máx.: REVISAR", LiveState.Warning, null); return; }
        bool bad = value > allowed.Value;
        string tip = bad ? $"Excede o máximo em {value - allowed.Value} pavimento(s)." : $"Máximo permitido: {allowed.Value} pavimento(s).";
        SetIndicator(i, $"Máx.: {allowed.Value}", bad ? LiveState.Bad : LiveState.Good, tip);
        if (bad) violations.Add("Número de pavimentos acima do máximo.");
    }

    private void SetBuiltIndicator(double? maxComputable, List<string> violations)
    {
        var i = _indicators.GetValueOrDefault("built"); if (i == null) return;
        double? built = ReadNumber(_built?.Text);
        double? computable = ReadNumber(_computable?.Text);
        bool invalid = InvalidNumber(_built);
        bool bad = invalid || (built.HasValue && computable.HasValue && computable.Value > built.Value + 0.01);
        string text = maxComputable.HasValue ? $"Comp. máx.: {ShortArea(maxComputable.Value)}" : "Comp. máx.: REVISAR";
        string? tip = invalid ? "Informe uma área construída numérica não negativa." : bad ? $"A área computável excede a área construída em {M2(computable!.Value - built!.Value)}." : "A área construída total pode incluir áreas não computáveis. O limite legal automático é aplicado à área computável.";
        SetIndicator(i, text, bad ? LiveState.Bad : LiveState.Neutral, tip);
        if (bad) violations.Add(invalid ? "Área construída com valor inválido." : "Área computável maior que a área construída.");
    }

    private void SetMaxAreaIndicator(string key, TextBox? box, double? limit, string fieldName, List<string> violations, double? percent = null)
    {
        var i = _indicators.GetValueOrDefault(key); if (i == null) return;
        string text = limit.HasValue ? $"Máx.: {ShortArea(limit.Value)}" + (percent.HasValue ? $" ({percent.Value:0.##}%)" : "") : "Máx.: REVISAR";
        double? value = ReadNumber(box?.Text);
        if (InvalidNumber(box)) { SetIndicator(i, text, LiveState.Bad, $"{fieldName}: informe um valor numérico não negativo."); violations.Add($"{fieldName} com valor inválido."); return; }
        if (!limit.HasValue) { SetIndicator(i, text, LiveState.Warning, null); return; }
        if (!value.HasValue) { SetIndicator(i, text, LiveState.Neutral, $"Limite calculado: {M2(limit.Value)}."); return; }
        bool bad = value.Value > limit.Value + 0.01;
        string tip = bad ? $"{fieldName} excede o máximo permitido em {M2(value.Value - limit.Value)}." : $"Restante até o limite: {M2(Math.Max(0, limit.Value - value.Value))}.";
        SetIndicator(i, text, bad ? LiveState.Bad : LiveState.Good, tip);
        if (bad) violations.Add($"{fieldName} acima do máximo.");
    }

    private void SetUpperIndicator(int floors, int start, int? knownThrough, double? percent, double? maxArea, List<string> violations)
    {
        var i = _indicators.GetValueOrDefault("upper"); if (i == null) return;
        if (floors < start) { SetIndicator(i, $"Usado a partir do P{start}", LiveState.Neutral, null); return; }
        if (knownThrough.HasValue && floors > knownThrough.Value)
        {
            SetIndicator(i, "Limite: REVISAR", LiveState.Warning, $"O catálogo automático está conferido somente até o pavimento {knownThrough.Value} para esta taxa.");
            return;
        }
        SetMaxAreaIndicator("upper", _upper, maxArea, "Projeção dos pavimentos superiores", violations, percent);
    }

    private void SetAuthorizationIndicators(double? maxCa, int? maxFloors, string document, double? authCa, int? authFloors, List<string> violations)
    {
        var caIndicator = _indicators.GetValueOrDefault("authorizedCA");
        if (caIndicator != null)
        {
            bool hasText = !string.IsNullOrWhiteSpace(_authorizedCA?.Text);
            bool bad = hasText && (!authCa.HasValue || string.IsNullOrWhiteSpace(document) || !maxCa.HasValue || authCa.Value > maxCa.Value + 1e-9);
            string text = maxCa.HasValue ? $"Teto cadastrado: {maxCa.Value:0.##}" : "Teto: REVISAR";
            string? tip = bad ? "CA autorizado exige documento de potencial adicional, valor numérico válido e não pode superar o CA máximo cadastrado." : "Preencha somente quando houver documento válido de potencial adicional.";
            SetIndicator(caIndicator, text, bad ? LiveState.Bad : LiveState.Neutral, tip);
            if (bad) violations.Add("CA autorizado inválido ou sem documento.");
        }
        var floorIndicator = _indicators.GetValueOrDefault("authorizedFloors");
        if (floorIndicator != null)
        {
            bool hasText = !string.IsNullOrWhiteSpace(_authorizedFloors?.Text);
            bool bad = hasText && (!authFloors.HasValue || string.IsNullOrWhiteSpace(document) || !maxFloors.HasValue || authFloors.Value > maxFloors.Value);
            string text = maxFloors.HasValue ? $"Teto cadastrado: {maxFloors.Value}" : "Teto: REVISAR";
            string? tip = bad ? "Pavimentos autorizados exigem documento de potencial adicional, número inteiro positivo e não podem superar o máximo cadastrado." : "Preencha somente quando o documento autorizar quantidade específica de pavimentos.";
            SetIndicator(floorIndicator, text, bad ? LiveState.Bad : LiveState.Neutral, tip);
            if (bad) violations.Add("Pavimentos autorizados inválidos ou sem documento.");
        }
    }

    private void SetImpermeableIndicator(double? maxImpermeable, double? minPermPercent, double terrainArea, List<string> violations)
    {
        var i = _indicators.GetValueOrDefault("impermeable"); if (i == null) return;
        string text = maxImpermeable.HasValue ? $"Máx.: {ShortArea(maxImpermeable.Value)}" : "Máx.: REVISAR";
        double? value = ReadNumber(_impermeable?.Text);
        if (InvalidNumber(_impermeable)) { SetIndicator(i, text, LiveState.Bad, "Área impermeabilizada: informe um valor numérico não negativo."); violations.Add("Área impermeabilizada com valor inválido."); return; }
        if (!maxImpermeable.HasValue) { SetIndicator(i, text, LiveState.Warning, null); return; }
        if (!value.HasValue) { SetIndicator(i, text, LiveState.Neutral, $"Derivado da permeabilidade mínima de {FmtPercent(minPermPercent)}."); return; }
        bool bad = value.Value > maxImpermeable.Value + 0.01 || value.Value > terrainArea + 0.01;
        string tip = bad ? $"Área impermeabilizada excede o máximo derivado em {M2(Math.Max(0, value.Value - maxImpermeable.Value))}." : $"Margem até o máximo derivado: {M2(Math.Max(0, maxImpermeable.Value - value.Value))}.";
        SetIndicator(i, text, bad ? LiveState.Bad : LiveState.Good, tip);
        if (bad) violations.Add("Área impermeabilizada acima do limite derivado.");
    }

    private void SetPermeableIndicator(double? minPermeable, double? minPermPercent, double terrainArea, List<string> violations)
    {
        var i = _indicators.GetValueOrDefault("permeable"); if (i == null) return;
        string text = minPermeable.HasValue ? $"Mín.: {ShortArea(minPermeable.Value)} ({minPermPercent:0.##}%)" : "Mín.: REVISAR";
        double? value = EffectivePermeable(terrainArea);
        bool explicitPermeable = ReadNumber(_permeable?.Text).HasValue;
        if (InvalidNumber(_permeable)) { SetIndicator(i, text, LiveState.Bad, "Área permeável: informe um valor numérico não negativo."); violations.Add("Área permeável com valor inválido."); return; }
        if (!minPermeable.HasValue) { SetIndicator(i, text, LiveState.Warning, null); return; }
        if (!value.HasValue) { SetIndicator(i, text, LiveState.Neutral, $"Mínimo calculado: {M2(minPermeable.Value)}."); return; }
        bool bad = value.Value + 0.01 < minPermeable.Value;
        string source = explicitPermeable ? "informada" : "derivada da área impermeabilizada";
        string tip = bad ? $"Área permeável {source} está abaixo do mínimo em {M2(minPermeable.Value - value.Value)}." : $"Área permeável {source}. Margem acima do mínimo: {M2(Math.Max(0, value.Value - minPermeable.Value))}.";
        SetIndicator(i, text, bad ? LiveState.Bad : LiveState.Good, tip);
        if (bad) violations.Add("Área permeável abaixo do mínimo.");
    }

    private void SetHeightIndicator(double? maxHeight, List<string> violations)
    {
        var i = _indicators.GetValueOrDefault("height"); if (i == null) return;
        string text = maxHeight.HasValue ? $"Máx.: {M(maxHeight.Value)}" : "Máx.: REVISAR";
        double? value = ReadNumber(_height?.Text);
        if (InvalidNumber(_height)) { SetIndicator(i, text, LiveState.Bad, "Altura: informe um valor numérico não negativo."); violations.Add("Altura com valor inválido."); return; }
        if (!maxHeight.HasValue) { SetIndicator(i, text, LiveState.Warning, null); return; }
        if (!value.HasValue || value.Value <= 0) { SetIndicator(i, text, LiveState.Neutral, $"Altura máxima cadastrada: {M(maxHeight.Value)}."); return; }
        bool bad = value.Value > maxHeight.Value + 0.001;
        string tip = bad ? $"Altura excede o máximo em {M(value.Value - maxHeight.Value)}." : $"Margem até a altura máxima: {M(Math.Max(0, maxHeight.Value - value.Value))}.";
        SetIndicator(i, text, bad ? LiveState.Bad : LiveState.Good, tip);
        if (bad) violations.Add("Altura acima do máximo.");
    }

    private void CheckAreaConsistency(double terrainArea, List<string> violations)
    {
        double? projection = ReadNumber(_projection?.Text);
        double? permeable = ReadNumber(_permeable?.Text);
        double? impermeable = ReadNumber(_impermeable?.Text);
        if (projection.HasValue && projection.Value > terrainArea + 0.01)
        {
            MarkBad("projection", $"A projeção não pode ser maior que a área do terreno ({M2(terrainArea)}).");
            violations.Add("Projeção maior que o terreno.");
        }
        if (permeable.HasValue && permeable.Value > terrainArea + 0.01)
        {
            MarkBad("permeable", $"A área permeável não pode ser maior que a área do terreno ({M2(terrainArea)}).");
            violations.Add("Área permeável maior que o terreno.");
        }
        if (impermeable.HasValue && impermeable.Value > terrainArea + 0.01)
        {
            MarkBad("impermeable", $"A área impermeabilizada não pode ser maior que a área do terreno ({M2(terrainArea)}).");
            violations.Add("Área impermeabilizada maior que o terreno.");
        }
        if (permeable.HasValue && impermeable.HasValue && Math.Abs(permeable.Value + impermeable.Value - terrainArea) > 0.01)
        {
            string tip = $"Permeável + impermeabilizada deve conferir com a área do terreno. Diferença: {M2(Math.Abs(permeable.Value + impermeable.Value - terrainArea))}.";
            MarkBad("permeable", tip); MarkBad("impermeable", tip);
            violations.Add("Soma permeável + impermeabilizada não confere com o terreno.");
        }
        if (projection.HasValue && permeable.HasValue && projection.Value + permeable.Value > terrainArea + 0.01)
        {
            string tip = $"Projeção + área permeável excede a área do terreno em {M2(projection.Value + permeable.Value - terrainArea)}.";
            MarkBad("projection", tip); MarkBad("permeable", tip);
            violations.Add("Projeção + permeável excede o terreno.");
        }
    }

    private void CheckSetback(string name, double? current, double? required, List<string> violations)
    {
        if (!current.HasValue || !required.HasValue) return;
        if (current.Value + 0.001 < required.Value)
            violations.Add($"{name} abaixo do mínimo em {M(required.Value - current.Value)}.");
    }

    private void MarkBad(string key, string tooltip)
    {
        if (!_indicators.TryGetValue(key, out var i)) return;
        i.Text.ForeColor = System.Drawing.Color.DarkRed;
        i.Star.Visible = true;
        _toolTip.SetToolTip(i.Star, tooltip);
        _toolTip.SetToolTip(i.Text, tooltip);
    }

    private void SetIndicator(InlineIndicator indicator, string text, LiveState state, string? tooltip)
    {
        indicator.Text.Text = text;
        indicator.Text.ForeColor = state switch
        {
            LiveState.Good => System.Drawing.Color.DarkGreen,
            LiveState.Warning => System.Drawing.Color.DarkOrange,
            LiveState.Bad => System.Drawing.Color.DarkRed,
            _ => System.Drawing.Color.DimGray
        };
        indicator.Star.Visible = state == LiveState.Bad;
        string tt = tooltip ?? string.Empty;
        _toolTip.SetToolTip(indicator.Star, tt);
        _toolTip.SetToolTip(indicator.Text, tt);
    }

    private object? CurrentRule()
    {
        object? rules = GetFieldObject("_rules");
        if (_zone == null || _zone.SelectedIndex < 0 || rules is not IList list || _zone.SelectedIndex >= list.Count) return null;
        object? baseRule = list[_zone.SelectedIndex];
        if (baseRule == null) return null;
        object? selectedProfile = _profile?.SelectedItem;
        string profileId = selectedProfile == null ? "" : PropString(selectedProfile, "Id");
        object? profileRule = selectedProfile == null || string.IsNullOrWhiteSpace(profileId) ? null : PropObject(selectedProfile, "Rule");
        return profileRule ?? baseRule;
    }

    private TerrainMetrics ReadTerrainMetrics()
    {
        if (_study == null) return new TerrainMetrics();
        var points = ReadPoints(PropObject(_study, "BasePolygonFeet"));
        if (points.Count < 3) return new TerrainMetrics();
        double twice = 0;
        for (int i = 0; i < points.Count; i++)
        {
            var a = points[i]; var b = points[(i + 1) % points.Count];
            twice += a.X * b.Y - b.X * a.Y;
        }
        double area = Math.Abs(twice) * 0.3048 * 0.3048 / 2.0;
        var sideObjects = AsObjects(PropObject(_study, "Sides")).ToList();
        double? frontage = null, frontSet = null, lateralSet = null, rearSet = null;
        for (int i = 0; i < sideObjects.Count && i < points.Count; i++)
        {
            object side = sideObjects[i];
            string name = Normalize(PropString(side, "Name"));
            double? setback = PropDouble(side, "SetbackMeters");
            if (name.Contains("frente"))
            {
                var a = points[i]; var b = points[(i + 1) % points.Count];
                double length = Math.Sqrt(Math.Pow(b.X - a.X, 2) + Math.Pow(b.Y - a.Y, 2)) * 0.3048;
                frontage = !frontage.HasValue ? length : Math.Min(frontage.Value, length);
                if (setback.HasValue) frontSet = !frontSet.HasValue ? setback : Math.Min(frontSet.Value, setback.Value);
            }
            else if (name.Contains("lateral") && setback.HasValue) lateralSet = !lateralSet.HasValue ? setback : Math.Min(lateralSet.Value, setback.Value);
            else if ((name.Contains("fundo") || name.Contains("fundos")) && setback.HasValue) rearSet = !rearSet.HasValue ? setback : Math.Min(rearSet.Value, setback.Value);
        }
        return new TerrainMetrics { AreaSqM = area, FrontageMeters = frontage, FrontSetbackMeters = frontSet, LateralSetbackMeters = lateralSet, RearSetbackMeters = rearSet };
    }

    private double? EffectivePermeable(double terrainArea)
    {
        double? p = ReadNumber(_permeable?.Text);
        if (p.HasValue) return p;
        double? i = ReadNumber(_impermeable?.Text);
        return i.HasValue ? Math.Max(0, terrainArea - i.Value) : null;
    }

    private static double? EffectiveFront(object rule, int floors)
    {
        if (PropString(rule, "SetbackMethod") == "IratiZC1") return floors <= 4 ? 0 : 4;
        return PropDouble(rule, "FrontSetbackMeters");
    }

    private static double? EffectiveSide(object rule, int floors, bool hasOpenings, bool lateral)
    {
        string method = PropString(rule, "SetbackMethod");
        if (method == "IratiZC1" && floors > 2) return Zc1Setback(floors);
        int exemptMax = PropInt(rule, "NoOpeningExemptionMaxFloors") ?? 2;
        bool exempt = PropBool(rule, lateral ? "LateralNoOpeningExemptUpTo2" : "RearNoOpeningExemptUpTo2");
        if (!hasOpenings && floors <= exemptMax && exempt) return 0;
        return floors <= 2
            ? PropDouble(rule, lateral ? "LateralSetbackUpTo2Meters" : "RearSetbackUpTo2Meters")
            : PropDouble(rule, lateral ? "LateralSetbackAbove2Meters" : "RearSetbackAbove2Meters");
    }

    private static double? Zc1Setback(int n) => n < 3 || n > 30 ? null : (n - 4) * 0.2 + (n <= 6 ? 2 : n <= 12 ? 1.75 : 1.5);

    private T? GetField<T>(string name) where T : class => GetFieldObject(name) as T;
    private object? GetFieldObject(string name) => _form.GetType().GetField(name, PrivateInstance)?.GetValue(_form);

    private static object? PropObject(object? obj, string name) => obj?.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public)?.GetValue(obj);
    private static string PropString(object? obj, string name) => Convert.ToString(PropObject(obj, name), CultureInfo.InvariantCulture) ?? "";
    private static double? PropDouble(object? obj, string name)
    {
        object? v = PropObject(obj, name); if (v == null) return null;
        try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); } catch { return null; }
    }
    private static int? PropInt(object? obj, string name)
    {
        object? v = PropObject(obj, name); if (v == null) return null;
        try { return Convert.ToInt32(v, CultureInfo.InvariantCulture); } catch { return null; }
    }
    private static bool PropBool(object? obj, string name)
    {
        object? v = PropObject(obj, name); if (v == null) return false;
        try { return Convert.ToBoolean(v, CultureInfo.InvariantCulture); } catch { return false; }
    }
    private static IEnumerable<object> AsObjects(object? value)
    {
        if (value is not IEnumerable e) yield break;
        foreach (object? item in e) if (item != null) yield return item;
    }
    private static List<(double X, double Y)> ReadPoints(object? value)
    {
        var result = new List<(double X, double Y)>();
        foreach (object p in AsObjects(value))
        {
            double? x = PropDouble(p, "X"), y = PropDouble(p, "Y");
            if (x.HasValue && y.HasValue) result.Add((x.Value, y.Value));
        }
        return result;
    }

    private static bool InvalidNumber(TextBox? box) => box != null && !string.IsNullOrWhiteSpace(box.Text) && !ReadNumber(box.Text).HasValue;

    private static double? ReadNumber(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        string s = text.Trim().Replace(" ", "");
        if (double.TryParse(s, NumberStyles.Float, PtBr, out double pt) && double.IsFinite(pt) && pt >= 0) return pt;
        if (double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double inv) && double.IsFinite(inv) && inv >= 0) return inv;
        return null;
    }
    private static int? ReadInteger(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        return int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value > 0 ? value : null;
    }

    private static string Normalize(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        string d = s.Normalize(NormalizationForm.FormD);
        var b = new StringBuilder(d.Length);
        foreach (char c in d)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(char.ToLowerInvariant(c));
        return b.ToString().Normalize(NormalizationForm.FormC);
    }

    private static string M2(double v) => v.ToString("N2", PtBr) + " m²";
    private static string M(double v) => v.ToString("N2", PtBr) + " m";
    private static string Percent(double v) => v.ToString("N2", PtBr) + "%";
    private static string ShortArea(double v) => v.ToString("N2", PtBr) + " m²";
    private static string Fmt(double? v) => v.HasValue ? v.Value.ToString("N2", PtBr) : "REVISAR";
    private static string FmtInt(int? v) => v?.ToString(PtBr) ?? "REVISAR";
    private static string FmtArea(double? v) => v.HasValue ? M2(v.Value) : "REVISAR";
    private static string FmtMeters(double? v) => v.HasValue ? M(v.Value) : "REVISAR";
    private static string FmtPercent(double? v) => v.HasValue ? v.Value.ToString("0.##", PtBr) + "%" : "REVISAR";
    private static string ShowCurrentMin(double? current, double? minimum) => current.HasValue ? $"{M(current.Value)} / mín. {FmtMeters(minimum)}" : $"não identificado / mín. {FmtMeters(minimum)}";
}

internal sealed class TerrainMetrics
{
    public double AreaSqM { get; init; }
    public double? FrontageMeters { get; init; }
    public double? FrontSetbackMeters { get; init; }
    public double? LateralSetbackMeters { get; init; }
    public double? RearSetbackMeters { get; init; }
}

internal sealed class LiveFloorOverlay
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private readonly Form _form;
    private readonly DataGridView? _grid;
    private int _statusColumn = -1;
    private bool _refreshing;

    public LiveFloorOverlay(Form form)
    {
        _form = form;
        _grid = FindGrid(form);
        if (_grid == null) return;
        var col = new DataGridViewTextBoxColumn
        {
            Name = "STRUTURA_LiveCompliance",
            HeaderText = "Conferência ao vivo",
            ReadOnly = true,
            FillWeight = 160,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        _statusColumn = _grid.Columns.Add(col);
        _grid.CellValueChanged += (_, _) => Refresh();
        _grid.RowsAdded += (_, _) => Refresh();
        _grid.RowsRemoved += (_, _) => Refresh();
        _grid.CurrentCellDirtyStateChanged += (_, _) => { if (_grid.IsCurrentCellDirty) _grid.CommitEdit(DataGridViewDataErrorContexts.Commit); };
        Refresh();
    }

    public void RefreshFromTimer() => Refresh();

    private void Refresh()
    {
        if (_refreshing || _grid == null || _grid.IsDisposed || _statusColumn < 0 || _statusColumn >= _grid.Columns.Count) return;
        var ctx = LiveContextStore.Current;
        if (ctx == null || ctx.TerrainAreaSqM <= 0) return;
        _refreshing = true;
        try
        {
            foreach (DataGridViewRow row in _grid.Rows)
            {
                if (row.IsNewRow || row.Cells.Count <= _statusColumn) continue;
                var issues = new List<string>();
                if (!TryInt(row.Cells[0].Value, out int n)) { Set(row, "* Número inválido", true, "Informe o número do pavimento."); continue; }
                double? projection = Number(row.Cells[4].Value);
                double? front = Number(row.Cells[5].Value);
                double? lateral = Number(row.Cells[6].Value);
                double? rear = Number(row.Cells[7].Value);

                if (n < 1)
                {
                    Set(row, "REVISAR subsolo", false, "Critérios de subsolo dependem da legislação e do enquadramento.");
                    continue;
                }

                double? to = n < ctx.UpperOccupancyStartFloor ? ctx.GroundOccupancyPercent : ctx.UpperOccupancyPercent;
                if (ctx.UpperOccupancyKnownThroughFloor.HasValue && n > ctx.UpperOccupancyKnownThroughFloor.Value) to = null;
                if (to.HasValue && projection.HasValue)
                {
                    double maxProj = ctx.TerrainAreaSqM * to.Value / 100.0;
                    if (projection.Value > maxProj + 0.01) issues.Add($"projeção +{projection.Value - maxProj:N2} m²");
                }

                double? reqFront = ctx.SetbackMethod == "IratiZC1" ? (n <= 4 ? 0 : 4) : ctx.FrontSetbackMeters;
                double? reqLat = EffectiveSide(ctx, n, true);
                double? reqRear = EffectiveSide(ctx, n, false);
                if (front.HasValue && reqFront.HasValue && front.Value + 0.001 < reqFront.Value) issues.Add($"frente -{reqFront.Value - front.Value:N2} m");
                if (lateral.HasValue && reqLat.HasValue && lateral.Value + 0.001 < reqLat.Value) issues.Add($"lateral -{reqLat.Value - lateral.Value:N2} m");
                if (rear.HasValue && reqRear.HasValue && rear.Value + 0.001 < reqRear.Value) issues.Add($"fundos -{reqRear.Value - rear.Value:N2} m");

                bool pending = !projection.HasValue || !front.HasValue || !lateral.HasValue || !rear.HasValue || !to.HasValue || !reqFront.HasValue || !reqLat.HasValue || !reqRear.HasValue;
                if (issues.Count > 0) Set(row, "* " + string.Join("; ", issues), true, "Fora dos limites automáticos: " + string.Join("; ", issues));
                else if (pending) Set(row, "PENDENTE / REVISAR", false, "Há dado vazio ou parâmetro sem validação automática.");
                else Set(row, "ATENDE", false, "Os parâmetros automáticos preenchidos atendem aos limites cadastrados.", true);
            }
        }
        catch { }
        finally { _refreshing = false; }
    }

    private static double? EffectiveSide(LiveContextSnapshot c, int floor, bool lateral)
    {
        if (c.SetbackMethod == "IratiZC1" && floor > 2) return Zc1Setback(floor);
        bool openings = lateral ? c.HasLateralOpenings : c.HasRearOpenings;
        bool exempt = lateral ? c.LateralNoOpeningExempt : c.RearNoOpeningExempt;
        if (!openings && floor <= c.NoOpeningExemptionMaxFloors && exempt) return 0;
        return floor <= 2
            ? (lateral ? c.LateralSetbackUpTo2Meters : c.RearSetbackUpTo2Meters)
            : (lateral ? c.LateralSetbackAbove2Meters : c.RearSetbackAbove2Meters);
    }
    private static double? Zc1Setback(int n) => n < 3 || n > 30 ? null : (n - 4) * 0.2 + (n <= 6 ? 2 : n <= 12 ? 1.75 : 1.5);

    private void Set(DataGridViewRow row, string text, bool bad, string tooltip, bool good = false)
    {
        var cell = row.Cells[_statusColumn];
        cell.Value = text;
        cell.ToolTipText = tooltip;
        cell.Style.ForeColor = bad ? System.Drawing.Color.DarkRed : good ? System.Drawing.Color.DarkGreen : System.Drawing.Color.DarkOrange;
        cell.Style.Font = new System.Drawing.Font(_grid!.Font, bad ? System.Drawing.FontStyle.Bold : System.Drawing.FontStyle.Regular);
    }

    private static DataGridView? FindGrid(Control root)
    {
        foreach (Control c in root.Controls)
        {
            if (c is DataGridView g) return g;
            var nested = FindGrid(c); if (nested != null) return nested;
        }
        return null;
    }
    private static bool TryInt(object? value, out int n) => int.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
    private static double? Number(object? value)
    {
        string s = Convert.ToString(value)?.Trim() ?? ""; if (s == "") return null;
        if (double.TryParse(s, NumberStyles.Float, PtBr, out double pt) && double.IsFinite(pt) && pt >= 0) return pt;
        if (double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double inv) && double.IsFinite(inv) && inv >= 0) return inv;
        return null;
    }
}
