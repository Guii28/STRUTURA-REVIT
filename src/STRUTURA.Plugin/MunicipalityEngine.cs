namespace StruturaTerreno;

internal sealed class ReportRow
{
    public string Item { get; set; } = "";
    public string Allowed { get; set; } = "";
    public string Project { get; set; } = "";
    public string Status { get; set; } = "";
    public double? NumericAllowed { get; set; }
    public double? NumericProject { get; set; }
    public bool Minimum { get; set; }
    public bool RequiresReview { get; set; }
    public string Unit { get; set; } = "";
    public string Calculation { get; set; } = "";
}

internal sealed class MunicipalityAnalysis
{
    public double TerrainAreaSqM { get; set; }
    public double FrontageMeters { get; set; }
    public double OccupancyProjectPercent { get; set; }
    public double FloorAreaRatioProject { get; set; }
    public double PermeabilityProjectPercent { get; set; }
    public double ImpermeabilityProjectPercent { get; set; }
    public double EffectivePermeableAreaSqM { get; set; }
    public bool HasPermeabilityData { get; set; }
    public bool HasFrontageData { get; set; }
    public double PerimeterMeters { get; set; }
    public double? EffectiveComputableAreaSqM { get; set; }
    public string Overall => Rows.Any(r => r.Status == "NÃO ATENDE") ? "HÁ ITENS QUE NÃO ATENDEM" : Rows.Any(r => r.Status == "REVISAR") ? "HÁ ITENS A REVISAR" : "PARÂMETROS CONFERIDOS";
    public List<ReportRow> Rows { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
}

internal static class MunicipalityEngine
{
    public static ZoneRule GetRule(StudyData data)
    {
        string code = data.Municipality?.ZoningCode ?? "ZR1";
        var rule = ZoningCatalog.Load(data.Municipality?.City).FirstOrDefault(r => r.Code.Equals(code, StringComparison.OrdinalIgnoreCase))
               ?? throw new InvalidOperationException($"Zoneamento '{code}' não encontrado no catálogo revisado. Selecione novamente a zona.");
        return ZoningCatalog.Resolve(rule, data.Municipality!);
    }

    public static MunicipalityAnalysis Analyze(StudyData data, ZoneRule rule)
    {
        ValidateProject(data);
        if (!string.IsNullOrEmpty(rule.City) && rule.City != ZoningCatalog.NormalizeCity(data.Municipality.City))
            throw new InvalidOperationException("A regra pertence a outro município.");
        var p = data.Municipality;
        if(p.AuthorizedFloorAreaRatio.HasValue && (string.IsNullOrWhiteSpace(p.PotentialAuthorization) || !rule.MaxFloorAreaRatio.HasValue || p.AuthorizedFloorAreaRatio>rule.MaxFloorAreaRatio)) throw new InvalidOperationException("CA autorizado exige documento e não pode exceder o máximo cadastrado.");
        if(p.AuthorizedFloors.HasValue && (string.IsNullOrWhiteSpace(p.PotentialAuthorization) || p.AuthorizedFloors<=0 || !rule.MaxFloors.HasValue || p.AuthorizedFloors>rule.MaxFloors)) throw new InvalidOperationException("Pavimentos autorizados exigem documento e devem respeitar o máximo cadastrado.");
        var a = new MunicipalityAnalysis { TerrainAreaSqM = UrbanGeometry.Area(data.BasePolygonFeet) };
        var poly = data.BasePolygonFeet;
        a.PerimeterMeters = Enumerable.Range(0, poly.Count).Sum(i => UrbanGeometry.Length(poly[i], poly[(i+1)%poly.Count]));
        var fronts = Enumerable.Range(0,data.Sides.Count).Where(i => Normalize(data.Sides[i].Name).Contains("frente")).ToList();
        a.HasFrontageData = fronts.Count > 0;
        a.FrontageMeters = a.HasFrontageData ? fronts.Min(i => UrbanGeometry.Length(poly[i],poly[(i+1)%poly.Count])) : 0;
        bool corner = p.LotPosition.Contains("Esquina", StringComparison.OrdinalIgnoreCase);
        double area = a.TerrainAreaSqM;
        a.EffectiveComputableAreaSqM = p.ComputableAreaSqM;
        a.OccupancyProjectPercent = p.ProjectionAreaSqM / area * 100;
        a.FloorAreaRatioProject = p.ComputableAreaSqM.GetValueOrDefault() / area;
        bool hasPer = p.PermeableAreaProvided || p.PermeableAreaSqM > 0;
        bool hasImp = p.ImpermeableAreaProvided || p.ImpermeableAreaSqM > 0;
        a.HasPermeabilityData = hasPer || hasImp;
        a.EffectivePermeableAreaSqM = hasPer ? p.PermeableAreaSqM : hasImp ? area-p.ImpermeableAreaSqM : 0;
        a.PermeabilityProjectPercent = a.EffectivePermeableAreaSqM / area * 100;
        a.ImpermeabilityProjectPercent = hasImp ? p.ImpermeableAreaSqM / area * 100 : hasPer ? 100-a.PermeabilityProjectPercent : 0;
        double? ca = AllowedCA(rule,p);
        void Row(string item, double? limit, double? value, bool minimum, string unit, string calculation, bool review=false)
        {
            var row = MakeRow(item,limit,value,minimum,unit,calculation,review || rule.RequiresManualReview);
            a.Rows.Add(row);
        }
        Row("Área mínima do lote", corner ? rule.MinAreaCornerSqM : rule.MinAreaMiddleSqM, area,true,"m²","Área pelo contorno horizontal (Gauss).");
        Row("Testada mínima",corner ? rule.MinFrontageCornerMeters : rule.MinFrontageMiddleMeters,a.HasFrontageData?a.FrontageMeters:null,true,"m","Menor segmento identificado como frente; conferir testadas compostas.", corner || fronts.Count!=1);
        Row("Número de pavimentos",AllowedFloors(rule,p),p.Floors,false,"pav.","Pavimentos informados; subsolos/sótãos dependem da legislação.");
        Row("Altura da edificação",rule.MaxHeightMeters,p.BuildingHeightMeters>0?p.BuildingHeightMeters:null,false,"m","Altura declarada, conforme referência altimétrica municipal.");
        Row("Coeficiente de aproveitamento",ca,p.ComputableAreaSqM.HasValue?a.FloorAreaRatioProject:null,false,"","CA = área computável / área do terreno.");
        Row("Taxa de ocupação — térreo",rule.MaxOccupancyGroundPercent,p.ProjectionAreaSqM>0?a.OccupancyProjectPercent:null,false,"%","TO = área de projeção / área do terreno × 100.");
        if(p.Floors>=rule.UpperOccupancyStartFloor)
        {
            double? upper = p.FloorAreas.Count>0 ? p.FloorAreas.Where(f=>f.Number>=rule.UpperOccupancyStartFloor).Select(f=>(double?)f.ProjectionAreaSqM).Max() : p.UpperProjectionAreaSqM;
            Row("Taxa de ocupação — superiores",p.Floors>rule.UpperOccupancyKnownThroughFloor?null:rule.MaxOccupancyOtherPercent,upper/area*100,false,"%",$"Maior projeção a partir do pavimento {rule.UpperOccupancyStartFloor} / área do terreno × 100.");
        }
        Row("Taxa de permeabilidade",rule.MinPermeabilityPercent,a.HasPermeabilityData?a.PermeabilityProjectPercent:null,true,"%","TP = área permeável / área do terreno × 100.");
        bool floorSetbacks = rule.SetbackMethod=="IratiZC1" && p.Floors>2;
        Row("Recuo frontal",floorSetbacks?null:EffectiveFrontSetback(rule,p.Floors),FindSideSetback(data,"frente"),true,"m","Menor recuo entre lados identificados como frente.",corner);
        Row("Recuo lateral mínimo",floorSetbacks?null:EffectiveLateralSetback(rule,p),FindMinimumLateralSetback(data),true,"m","Menor recuo dos lados laterais.");
        Row("Recuo de fundos",floorSetbacks?null:EffectiveRearSetback(rule,p),FindSideSetback(data,"fundo"),true,"m","Menor recuo dos lados de fundos.");
        Row("Área computável máxima",ca*area,p.ComputableAreaSqM,false,"m²","Área computável permitida = CA aplicável × área do terreno.");
        Row("Área de projeção máxima",rule.MaxOccupancyGroundPercent*area/100,p.ProjectionAreaSqM>0?p.ProjectionAreaSqM:null,false,"m²","Projeção permitida = TO máxima × área do terreno / 100.");
        Row("Área permeável mínima",rule.MinPermeabilityPercent*area/100,a.HasPermeabilityData?a.EffectivePermeableAreaSqM:null,true,"m²","Área permeável mínima = TP mínima × área do terreno / 100.");
        foreach(var floor in p.FloorAreas.OrderBy(f=>f.Number))
        {
            if(floor.Number<1) { Row($"P{floor.Number} — ocupação",null,floor.ProjectionAreaSqM/area*100,false,"%","Subsolo: confirmar a taxa e os critérios de enquadramento específicos.",true); continue; }
            var fp = new MunicipalityProjectData { Floors=rule.SetbackMethod=="IratiZC1"?floor.Number:p.Floors, HasLateralOpenings=p.HasLateralOpenings, HasRearOpenings=p.HasRearOpenings };
            Row($"P{floor.Number} — ocupação",floor.Number>rule.UpperOccupancyKnownThroughFloor?null:floor.Number<rule.UpperOccupancyStartFloor?rule.MaxOccupancyGroundPercent:rule.MaxOccupancyOtherPercent,floor.ProjectionAreaSqM/area*100,false,"%","Área de projeção do pavimento / área do terreno × 100.");
            bool heightReview = rule.SetbackMethod=="IratiZC1" && floor.Number>2 && (!p.TypicalFloorHeightMeters.HasValue || Math.Abs(p.TypicalFloorHeightMeters.Value-3)>1e-6);
            Row($"P{floor.Number} — frente",EffectiveFrontSetback(rule,floor.Number),floor.FrontSetbackMeters,true,"m","Recuo informado para este pavimento.",corner);
            Row($"P{floor.Number} — lateral",EffectiveLateralSetback(rule,fp),floor.LateralSetbackMeters,true,"m","Regra por pavimento e aberturas; ver referência legal.",heightReview);
            Row($"P{floor.Number} — fundos",EffectiveRearSetback(rule,fp),floor.RearSetbackMeters,true,"m","Regra por pavimento e aberturas; ver referência legal.",heightReview);
        }
        if(p.ProjectionAreaSqM>area+0.01 || (hasPer && p.PermeableAreaSqM>area+0.01) || (hasImp && p.ImpermeableAreaSqM>area+0.01) ||
            (hasPer && hasImp && Math.Abs(p.PermeableAreaSqM+p.ImpermeableAreaSqM-area)>0.01) ||
            (a.HasPermeabilityData && a.EffectivePermeableAreaSqM+p.ProjectionAreaSqM>area+0.01))
        {
            a.Warnings.Add("Áreas inconsistentes: confira projeção, permeável e impermeabilizada. A impermeabilizada deve incluir a projeção impermeável.");
            foreach(var row in a.Rows) { row.Status="REVISAR"; row.RequiresReview=true; }
        }
        a.Rows.Add(new ReportRow { Item="Enquadramento, usos e condicionantes", Allowed="Consulta municipal e mapa", Project=p.Use, Status="REVISAR", RequiresReview=true, Calculation="Conferir uso permitido, endereço, mapa, APP, patrimônio, estacionamento e demais condicionantes. A conferência numérica não aprova o imóvel." });
        if(!a.HasFrontageData) a.Warnings.Add("Nenhum lado identificado como frente. Não foi presumido o primeiro lado.");
        if(corner && fronts.Count<2) a.Warnings.Add("Lote de esquina: identificar todas as frentes e os recuos de cada via.");
        if(floorSetbacks && p.FloorAreas.Count==0) a.Warnings.Add("ZC1: informe o quadro por pavimento para verificar os recuos da base e da torre separadamente.");
        if(rule.RequiresManualReview) a.Warnings.Add("Índices de referência: regra ou enquadramento pendente. Nenhuma comparação desta regra é uma conformidade confirmada.");
        if(!p.ComputableAreaSqM.HasValue) a.Warnings.Add("Informe a área computável do CA; a área construída total não foi usada em seu lugar.");
        if(!string.IsNullOrWhiteSpace(p.PotentialAuthorization)) a.Warnings.Add("Potencial adicional declarado: conferir alcance e validade do documento "+p.PotentialAuthorization);
        a.Warnings.Add(rule.LegalReference+" | Consulta: "+rule.CheckedOn+" | "+rule.VerificationStatus);
        a.Warnings.Add("Fonte: "+rule.SourceUrl);
        if(!string.IsNullOrWhiteSpace(rule.Notes)) a.Warnings.Add(rule.Notes);
        a.Warnings.Add("Conferência dos parâmetros cadastrados. Não substitui consulta prévia e análise municipal. Vagas, drenagem, acessibilidade, incêndio e restrições ambientais não são validados automaticamente.");
        return a;
    }

    public static double? AllowedCA(ZoneRule r, MunicipalityProjectData p) => string.IsNullOrWhiteSpace(p.PotentialAuthorization) || !p.AuthorizedFloorAreaRatio.HasValue ? r.BasicFloorAreaRatio ?? r.MaxFloorAreaRatio : p.AuthorizedFloorAreaRatio;
    public static int? AllowedFloors(ZoneRule r, MunicipalityProjectData p) => string.IsNullOrWhiteSpace(p.PotentialAuthorization) || !p.AuthorizedFloors.HasValue ? r.BasicFloors ?? r.MaxFloors : p.AuthorizedFloors;
    internal static ReportRow MakeRow(string item,double? limit,double? value,bool minimum,string unit,string calculation,bool review=false)
    {
        return new ReportRow { Item=item,NumericAllowed=limit,NumericProject=value,Minimum=minimum,Unit=unit,Calculation=calculation,RequiresReview=review,
            Allowed=limit.HasValue?$"{(minimum?"mín.":"máx.")} {limit:0.##} {unit}":"REVISAR",
            Project=value.HasValue?$"{value:0.##} {unit}":"NÃO INFORMADO",
            Status=review || !limit.HasValue || !value.HasValue?"REVISAR": (minimum ? value.Value+1e-6>=limit.Value : value.Value<=limit.Value+1e-6)?"ATENDE":"NÃO ATENDE" };
    }
    internal static void ValidateProject(StudyData data)
    {
        if(data.BasePolygonFeet==null || data.Sides==null || data.Sides.Count!=data.BasePolygonFeet.Count) throw new InvalidOperationException("Cada segmento do contorno deve ter um lado e recuo correspondente.");
        var p=data.Municipality ?? throw new InvalidOperationException("Dados municipais ausentes.");
        foreach(var prop in typeof(MunicipalityProjectData).GetProperties().Where(x=>x.PropertyType==typeof(double) || x.PropertyType==typeof(double?)))
            if(prop.GetValue(p) is double v && (!double.IsFinite(v)||v<0)) throw new InvalidOperationException($"Valor inválido em {prop.Name}.");
        if(p.Floors<1 || p.FloorAreas==null) throw new InvalidOperationException("Número de pavimentos inválido.");
        if(p.ComputableAreaSqM>p.BuiltAreaSqM+0.01) throw new InvalidOperationException("Área computável não pode exceder a área construída total.");
        if(data.Sides.Any(s=>s==null || !double.IsFinite(s.SetbackMeters)||s.SetbackMeters<0)) throw new InvalidOperationException("Recuo inválido.");
        if(p.ParkingSpaces<0) throw new InvalidOperationException("Quantidade de vagas inválida.");
        if(p.FloorAreas.Count==0) return;
        if(p.FloorAreas.Select(f=>f.Number).Distinct().Count()!=p.FloorAreas.Count || Enumerable.Range(1,p.Floors).Any(n=>!p.FloorAreas.Any(f=>f.Number==n)) || p.FloorAreas.Any(f=>f.Number>p.Floors)) throw new InvalidOperationException("Detalhe todos os pavimentos, de 1 (térreo) ao último, sem números repetidos. Subsolos podem usar 0, -1 etc.");
        foreach(var f in p.FloorAreas)
        {
            if(new double?[]{f.BuiltAreaSqM,f.ComputableAreaSqM,f.ProjectionAreaSqM,f.FrontSetbackMeters,f.LateralSetbackMeters,f.RearSetbackMeters}.Any(v=>v.HasValue&&(!double.IsFinite(v.Value)||v.Value<0)) || f.ComputableAreaSqM>f.BuiltAreaSqM+0.01) throw new InvalidOperationException($"Áreas/recuos inválidos no pavimento {f.Number}.");
        }
        var ground=p.FloorAreas.Single(f=>f.Number==1);
        if(Math.Abs(ground.ProjectionAreaSqM-p.ProjectionAreaSqM)>0.01) throw new InvalidOperationException("Projeção do térreo difere do quadro por pavimento.");
        if(Math.Abs(p.FloorAreas.Sum(f=>f.BuiltAreaSqM)-p.BuiltAreaSqM)>0.01 || !p.ComputableAreaSqM.HasValue || Math.Abs(p.FloorAreas.Sum(f=>f.ComputableAreaSqM)-p.ComputableAreaSqM.Value)>0.01) throw new InvalidOperationException("Totais de áreas não conferem com o detalhamento por pavimento.");
    }

    public static void ApplyRuleToStudy(StudyData data, ZoneRule rule)
    {
        ValidateProject(data);
        var p=data.Municipality;
        var front=EffectiveFrontSetback(rule,p.Floors); var lateral=EffectiveLateralSetback(rule,p); var rear=EffectiveRearSetback(rule,p);
        if(rule.RequiresManualReview || rule.IsRetired || (rule.SetbackMethod=="IratiZC1"&&p.Floors>2) || p.LotPosition.Contains("Esquina",StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Este enquadramento exige revisão por lado/pavimento. Consulte o memorial e informe os recuos no estudo.");
        if(!rule.MaxOccupancyGroundPercent.HasValue||!front.HasValue||!lateral.HasValue||!rear.HasValue) throw new InvalidOperationException("Há parâmetros não definidos. Preencha-os com base na consulta municipal antes de aplicar.");
        if(data.Sides.Any(s=> !new[]{"frente","fundo","lateral"}.Any(k=>Normalize(s.Name).Contains(k)))) throw new InvalidOperationException("Classifique todos os lados como frente, lateral ou fundos antes de aplicar.");
        data.OccupancyPercent=rule.MaxOccupancyGroundPercent.Value;
        foreach(var side in data.Sides) { string n=Normalize(side.Name); side.SetbackMeters=n.Contains("frente")?front.Value:n.Contains("fundo")?rear.Value:lateral.Value; }
    }

    public static string BuildLegend(StudyData data, ZoneRule rule, MunicipalityAnalysis a)
    {
        var p = data.Municipality;
        var lines = new List<string>
        {
            "QUADRO DE ÁREAS / PREFEITURA — STRUTURA",
            $"Cidade: {p.City}",
            $"Zoneamento: {rule.Code} — {rule.Name}",
            $"Uso: {(string.IsNullOrWhiteSpace(p.Use) ? "Não informado" : p.Use)}",
            $"Posição do lote: {p.LotPosition}",
            $"Proprietário: {(string.IsNullOrWhiteSpace(p.Owner) ? "Não informado" : p.Owner)}",
            BuildRtLine(p),
            "",
            "TABELA DE ÁREAS / ESTATÍSTICA",
            $"Área total / terreno: {a.TerrainAreaSqM:N2} m²",
            $"Área a ser construída: {ValueOrDash(p.BuiltAreaSqM, "m²")}",
            $"Área de projeção: {ValueOrDash(p.ProjectionAreaSqM, "m²")}",
            $"Área de impermeabilização: {(a.HasPermeabilityData ? $"{a.TerrainAreaSqM*a.ImpermeabilityProjectPercent/100:N2} m²" : "NÃO INFORMADA")}",
            $"Área permeável: {(a.HasPermeabilityData ? $"{a.EffectivePermeableAreaSqM:N2} m²" : "NÃO INFORMADA")}",
            $"Coeficiente de aproveitamento: {(p.ComputableAreaSqM.HasValue ? a.FloorAreaRatioProject.ToString("N2") : "-")}",
            $"Taxa de ocupação: {(p.ProjectionAreaSqM > 0 ? a.OccupancyProjectPercent.ToString("N2") + "%" : "-")}",
            $"Taxa de impermeabilização: {(a.HasPermeabilityData ? a.ImpermeabilityProjectPercent.ToString("N2") + "%" : "-")}",
            $"Volume de retenção de água: {ValueOrDash(p.WaterRetentionVolumeM3, "m³")}",
            $"Altura da edificação: {ValueOrDash(p.BuildingHeightMeters, "m")}",
            $"Largura da via: {ValueOrDash(p.RoadWidthMeters, "m")}",
            $"Largura do passeio: {ValueOrDash(p.SidewalkWidthMeters, "m")}",
            $"Largura da guia rebaixada: {ValueOrDash(p.LoweredCurbWidthMeters, "m")}",
            $"Desníveis do passeio: mín. {ValueOrDash(p.SidewalkLevelMinMeters, "m")} | máx. {ValueOrDash(p.SidewalkLevelMaxMeters, "m")}",
            $"Inclinação do passeio: mín. {ValueOrDash(p.SidewalkSlopeMinPercent, "%")} | máx. {ValueOrDash(p.SidewalkSlopeMaxPercent, "%")}",
            $"Vagas de estacionamento: {p.ParkingSpaces}",
            $"Área de recreação: {ValueOrDash(p.RecreationAreaSqM, "m²")}",
            "",
            "CONFERÊNCIA URBANÍSTICA",
            "ITEM | PERMITIDO | PROJETO | SITUAÇÃO"
        };
        foreach (ReportRow r in a.Rows)
            lines.Add($"{r.Item}: {r.Allowed} | {r.Project} | {r.Status}");
        if (a.Warnings.Count > 0)
        {
            lines.Add(""); lines.Add("OBSERVAÇÕES");
            foreach (string w in a.Warnings) lines.Add("• " + w);
        }
        lines.Add("");
        lines.Add(Credits.CompactLine);
        return string.Join(Environment.NewLine, lines);
    }

    public static string BuildRtLine(MunicipalityProjectData p)
        => $"RT: {RtName(p)}   Registro: {RtRegistration(p)}   Responsabilidade: {RtResponsibility(p)}";

    public static string BuildSheetSummary(StudyData data, ZoneRule rule, MunicipalityAnalysis a)
    {
        MunicipalityProjectData p = data.Municipality;
        var lines = new List<string>
        {
            "QUADRO URBANÍSTICO / PREFEITURA",
            $"Cidade: {p.City}",
            $"Zoneamento: {rule.Code} — {rule.Name}",
            $"Uso: {(string.IsNullOrWhiteSpace(p.Use) ? "Não informado" : p.Use)}",
            $"Endereço: {(string.IsNullOrWhiteSpace(p.Address) ? "Não informado" : p.Address)}",
            BuildRtLine(p),
            "",
            $"Área do terreno: {a.TerrainAreaSqM:N2} m²",
            $"Área construída: {ValueOrDash(p.BuiltAreaSqM, "m²")}",
            $"Área de projeção: {ValueOrDash(p.ProjectionAreaSqM, "m²")}",
            $"Área permeável: {(a.HasPermeabilityData ? $"{a.EffectivePermeableAreaSqM:N2} m²" : "NÃO INFORMADA")}",
            $"TO: {(p.ProjectionAreaSqM > 0 ? a.OccupancyProjectPercent.ToString("N2") + "%" : "-")}",
            $"CA: {(p.ComputableAreaSqM.HasValue ? a.FloorAreaRatioProject.ToString("N2") : "-")}",
            $"Permeabilidade: {(a.HasPermeabilityData ? a.PermeabilityProjectPercent.ToString("N2") + "%" : "-")}",
            "",
            "CONFERÊNCIA",
            "ITEM | PERMITIDO | PROJETO | SITUAÇÃO"
        };
        foreach (ReportRow r in a.Rows.Take(12))
            lines.Add($"{r.Item} | {r.Allowed} | {r.Project} | {r.Status}");
        lines.Add($"Resultado geral: {a.Overall}");
        lines.Add("Quadro resumido. Conferência integral no memorial Excel e relatório PDF.");
        lines.Add("");
        lines.Add(Credits.CompactLine);
        return string.Join(Environment.NewLine, lines);
    }

    public static string BuildMemorial(StudyData data, ZoneRule rule, MunicipalityAnalysis a)
    {
        MunicipalityProjectData p = data.Municipality;
        var lines = new List<string>
        {
            "MEMORIAL URBANÍSTICO / CONFERÊNCIA DE PARÂMETROS",
            "",
            $"Município: {p.City}",
            $"Zoneamento: {rule.Code} — {rule.Name}",
            $"Uso: {(string.IsNullOrWhiteSpace(p.Use) ? "Não informado" : p.Use)}",
            $"Posição do lote: {p.LotPosition}",
            $"Endereço: {(string.IsNullOrWhiteSpace(p.Address) ? "Não informado" : p.Address)}",
            $"Proprietário: {(string.IsNullOrWhiteSpace(p.Owner) ? "Não informado" : p.Owner)}",
            BuildRtLine(p),
            "",
            "DADOS DO IMÓVEL / PROJETO",
            $"Área computável: {FormatRule(p.ComputableAreaSqM, "m²")} | CA adotado: {FormatRule(AllowedCA(rule,p), "")}",
            $"Área do terreno: {a.TerrainAreaSqM:N2} m² | Testada: {a.FrontageMeters:N2} m | Pavimentos: {p.Floors}",
            $"Área construída: {ValueOrDash(p.BuiltAreaSqM, "m²")} | Projeção: {ValueOrDash(p.ProjectionAreaSqM, "m²")} | Permeável: {(a.HasPermeabilityData ? $"{a.EffectivePermeableAreaSqM:N2} m²" : "NÃO INFORMADA")}",
            $"TO do projeto: {(p.ProjectionAreaSqM > 0 ? a.OccupancyProjectPercent.ToString("N2") + "%" : "-")} | CA do projeto: {(p.ComputableAreaSqM.HasValue ? a.FloorAreaRatioProject.ToString("N2") : "-")} | Permeabilidade: {(a.HasPermeabilityData ? a.PermeabilityProjectPercent.ToString("N2") + "%" : "-")}",
            "",
            "PARÂMETROS DO ZONEAMENTO",
            $"TO máxima: {(rule.MaxOccupancyGroundPercent.HasValue ? rule.MaxOccupancyGroundPercent.Value.ToString("0.##") + "%" : "REVISAR")} | CA adotado: {(AllowedCA(rule,p).HasValue ? AllowedCA(rule,p)!.Value.ToString("0.##") : "REVISAR")} | Permeabilidade mínima: {(rule.MinPermeabilityPercent.HasValue ? rule.MinPermeabilityPercent.Value.ToString("0.##") + "%" : "REVISAR")}",
            $"Recuo frontal: {FormatRule(MunicipalityEngine.EffectiveFrontSetback(rule, p.Floors), "m")} | Lateral: {FormatRule(MunicipalityEngine.EffectiveLateralSetback(rule, p), "m")} | Fundos: {FormatRule(MunicipalityEngine.EffectiveRearSetback(rule, p), "m")}",
            "",
            "CONFERÊNCIA COMPLETA",
            "ITEM | PERMITIDO | PROJETO | SITUAÇÃO"
        };

        foreach (ReportRow r in a.Rows)
            lines.Add($"{r.Item} | {r.Allowed} | {r.Project} | {r.Status}");

        lines.Add("");
        lines.Add("MEMÓRIA DOS CÁLCULOS");
        foreach (var row in a.Rows) lines.Add(row.Item + ": " + row.Calculation);
        lines.Add("");
        lines.Add("DETALHAMENTO POR PAVIMENTO");
        if (p.FloorAreas.Count == 0) lines.Add("Não informado.");
        foreach (var f in p.FloorAreas.OrderBy(f=>f.Number))
            lines.Add($"P{f.Number} {f.Description}: construída {f.BuiltAreaSqM:N2} m²; computável {f.ComputableAreaSqM:N2} m²; projeção {f.ProjectionAreaSqM:N2} m²; recuos frente/lateral/fundos {FormatRule(f.FrontSetbackMeters,"m")}/{FormatRule(f.LateralSetbackMeters,"m")}/{FormatRule(f.RearSetbackMeters,"m")}");
        lines.Add("");
        lines.Add("OBSERVAÇÕES / PENDÊNCIAS");
        if (a.Warnings.Count == 0) lines.Add("Nenhuma pendência automática identificada nos parâmetros cadastrados.");
        else foreach (string w in a.Warnings) lines.Add("- " + w);
        if (!string.IsNullOrWhiteSpace(p.Notes)) lines.Add("Observações do projeto: " + p.Notes);
        lines.Add("");
        lines.Add("Nota: itens marcados como REVISAR dependem de interpretação, regra especial, documento complementar ou dado não informado. Conferir a legislação e a consulta prévia vigentes antes do protocolo.");
        lines.Add("");
        lines.Add(Credits.CompactLine);
        return string.Join(Environment.NewLine, lines);
    }


    public static string BuildAreaSheet(StudyData data, ZoneRule rule, MunicipalityAnalysis a)
    {
        MunicipalityProjectData p = data.Municipality;
        double free = Math.Max(0, a.TerrainAreaSqM - Math.Max(0, p.ProjectionAreaSqM));
        var lines = new List<string>
        {
            "TABELA DE ÁREAS / ÍNDICES URBANÍSTICOS",
            "",
            $"Município: {p.City}   Zoneamento: {rule.Code} — {rule.Name}",
            $"Uso: {(string.IsNullOrWhiteSpace(p.Use) ? "Não informado" : p.Use)}   Pavimentos: {p.Floors}",
            BuildRtLine(p),
            "",
            "ÁREAS",
            $"Área total do terreno: {a.TerrainAreaSqM:N2} m²",
            $"Área construída total: {ValueOrDash(p.BuiltAreaSqM, "m²")}",
            $"Área de projeção / ocupação: {ValueOrDash(p.ProjectionAreaSqM, "m²")}",
            $"Área livre estimada: {free:N2} m²",
            $"Área impermeabilizada: {(a.HasPermeabilityData ? $"{a.TerrainAreaSqM*a.ImpermeabilityProjectPercent/100:N2} m²" : "NÃO INFORMADA")}",
            $"Área permeável: {(a.HasPermeabilityData ? $"{a.EffectivePermeableAreaSqM:N2} m²" : "NÃO INFORMADA")}",
            $"Área de recreação: {ValueOrDash(p.RecreationAreaSqM, "m²")}",
            "",
            "ÍNDICES DO PROJETO",
            $"Taxa de ocupação: {(p.ProjectionAreaSqM > 0 ? a.OccupancyProjectPercent.ToString("N2") + "%" : "-")}   | Permitido: {(rule.MaxOccupancyGroundPercent.HasValue ? rule.MaxOccupancyGroundPercent.Value.ToString("0.##") + "%" : "REVISAR")}",
            $"Coeficiente de aproveitamento: {(p.ComputableAreaSqM.HasValue ? a.FloorAreaRatioProject.ToString("N2") : "-")}   | Permitido: {(AllowedCA(rule,p).HasValue ? AllowedCA(rule,p)!.Value.ToString("0.##") : "REVISAR")}",
            $"Permeabilidade: {(a.HasPermeabilityData ? a.PermeabilityProjectPercent.ToString("N2") + "%" : "-")}   | Mínimo: {(rule.MinPermeabilityPercent.HasValue ? rule.MinPermeabilityPercent.Value.ToString("0.##") + "%" : "REVISAR")}",
            $"Testada: {a.FrontageMeters:N2} m",
            $"Altura da edificação: {ValueOrDash(p.BuildingHeightMeters, "m")}",
            $"Vagas projetadas: {p.ParkingSpaces}",
            $"Retenção de água: {ValueOrDash(p.WaterRetentionVolumeM3, "m³")}",
            "",
            "RECUOS DO PROJETO"
        };
        foreach (SideData side in data.Sides)
            lines.Add($"{side.Name}: {side.SetbackMeters:N2} m");
        lines.Add("");
        lines.Add(Credits.CompactLine);
        return string.Join(Environment.NewLine, lines);
    }

    public static string BuildComplianceSheet(StudyData data, ZoneRule rule, MunicipalityAnalysis a)
    {
        MunicipalityProjectData p = data.Municipality;
        int ok = a.Rows.Count(r => r.Status.Equals("ATENDE", StringComparison.OrdinalIgnoreCase));
        int fail = a.Rows.Count(r => r.Status.Equals("NÃO ATENDE", StringComparison.OrdinalIgnoreCase));
        int review = a.Rows.Count(r => r.Status.Equals("REVISAR", StringComparison.OrdinalIgnoreCase));
        string overall = fail > 0 ? "HÁ ITENS QUE NÃO ATENDEM" : review > 0 ? "SEM NÃO-CONFORMIDADE AUTOMÁTICA, MAS HÁ ITENS A REVISAR" : "ITENS AUTOMÁTICOS CONFERIDOS";
        var lines = new List<string>
        {
            "CONFERÊNCIA PARA APROVAÇÃO / PENDÊNCIAS",
            "",
            $"Município: {p.City}   Zoneamento: {rule.Code} — {rule.Name}",
            $"Endereço: {(string.IsNullOrWhiteSpace(p.Address) ? "Não informado" : p.Address)}",
            BuildRtLine(p),
            "",
            $"RESULTADO GERAL: {overall}",
            $"ATENDE: {ok}   |   NÃO ATENDE: {fail}   |   REVISAR: {review}",
            "",
            "ITEM | PERMITIDO | PROJETO | SITUAÇÃO"
        };
        foreach (ReportRow r in a.Rows)
            lines.Add($"{r.Item} | {r.Allowed} | {r.Project} | {r.Status}");
        lines.Add("");
        lines.Add("PENDÊNCIAS / OBSERVAÇÕES");
        if (a.Warnings.Count == 0) lines.Add("- Nenhuma observação automática adicional.");
        else foreach (string w in a.Warnings) lines.Add("- " + w);
        if (string.IsNullOrWhiteSpace(p.Owner)) lines.Add("- Informar proprietário.");
        if (string.IsNullOrWhiteSpace(p.TechnicalResponsibleName) && string.IsNullOrWhiteSpace(p.TechnicalResponsible)) lines.Add("- Informar responsável técnico.");
        if (string.IsNullOrWhiteSpace(p.TechnicalResponsibilityNumber)) lines.Add("- Informar número da ART/RRT/TRT quando disponível.");
        if (string.IsNullOrWhiteSpace(p.Address)) lines.Add("- Informar endereço/referência do imóvel.");
        if (!string.IsNullOrWhiteSpace(p.Notes)) lines.Add("- Observações do projeto: " + p.Notes);
        lines.Add("");
        lines.Add("CHECKLIST DE ENTREGA");
        lines.Add("[ ] Conferir consulta prévia / zoneamento vigente");
        lines.Add("[ ] Conferir dimensões e confrontações do lote");
        lines.Add("[ ] Conferir quadro de áreas e índices");
        lines.Add("[ ] Conferir acessibilidade/passeio e exigências específicas");
        lines.Add("[ ] Conferir ART/RRT/TRT e assinaturas");
        lines.Add("[ ] Conferir carimbo, escala e identificação das folhas");
        lines.Add("");
        lines.Add("A validação automática é apoio de projeto e não substitui a análise da Prefeitura nem a responsabilidade técnica.");
        lines.Add("");
        lines.Add(Credits.CompactLine);
        return string.Join(Environment.NewLine, lines);
    }

    private static string FormatRule(double? value, string suffix)
        => value.HasValue ? $"{value.Value:0.##} {suffix}" : "REVISAR";

    private static string RtName(MunicipalityProjectData p)
    {
        string name = !string.IsNullOrWhiteSpace(p.TechnicalResponsibleName) ? p.TechnicalResponsibleName : p.TechnicalResponsible;
        if (string.IsNullOrWhiteSpace(name)) return "Não informado";
        return string.IsNullOrWhiteSpace(p.TechnicalResponsibleProfession) ? name : $"{name} — {p.TechnicalResponsibleProfession}";
    }

    private static string RtRegistration(MunicipalityProjectData p)
    {
        if (string.IsNullOrWhiteSpace(p.TechnicalResponsibleRegistration)) return "Não informado";
        string council = string.IsNullOrWhiteSpace(p.TechnicalResponsibleCouncil) ? "Registro" : p.TechnicalResponsibleCouncil;
        string uf = string.IsNullOrWhiteSpace(p.TechnicalResponsibleState) ? "" : $"/{p.TechnicalResponsibleState}";
        return $"{council}{uf} {p.TechnicalResponsibleRegistration}";
    }

    private static string RtResponsibility(MunicipalityProjectData p)
    {
        string type = string.IsNullOrWhiteSpace(p.TechnicalResponsibilityType) ? "ART/RRT/TRT" : p.TechnicalResponsibilityType;
        return string.IsNullOrWhiteSpace(p.TechnicalResponsibilityNumber) ? $"{type} não informado" : $"{type} {p.TechnicalResponsibilityNumber}";
    }

    public static double? EffectiveFrontSetback(ZoneRule r, int floors)
    {
        if (r.SetbackMethod == "IratiZC1")
            return floors <= 4 ? 0.0 : 4.0;
        return r.FrontSetbackMeters;
    }

    public static double? EffectiveLateralSetback(ZoneRule r, MunicipalityProjectData p)
    {
        if (r.SetbackMethod == "IratiZC1" && p.Floors > 2)
            return Zc1Setback(p.Floors);
        if (!p.HasLateralOpenings && p.Floors <= r.NoOpeningExemptionMaxFloors && r.LateralNoOpeningExemptUpTo2) return 0.0;
        if (p.Floors <= 2)
        {
            return r.LateralSetbackUpTo2Meters;
        }
        return r.LateralSetbackAbove2Meters;
    }

    public static double? EffectiveRearSetback(ZoneRule r, MunicipalityProjectData p)
    {
        if (r.SetbackMethod == "IratiZC1" && p.Floors > 2)
            return Zc1Setback(p.Floors);
        if (!p.HasRearOpenings && p.Floors <= r.NoOpeningExemptionMaxFloors && r.RearNoOpeningExemptUpTo2) return 0.0;
        if (p.Floors <= 2)
        {
            return r.RearSetbackUpTo2Meters;
        }
        return r.RearSetbackAbove2Meters;
    }

    private static double? Zc1Setback(int n) => n < 3 || n > 30 ? null : (n-4)*0.2+(n<=6?2:n<=12?1.75:1.5);

    private static void AddMax(List<ReportRow> rows, string item, double? allowed, double? project, string suffix)
    {
        rows.Add(new ReportRow
        {
            Item = item,
            Allowed = allowed.HasValue ? $"máx. {allowed.Value:0.##}{suffix}" : "REVISAR",
            Project = project.HasValue ? $"{project.Value:0.##}{suffix}" : "NÃO INFORMADO",
            Status = !allowed.HasValue || !project.HasValue ? "REVISAR" : project.Value <= allowed.Value + 1e-6 ? "ATENDE" : "NÃO ATENDE"
        });
    }

    private static void AddMin(List<ReportRow> rows, string item, double? allowed, double? project, string suffix)
    {
        rows.Add(new ReportRow
        {
            Item = item,
            Allowed = allowed.HasValue ? $"mín. {allowed.Value:0.##}{suffix}" : "REVISAR",
            Project = project.HasValue ? $"{project.Value:0.##}{suffix}" : "NÃO INFORMADO",
            Status = !allowed.HasValue || !project.HasValue ? "REVISAR" : project.Value + 1e-6 >= allowed.Value ? "ATENDE" : "NÃO ATENDE"
        });
    }

    private static void AddMaxInt(List<ReportRow> rows, string item, int? allowed, int project)
    {
        rows.Add(new ReportRow
        {
            Item = item,
            Allowed = allowed.HasValue ? $"máx. {allowed.Value}" : "REVISAR",
            Project = project > 0 ? project.ToString() : "NÃO INFORMADO",
            Status = !allowed.HasValue || project <= 0 ? "REVISAR" : project <= allowed.Value ? "ATENDE" : "NÃO ATENDE"
        });
    }

    private static int FindSideIndex(StudyData data, string term)
    {
        for (int i = 0; i < data.Sides.Count; i++)
            if (Normalize(data.Sides[i].Name).Contains(term)) return i;
        return -1;
    }

    private static double? FindSideSetback(StudyData data, string term)
    {
        var values=data.Sides.Where(s=>Normalize(s.Name).Contains(term)).Select(s=>(double?)s.SetbackMeters);
        return values.Any()?values.Min():null;
    }

    private static double? FindMinimumLateralSetback(StudyData data)
    {
        var vals = data.Sides.Where(s => Normalize(s.Name).Contains("lateral")).Select(s => s.SetbackMeters).ToList();
        return vals.Count > 0 ? vals.Min() : null;
    }


    private static string ValueOrDash(double v, string suffix)
        => v > 0 ? $"{v:N2} {suffix}" : "-";

    private static string Normalize(string s)
        => (s ?? "").Trim().ToLowerInvariant()
            .Replace("á", "a").Replace("à", "a").Replace("ã", "a").Replace("â", "a")
            .Replace("é", "e").Replace("ê", "e").Replace("í", "i")
            .Replace("ó", "o").Replace("ô", "o").Replace("õ", "o").Replace("ú", "u").Replace("ç", "c");
}
