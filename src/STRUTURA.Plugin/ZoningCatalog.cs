using System.Text.Json;
namespace StruturaTerreno;

internal static partial class ZoningCatalog
{
    public const int Revision = 20261001;
    private static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "STRUTURA", "RevitTerreno2027");
    public static readonly string[] SupportedCities = { "Irati - PR", "Guarapuava - PR", "Rio Azul - PR", "Prudentópolis - PR", "Ponta Grossa - PR", "Imbituva - PR", "Rebouças - PR" };
    public static string NormalizeCity(string? city)
    {
        if (string.IsNullOrWhiteSpace(city)) return "Irati - PR"; // estudos anteriores ao campo cidade
        return SupportedCities.FirstOrDefault(c => c.Equals(city.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Município não cadastrado: '{city}'. Selecione a cidade correta.");
    }
    private static string FileFor(string city) => Path.Combine(Folder, $"Zoneamentos_{string.Concat(city.Select(c => char.IsLetterOrDigit(c) ? c : '_'))}.json");
    public static List<ZoneRule> Load(string? city = null) => LoadFile(FileFor(NormalizeCity(city)), NormalizeCity(city));
    public static void Save(string? city, List<ZoneRule> rules) => SaveFile(FileFor(NormalizeCity(city)), NormalizeCity(city), rules);
    public static void ResetDefaults(string? city) => Save(city, CreateDefaults(NormalizeCity(city)));
    public static ZoneRule Clone(ZoneRule rule) => JsonSerializer.Deserialize<ZoneRule>(JsonSerializer.Serialize(rule))!;
    [System.Reflection.Obfuscation(Exclude = true, ApplyToMembers = true)]
    internal sealed class CatalogDocument
    {
        public int Revision { get; set; }
        public string City { get; set; } = "";
        public List<ZoneRule> Rules { get; set; } = new();
    }
    internal static List<ZoneRule> LoadFile(string path, string city)
    {
        var defaults = CreateDefaults(city);
        if (!File.Exists(path)) return defaults;
        try
        {
            string json = File.ReadAllText(path);
            using var document = JsonDocument.Parse(json);
            bool legacy = document.RootElement.ValueKind == JsonValueKind.Array;
            var saved = legacy ? new CatalogDocument { City = city, Rules = JsonSerializer.Deserialize<List<ZoneRule>>(json)! }
                : JsonSerializer.Deserialize<CatalogDocument>(json)!;
            if (saved == null || saved.City != city || saved.Revision > Revision) throw new InvalidDataException("Cidade ou versão do catálogo incompatível.");
            Validate(saved.Rules);
            var oldDefaults = legacy ? LegacyZoningDefaults.CreateDefaults(city) : new List<ZoneRule>();
            var result = defaults.Select(Clone).ToList();
            foreach (var item in saved.Rules)
            {
                var prior = oldDefaults.FirstOrDefault(r => r.Code == item.Code);
                bool customized = legacy ? prior == null || JsonSerializer.Serialize(prior) != JsonSerializer.Serialize(item) : item.IsUserOverride;
                if (!customized) continue;
                item.City = city; item.IsUserOverride = true; item.RequiresManualReview = true;
                item.VerificationStatus = "Configuração local — conferir fonte e vigência";
                int index = result.FindIndex(r => r.Code == item.Code);
                if (index >= 0) result[index] = item;
                else { item.IsRetired = true; item.Notes = "Cadastro anterior sem correspondência confirmada. Selecione novamente a zona. " + item.Notes; result.Add(item); }
            }
            return result;
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or ArgumentException or NullReferenceException)
        { throw new InvalidOperationException($"Não foi possível ler o catálogo '{path}'. Arquivo preservado. Corrija-o ou renomeie-o para carregar a base incluída no plugin. {ex.Message}", ex); }
    }
    internal static void SaveFile(string path, string city, List<ZoneRule> rules)
    {
        Validate(rules);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(new CatalogDocument { Revision = Revision, City = city, Rules = rules }, new JsonSerializerOptions { WriteIndented = true }));
            if (File.Exists(path)) File.Copy(path, path + ".backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff"));
            File.Move(temp, path, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    internal static void Validate(List<ZoneRule>? rules)
    {
        if (rules == null || rules.Count == 0 || rules.Any(r => r == null || string.IsNullOrWhiteSpace(r.Code) || string.IsNullOrWhiteSpace(r.Name))) throw new InvalidDataException("Catálogo vazio ou zona sem código/nome.");
        if (rules.Select(r => r.Code).Distinct(StringComparer.OrdinalIgnoreCase).Count() != rules.Count) throw new InvalidDataException("Há códigos de zona duplicados.");
        foreach (var r in rules)
        {
            foreach (var prop in typeof(ZoneRule).GetProperties().Where(p => p.PropertyType == typeof(double?)))
                if (prop.GetValue(r) is double v && (!double.IsFinite(v) || v < 0 || (prop.Name.Contains("Percent") && v > 100))) throw new InvalidDataException($"{r.Code}: valor inválido em {prop.Name}.");
            if (r.MaxFloors is <= 0 || r.BasicFloors is <= 0 || r.NoOpeningExemptionMaxFloors < 0 || r.UpperOccupancyStartFloor < 2) throw new InvalidDataException($"{r.Code}: confira os pavimentos.");
            if (r.BasicFloorAreaRatio > r.MaxFloorAreaRatio || r.BasicFloors > r.MaxFloors) throw new InvalidDataException($"{r.Code}: índice básico maior que o máximo.");
            if (r.UseProfiles == null) throw new InvalidDataException($"{r.Code}: perfis inválidos.");
            if (r.UseProfiles.Count > 0) Validate(r.UseProfiles.Select(p => p.Rule).ToList());
        }
    }
    public static List<ZoneRule> CreateDefaults(string city)
    {
        city = NormalizeCity(city);
        var rules = LegacyZoningDefaults.CreateDefaults(city);
        var source = Source(city);
        foreach (var r in rules)
        { r.City = city; r.LegalReference = source.Law; r.SourceUrl = source.Url; r.CheckedOn = "2026-10-01"; r.VerificationStatus = "Pesquisa realizada; parâmetros/enquadramento pendentes"; r.RequiresManualReview = true; }
        switch (city)
        {
            case "Irati - PR": CorrectIrati(rules); break;
            case "Rio Azul - PR": rules = RioAzul(); break;
            case "Imbituva - PR": rules = Imbituva(); break;
            case "Guarapuava - PR":
                rules.RemoveAll(r => r.Code == "ZPBRC");
                rules.RemoveAll(r => r.Code == "ZI");
                foreach(var code in new[]{"ZI1","ZI2","EI"})
                {
                    var industrial=Reference(city,code,code=="EI"?"Eixos Industriais":"Zona Industrial "+code[^1],"Art.57: lote mínimo 1.000 m² e testada 20 m. Conferir restrições ambientais, usos e demais parâmetros do Anexo II.");
                    industrial.MinAreaMiddleSqM=industrial.MinAreaCornerSqM=1000;industrial.MinFrontageMiddleMeters=industrial.MinFrontageCornerMeters=20;
                    rules.Add(industrial);
                }
                rules.Add(Reference(city, "ZPBC1", "Proteção da Bacia do Rio Cascavel 1", "Arts.18–22. Parâmetros variam com via, infraestrutura e parcelamento. Conferir Anexo II."));
                rules.Add(Reference(city, "ZPBC2", "Proteção da Bacia do Rio Cascavel 2", "Arts.18–22. Confirmar estágio de aprovação do parcelamento."));
                foreach (var r in rules.Where(r => r.Code.StartsWith("ER-"))) { r.LegalReference = "LC 246/2025, Anexo II — Entre Rios"; r.SourceUrl = "https://leis.org/prefeitura/pr/guarapuava/lei/lei-complementar/2025/246/lei-complementar-n-246-2025-dispoe-sobre-o-zoneamento-uso-e-ocupacao-do-solo-das-areas-urbanas-do-distrito-de-entre-rios-municipio-de-guarapuava"; r.Notes += " Conferência do original e enquadramento pendentes."; }
                break;
            case "Prudentópolis - PR":
                rules = rules.Select(r => Reference(city, r.Code == "ZEPM3" ? "ZEPM" : r.Code, r.Name, "Anexos alterados pela Lei 2.704/2026. Tabela atual integral não confirmada nesta revisão. Não aplicar automaticamente os números de 2022 nem os do cadastro anterior.")).ToList(); break;
            case "Ponta Grossa - PR":
                foreach (var r in rules) r.Notes += " Código de Obras indicado pelo portal: Lei 15.785/2025. Anexo IV e alterações posteriores precisam de conferência integral."; break;
            case "Rebouças - PR":
                foreach (var r in rules) r.Notes += " Consulta pública de 03/12/2025 não comprova sanção de nova lei. Catálogo indicativo, não validado para aplicação automática."; break;
        }
        Validate(rules); return rules;
    }
    public static (string Law, string Url) Source(string city) => city switch
    {
        "Irati - PR" => ("Lei 4.231/2016, anexos II/IIA alterados pela Lei 4.933/2021", "https://www.irati.pr.gov.br/pagina/257_Arquitetura-Engenharia-e-Urbanismo.html"),
        "Guarapuava - PR" => ("LC 69/2016 e alterações; Entre Rios: LC 246/2025", "https://www.legislador.com.br/LegisladorWEB.ASP?ID=343&WCI=LeiTexto&aaLei=2016&dsVerbete=&inEspecieLei=2&nrLei=69"),
        "Rio Azul - PR" => ("Lei 1.286/2025, Anexo I com alteração da Lei 1.303/2026", "https://rioazul.pr.gov.br/uploads/pagina/arquivos/ANEXO-I-TABELA-DE-PARAMETROS-DE-OCUPACAO-DO-SOLO.pdf"),
        "Prudentópolis - PR" => ("Lei 2.536/2022 e alteração dos anexos pela Lei 2.704/2026 — pendente", "https://prudentopolis.pr.gov.br/uploads/diarioOficial/Edicao-2426.pdf"),
        "Ponta Grossa - PR" => ("Lei 14.482/2022 e alterações; Código de Obras: Lei 15.785/2025", "https://smip.pontagrossa.pr.gov.br/urbanismo/leis-urbanisticas/"),
        "Imbituva - PR" => ("Lei 1.946/2023, Tabela 1 e notas, páginas 12–13", "https://www.controlemunicipal.com.br/inga/sistema/arquivos/12056/290724100057_lei_19462023_pdf.pdf"),
        _ => ("Lei 1.255/2008; revisão em consulta pública em 2025 — vigência a confirmar", "https://reboucas.pr.gov.br/planos-municipais/")
    };
    private static ZoneRule Reference(string city, string code, string name, string notes)
    {
        var s = Source(city);
        return new ZoneRule { City = city, Code = code, Name = name, Notes = notes, SpecialRule = true, SourceUrl = s.Url, LegalReference = s.Law, CheckedOn = "2026-10-01", VerificationStatus = "Pendente de conferência integral", RequiresManualReview = true };
    }
    private static void Confirm(ZoneRule r) { r.RequiresManualReview = false; r.VerificationStatus = "Tabela conferida; enquadramento do imóvel sujeito a consulta"; }
    private static void CorrectIrati(List<ZoneRule> rules)
    {
        foreach (var r in rules.Where(r => new[] { "ZC1", "ZC2", "ZI", "ZR1", "ZR2", "ZR3" }.Contains(r.Code))) Confirm(r);
        var zc = rules.Single(r => r.Code == "ZC1"); zc.SetbackMethod = "IratiZC1"; zc.UpperOccupancyStartFloor = 3;
        rules.Single(r=>r.Code=="ZR1").UpperOccupancyKnownThroughFloor=2;
        rules.Single(r=>r.Code=="ZPBO").UpperOccupancyKnownThroughFloor=2;
        zc.Notes = "Anexo IIA: 1º/2º pav. TO 100%; a partir do 3º TO 70%. Frente dispensada até 4º; do 5º em diante 4 m. Laterais/fundos: N=3–6, A=(N−4)×0,2+2; N=7–12, A=(N−4)×0,2+1,75; N=13–30, A=(N−4)×0,2+1,50. Hipótese: pavimentos de 3 m. Balanços exigem análise própria. Conferir por pavimento.";
        foreach (var code in new[] { "ZPBO", "ZPPA", "ZA", "ZCE" })
        {
            var r = rules.Single(x => x.Code == code);
            r.MinFrontageMiddleMeters = code == "ZA" ? null : code == "ZCE" ? 10 : 40; r.MinAreaMiddleSqM = code == "ZA" ? null : code == "ZCE" ? 250 : 2000;
            r.MinFrontageCornerMeters = code == "ZA" ? null : code == "ZCE" ? 14 : 50; r.MinAreaCornerSqM = code == "ZA" ? null : code == "ZCE" ? 325 : 2500;
            r.FrontSetbackMeters = code == "ZA" ? 15 : 4;
            if (code != "ZCE")
            { r.MaxFloors = code == "ZA" ? 2 : 4; r.MaxFloorAreaRatio = code == "ZA" ? .2 : .4; r.MaxOccupancyGroundPercent = r.MaxOccupancyOtherPercent = 10; r.MinPermeabilityPercent = 70; r.LateralSetbackUpTo2Meters = r.RearSetbackUpTo2Meters = code == "ZA" ? 5 : 1.5; r.LateralNoOpeningExemptUpTo2 = r.RearNoOpeningExemptUpTo2 = code != "ZA"; }
            r.VerificationStatus = "Índices transcritos do Anexo II; condicionantes especiais pendentes";
        }
    }
    public static ZoneRule Resolve(ZoneRule baseRule, MunicipalityProjectData project)
    {
        var rule = Clone(baseRule);
        if (rule.IsRetired) throw new InvalidOperationException("Zona antiga sem correspondência confirmada. Selecione a cidade e a zona novamente.");
        if (rule.UseProfiles.Count > 0)
        {
            var profile = rule.UseProfiles.FirstOrDefault(x => x.Id == project.UseProfile);
            if (profile == null) return rule;
            rule = Clone(profile.Rule); rule.Code = baseRule.Code;
            if (baseRule.IsUserOverride) { rule.IsUserOverride = true; rule.RequiresManualReview = true; }
        }
        if (project.LotPosition.Contains("Esquina", StringComparison.OrdinalIgnoreCase) && rule.City == "Rio Azul - PR" && rule.Code == "ZR")
        { rule.RequiresManualReview = true; rule.Notes += " Revisar exceção de esquina da Lei 1.303/2026: não aplicar automaticamente 4 m a todas as frentes."; }
        return rule;
    }
}
