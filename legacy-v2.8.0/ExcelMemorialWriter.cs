using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;

namespace StruturaTerreno;

internal static class ExcelMemorialWriter
{
    private static readonly XNamespace Ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    public static void Write(string path,StudyData data,ZoneRule rule,MunicipalityAnalysis analysis)
    {
        MunicipalityEngine.ValidateProject(data);
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            using(var template=typeof(ExcelMemorialWriter).Assembly.GetManifestResourceStream("StruturaTerreno.MemorialTemplate.xlsx") ?? throw new InvalidOperationException("Modelo do memorial Excel não encontrado na DLL."))
            using(var file=File.Create(temp)) template.CopyTo(file);
            using(var zip=ZipFile.Open(temp,ZipArchiveMode.Update))
            {
                var sheets=Enumerable.Range(1,5).Select(n=>Read(zip,$"xl/worksheets/sheet{n}.xml")).ToArray();
                WriteData(sheets[4],data,rule,analysis);
                WriteTerrain(sheets[3],data,analysis);
                WriteFloors(sheets[2],data,analysis);
                WriteMemorial(sheets[0],data,rule,analysis);
                WriteChecks(sheets[1],data,rule,analysis);
                HideColumns(sheets[3],10);HideColumns(sheets[1],9);
                for(int i=0;i<5;i++)
                {
                    PrintSettings(sheets[i],i==3?"A1:M"+Math.Max(10,data.Sides.Count+8):i==1?"A1:I"+(analysis.Rows.Count+6):i==2?"A1:J"+Math.Max(10,data.Municipality.FloorAreas.Count+7):i==4?"A1:H42":"A1:E45");
                    Replace(zip,$"xl/worksheets/sheet{i+1}.xml",sheets[i]);
                }
                var book=Read(zip,"xl/workbook.xml");
                var names=book.Root!.Element(Ns+"definedNames");
                if(names==null){names=new XElement(Ns+"definedNames");book.Root.Element(Ns+"sheets")!.AddAfterSelf(names);}
                foreach(var name in names.Elements(Ns+"definedName").Where(x=>(string?)x.Attribute("name")=="_xlnm.Print_Area").ToList())name.Remove();
                string[] tabs={"Memorial","Conferencia","Pavimentos","Terreno","Dados"};
                string[] ends={"E45","H"+(analysis.Rows.Count+5),"J"+Math.Max(8,data.Municipality.FloorAreas.Count+5),"I"+Math.Max(11,data.Sides.Count+7),"H42"};
                for(int i=0;i<5;i++)names.Add(new XElement(Ns+"definedName",new XAttribute("name","_xlnm.Print_Area"),new XAttribute("localSheetId",i),$"'{tabs[i]}'!$A$1:${new string(ends[i].TakeWhile(char.IsLetter).ToArray())}${new string(ends[i].Where(char.IsDigit).ToArray())}"));
                book.Root!.Element(Ns+"calcPr")?.Remove();
                book.Root.Add(new XElement(Ns+"calcPr",new XAttribute("calcId","191029"),new XAttribute("calcMode","auto"),new XAttribute("fullCalcOnLoad","1"),new XAttribute("forceFullCalc","1")));
                Replace(zip,"xl/workbook.xml",book);
            }
            File.Move(temp,path,true);
        }
        finally { if(File.Exists(temp)) File.Delete(temp); }
    }
    private static XDocument Read(ZipArchive zip,string name){using var s=zip.GetEntry(name)!.Open();return XDocument.Load(s);}
    private static void Replace(ZipArchive zip,string name,XDocument doc){zip.GetEntry(name)?.Delete();using var s=zip.CreateEntry(name,CompressionLevel.Optimal).Open();doc.Save(s);}
    private static XElement Cell(XDocument sheet,string address)
    {
        int rowNumber=int.Parse(new string(address.Where(char.IsDigit).ToArray()),Inv);
        var data=sheet.Root!.Element(Ns+"sheetData")!;
        var row=data.Elements(Ns+"row").FirstOrDefault(r=>(int?)r.Attribute("r")==rowNumber);
        if(row==null)
        {
            row=new XElement(Ns+"row",new XAttribute("r",rowNumber));
            var next=data.Elements(Ns+"row").FirstOrDefault(r=>(int)r.Attribute("r")!>rowNumber);
            if(next!=null)next.AddBeforeSelf(row);else data.Add(row);
        }
        var cell=row.Elements(Ns+"c").FirstOrDefault(c=>(string?)c.Attribute("r")==address);
        if(cell==null)
        {
            cell=new XElement(Ns+"c",new XAttribute("r",address));
            var next=row.Elements(Ns+"c").FirstOrDefault(c=>Column((string)c.Attribute("r")!)>Column(address));
            if(next!=null)next.AddBeforeSelf(cell);else row.Add(cell);
        }
        return cell;
    }
    private static int Column(string address){int n=0;foreach(char c in address.TakeWhile(char.IsLetter))n=n*26+c-'A'+1;return n;}
    private static void Set(XDocument sheet,string address,object? value)
    {
        var c=Cell(sheet,address);c.RemoveNodes();c.Attribute("t")?.Remove();
        if(value==null)return;
        if(value is bool b){c.SetAttributeValue("t","b");c.Add(new XElement(Ns+"v",b?"1":"0"));}
        else if(value is double or int or long){c.Add(new XElement(Ns+"v",Convert.ToString(value,Inv)));}
        else {c.SetAttributeValue("t","inlineStr");c.Add(new XElement(Ns+"is",new XElement(Ns+"t",new XAttribute(XNamespace.Xml+"space","preserve"),Convert.ToString(value,Inv))));}
    }
    private static void Formula(XDocument sheet,string address,string formula,object? cache)
    {
        var c=Cell(sheet,address);c.RemoveNodes();c.Attribute("t")?.Remove();c.Add(new XElement(Ns+"f",formula.TrimStart('=')));
        if(cache is string || cache==null)c.SetAttributeValue("t","str");
        c.Add(new XElement(Ns+"v",cache==null?"":Convert.ToString(cache,Inv)));
    }
    private static void CopyRow(XDocument sheet,int source,int target,int columns)
    {
        if(target==source)return;
        for(int n=0;n<columns;n++)
        {
            string col=((char)('A'+n)).ToString();var from=Cell(sheet,col+source);var to=Cell(sheet,col+target);
            if(from.Attribute("s")!=null)to.SetAttributeValue("s",(string)from.Attribute("s")!);
        }
        var row=Cell(sheet,"A"+target).Parent!;var template=Cell(sheet,"A"+source).Parent!;
        foreach(string attr in new[]{"ht","customHeight"})if(template.Attribute(attr)!=null)row.SetAttributeValue(attr,(string)template.Attribute(attr)!);
    }
    private static string NumberOrBlank(string reference)=>$"IF(ISNUMBER({reference}),{reference},\"\")";

    private static void WriteData(XDocument s,StudyData d,ZoneRule r,MunicipalityAnalysis a)
    {
        var p=d.Municipality;
        var values=new (int Row,string Label,object? Value,string Unit)[]
        {
            (5,"Município",p.City,""),(6,"Zoneamento",r.Code,""),(7,"Descrição",r.Name,""),(8,"Uso declarado",p.Use,""),(9,"Endereço",p.Address,""),(10,"Proprietário",p.Owner,""),
            (11,"Responsável técnico",p.TechnicalResponsibleName,""),(12,"Registro",$"{p.TechnicalResponsibleCouncil}/{p.TechnicalResponsibleState} {p.TechnicalResponsibleRegistration}",""),(13,"ART/RRT/TRT",$"{p.TechnicalResponsibilityType} {p.TechnicalResponsibilityNumber}",""),(14,"Emitido em",DateTime.Now.ToString("dd/MM/yyyy HH:mm"),""),
            (16,"Área construída total",p.BuiltAreaSqM,"m²"),(17,"Área computável para CA",p.ComputableAreaSqM,"m²"),(18,"Projeção no térreo",p.ProjectionAreaSqM>0?p.ProjectionAreaSqM:null,"m²"),
            (19,"Maior projeção superior",p.FloorAreas.Any(f=>f.Number>=r.UpperOccupancyStartFloor)?p.FloorAreas.Where(f=>f.Number>=r.UpperOccupancyStartFloor).Max(f=>f.ProjectionAreaSqM):p.UpperProjectionAreaSqM,"m²"),
            (20,"Área permeável",p.PermeableAreaProvided||p.PermeableAreaSqM>0?p.PermeableAreaSqM:null,"m²"),(21,"Área impermeabilizada",p.ImpermeableAreaProvided||p.ImpermeableAreaSqM>0?p.ImpermeableAreaSqM:null,"m²"),
            (22,"Pavimentos",p.Floors,"pav."),(23,"Altura da edificação",p.BuildingHeightMeters>0?p.BuildingHeightMeters:null,"m"),(24,"Altura típica de pavimento",p.TypicalFloorHeightMeters,"m"),
            (25,"Vagas declaradas",p.ParkingSpaces,"vagas"),(26,"Retenção de água declarada",p.WaterRetentionVolumeM3,"m³"),(27,"Recreação declarada",p.RecreationAreaSqM,"m²"),
            (28,"Largura da via",p.RoadWidthMeters,"m"),(29,"Largura do passeio",p.SidewalkWidthMeters,"m"),(30,"Guia rebaixada",p.LoweredCurbWidthMeters,"m"),
            (31,"Inclinação mínima do passeio",p.SidewalkSlopeMinPercent,"%"),(32,"Inclinação máxima do passeio",p.SidewalkSlopeMaxPercent,"%"),(33,"Desnível mínimo do passeio",p.SidewalkLevelMinMeters,"m"),(34,"Desnível máximo do passeio",p.SidewalkLevelMaxMeters,"m"),
            (35,"Posição do lote",p.LotPosition,""),(36,"Documento de potencial adicional",p.PotentialAuthorization,""),(37,"Observações do projeto",p.Notes,""),(38,"Perfil de uso selecionado",p.UseProfile,""),(39,"Aberturas laterais",p.HasLateralOpenings,""),(40,"Aberturas de fundos",p.HasRearOpenings,""),(41,"CA autorizado no documento",p.AuthorizedFloorAreaRatio,""),(42,"Pavimentos autorizados",p.AuthorizedFloors,"pav.")
        };
        foreach(var v in values){Set(s,"A"+v.Row,v.Label);Set(s,"B"+v.Row,v.Value);Set(s,"C"+v.Row,v.Unit);}
        if(p.FloorAreas.Count>0)
        {
            var floors=p.FloorAreas.OrderBy(f=>f.Number).ToList();int last=floors.Count+5;
            Formula(s,"B16",$"SUM(Pavimentos!C6:C{last})",p.BuiltAreaSqM);
            Formula(s,"B17",$"SUM(Pavimentos!D6:D{last})",p.ComputableAreaSqM);
            Formula(s,"B18",$"Pavimentos!F{floors.FindIndex(f=>f.Number==1)+6}",p.ProjectionAreaSqM);
            int start=floors.FindIndex(f=>f.Number>=r.UpperOccupancyStartFloor);
            if(start>=0)Formula(s,"B19",$"MAX(Pavimentos!F{start+6}:F{last})",floors.Skip(start).Max(f=>f.ProjectionAreaSqM));
        }
        bool corner=p.LotPosition.Contains("Esquina",StringComparison.OrdinalIgnoreCase);
        var limits=new (int Row,string Label,object? Value,string Unit)[]
        {
            (5,"Área mínima do lote",corner?r.MinAreaCornerSqM:r.MinAreaMiddleSqM,"m²"),(6,"Testada mínima",corner?r.MinFrontageCornerMeters:r.MinFrontageMiddleMeters,"m"),
            (7,"CA básico",r.BasicFloorAreaRatio,""),(8,"CA máximo condicionado",r.MaxFloorAreaRatio,""),(9,"CA adotado no cálculo",MunicipalityEngine.AllowedCA(r,p),""),
            (10,"TO térreo máxima",r.MaxOccupancyGroundPercent/100,"fração"),(11,"TO superiores máxima",r.MaxOccupancyOtherPercent/100,"fração"),(12,"TP mínima",r.MinPermeabilityPercent/100,"fração"),
            (13,"Pavimentos máximos",r.MaxFloors,"pav."),(14,"Altura máxima",r.MaxHeightMeters,"m"),(15,"Frente de referência",MunicipalityEngine.EffectiveFrontSetback(r,p.Floors),"m"),(16,"Lateral de referência",MunicipalityEngine.EffectiveLateralSetback(r,p),"m"),(17,"Fundos de referência",MunicipalityEngine.EffectiveRearSetback(r,p),"m"),
            (18,"Primeiro pav. TO superior",r.UpperOccupancyStartFloor,"pav."),(19,"Regra exige revisão",r.RequiresManualReview,""),(20,"Método de afastamento",r.SetbackMethod,""),(21,"Fonte consultada",r.SourceUrl,""),(22,"Base legal",r.LegalReference,""),(23,"Pesquisa em",r.CheckedOn,""),(24,"Situação da fonte",r.VerificationStatus,""),(25,"Observações legais",r.Notes,""),(26,"Configuração local",r.IsUserOverride,""),
            (28,"Lateral até 2 pavimentos",r.LateralSetbackUpTo2Meters,"m"),(29,"Lateral acima de 2",r.LateralSetbackAbove2Meters,"m"),(30,"Fundos até 2 pavimentos",r.RearSetbackUpTo2Meters,"m"),(31,"Fundos acima de 2",r.RearSetbackAbove2Meters,"m"),(32,"Dispensa lateral sem abertura",r.LateralNoOpeningExemptUpTo2,""),(33,"Dispensa fundos sem abertura",r.RearNoOpeningExemptUpTo2,""),(34,"Limite da dispensa",r.NoOpeningExemptionMaxFloors,"pav."),(35,"Frente padrão",r.FrontSetbackMeters,"m"),(36,"Pavimentos básicos",r.BasicFloors,"pav."),(37,"Pavimentos máximos condicionados",r.MaxFloors,"pav.")
        };
        foreach(var v in limits){Set(s,"E"+v.Row,v.Label);Set(s,"F"+v.Row,v.Value);Set(s,"G"+v.Row,v.Unit);}
        Set(s,"H21","Fonte dos parâmetros cadastrados. Campos vazios não significam dispensa.");
        Formula(s,"F9","IF(AND(B36<>\"\",ISNUMBER(B41)),B41,IF(ISNUMBER(F7),F7,IF(ISNUMBER(F8),F8,\"\")))",MunicipalityEngine.AllowedCA(r,p));
        Formula(s,"F13","IF(AND(B36<>\"\",ISNUMBER(B42)),B42,IF(ISNUMBER(F36),F36,IF(ISNUMBER(F37),F37,\"\")))",MunicipalityEngine.AllowedFloors(r,p));
        foreach(int row in new[]{7,9,11,12,13,36,37,38})FitText(s,"B"+row,42);
        foreach(int row in new[]{21,22,24,25})FitText(s,"F"+row,48);
    }
    private static void WriteTerrain(XDocument s,StudyData d,MunicipalityAnalysis a)
    {
        int count=d.BasePolygonFeet.Count,last=count+7;var origin=d.BasePolygonFeet[0];Set(s,"F4",count);
        for(int i=0;i<count;i++)
        {
            int row=i+8,next=i==count-1?8:row+1;CopyRow(s,8,row,13);var p=d.BasePolygonFeet[i];var q=d.BasePolygonFeet[(i+1)%count];
            double x=(p.X-origin.X)*.3048,y=(p.Y-origin.Y)*.3048,nx=(q.X-origin.X)*.3048,ny=(q.Y-origin.Y)*.3048;
            string name=d.Sides[i].Name.ToLowerInvariant();string role=name.Contains("frente")?"Frente":name.Contains("fundo")?"Fundos":name.Contains("lateral")?"Lateral":"Não classificado";
            Set(s,"A"+row,i+1);Set(s,"B"+row,x);Set(s,"C"+row,y);Formula(s,"D"+row,"B"+next,nx);Formula(s,"E"+row,"C"+next,ny);
            Formula(s,"F"+row,$"B{row}*E{row}-D{row}*C{row}",x*ny-nx*y);Formula(s,"G"+row,$"SQRT((D{row}-B{row})^2+(E{row}-C{row})^2)",UrbanGeometry.Length(p,q));Set(s,"H"+row,role);Set(s,"I"+row,d.Sides[i].SetbackMeters);
            Formula(s,"J"+row,$"IF(H{row}=\"Frente\",G{row},1E99)",role=="Frente"?UrbanGeometry.Length(p,q):1e99);
            foreach(var pair in new[]{("K","Frente"),("L","Lateral"),("M","Fundos")}) Formula(s,pair.Item1+row,$"IF(H{row}=\"{pair.Item2}\",I{row},1E99)",role==pair.Item2?d.Sides[i].SetbackMeters:1e99);
        }
        Formula(s,"H4",$"ABS(SUM(F8:F{last}))/2",a.TerrainAreaSqM);Formula(s,"I4",$"SUM(G8:G{last})",a.PerimeterMeters);
        Formula(s,"J4",$"IF(COUNTIF(H8:H{last},\"Frente\")=0,\"\",MIN(J8:J{last}))",a.HasFrontageData?a.FrontageMeters:null);
        foreach(var pair in new[]{("K","Frente"),("L","Lateral"),("M","Fundos")})
        {var vals=d.Sides.Where(v=>v.Name.Contains(pair.Item2=="Fundos"?"fundo":pair.Item2,StringComparison.OrdinalIgnoreCase)).Select(v=>(double?)v.SetbackMeters);Formula(s,pair.Item1+"4",$"IF(COUNTIF(H8:H{last},\"{pair.Item2}\")=0,\"\",MIN({pair.Item1}8:{pair.Item1}{last}))",vals.Any()?vals.Min():null);}
        s.Root!.Element(Ns+"dimension")?.SetAttributeValue("ref","A1:M"+last);
    }
    private static void WriteFloors(XDocument s,StudyData d,MunicipalityAnalysis a)
    {
        var floors=d.Municipality.FloorAreas.OrderBy(f=>f.Number).ToList();
        if(floors.Count==0){Set(s,"A6","Detalhamento não informado. Preencha no plugin para conferir cada pavimento.");return;}
        for(int i=0;i<floors.Count;i++)
        {
            int n=i+6;CopyRow(s,6,n,10);var f=floors[i];Set(s,"A"+n,f.Number);Set(s,"B"+n,f.Description);Set(s,"C"+n,f.BuiltAreaSqM);Set(s,"D"+n,f.ComputableAreaSqM);
            Formula(s,"E"+n,$"C{n}-D{n}",f.BuiltAreaSqM-f.ComputableAreaSqM);Set(s,"F"+n,f.ProjectionAreaSqM);Formula(s,"G"+n,$"IF(Memorial!C7>0,F{n}/Memorial!C7,\"\")",f.ProjectionAreaSqM/a.TerrainAreaSqM);Set(s,"H"+n,f.FrontSetbackMeters);Set(s,"I"+n,f.LateralSetbackMeters);Set(s,"J"+n,f.RearSetbackMeters);
        }
        s.Root!.Element(Ns+"dimension")?.SetAttributeValue("ref","A1:J"+(floors.Count+6));
    }
    private static void WriteMemorial(XDocument s,StudyData d,ZoneRule r,MunicipalityAnalysis a)
    {
        var p=d.Municipality;
        Formula(s,"A4","Dados!B5&\" — \"&Dados!B6",p.City+" — "+r.Code);
        var formulas=new (int Row,string Formula,object? Cache,string Unit,string Method)[]
        {
            (7,"Terreno!H4",a.TerrainAreaSqM,"m²","Área horizontal pelo método de Gauss, demonstrado na aba Terreno."),
            (8,"Terreno!I4",a.PerimeterMeters,"m","Soma das distâncias horizontais entre vértices consecutivos."),
            (9,NumberOrBlank("Terreno!J4"),a.HasFrontageData?a.FrontageMeters:null,"m","Menor segmento marcado Frente; testadas compostas exigem revisão."),
            (10,"Dados!B16",p.BuiltAreaSqM,"m²","Área construída total declarada, incluindo parcelas não computáveis."),
            (11,NumberOrBlank("Dados!B17"),p.ComputableAreaSqM,"m²","Área computável declarada conforme exclusões legais aplicáveis."),
            (12,NumberOrBlank("Dados!B18"),p.ProjectionAreaSqM>0?p.ProjectionAreaSqM:null,"m²","Projeção declarada para verificação da ocupação do térreo."),
            (13,"IF(AND(ISNUMBER(C12),C7>0),C12/C7,\"\")",p.ProjectionAreaSqM>0?a.OccupancyProjectPercent/100:null,"%","TO = projeção no térreo / área do terreno."),
            (14,"IF(AND(ISNUMBER(C11),C7>0),C11/C7,\"\")",p.ComputableAreaSqM.HasValue?a.FloorAreaRatioProject:null,"","CA = área computável / área do terreno."),
            (15,"IF(ISNUMBER(Dados!B20),Dados!B20,IF(ISNUMBER(Dados!B21),C7-Dados!B21,\"\"))",a.HasPermeabilityData?a.EffectivePermeableAreaSqM:null,"m²","Área permeável declarada; se ausente, terreno menos impermeabilizada."),
            (16,"IF(AND(ISNUMBER(C15),C7>0),C15/C7,\"\")",a.HasPermeabilityData?a.PermeabilityProjectPercent/100:null,"%","TP = área permeável / área do terreno."),
            (17,"IF(ISNUMBER(Dados!B21),Dados!B21,IF(ISNUMBER(C15),C7-C15,\"\"))",a.HasPermeabilityData?areaImp(a):null,"m²","Área impermeabilizada declarada; se ausente, terreno menos permeável."),
            (18,NumberOrBlank("Dados!B19"),p.FloorAreas.Any(f=>f.Number>=r.UpperOccupancyStartFloor)?p.FloorAreas.Where(f=>f.Number>=r.UpperOccupancyStartFloor).Max(f=>f.ProjectionAreaSqM):p.UpperProjectionAreaSqM,"m²","Maior projeção entre pavimentos sujeitos à TO superior."),
            (19,"IF(AND(ISNUMBER(C18),C7>0),C18/C7,\"\")",null,"%","TO superior = maior projeção superior / área do terreno."),
            (20,"IF(ISNUMBER(Dados!F9),Dados!F9*C7,\"\")",MunicipalityEngine.AllowedCA(r,p)*a.TerrainAreaSqM,"m²","Área computável permitida = CA adotado × área do terreno."),
            (21,"IF(ISNUMBER(Dados!F10),Dados!F10*C7,\"\")",r.MaxOccupancyGroundPercent*a.TerrainAreaSqM/100,"m²","Projeção máxima pela TO = taxa máxima × área do terreno."),
            (22,"IF(ISNUMBER(Dados!F12),Dados!F12*C7,\"\")",r.MinPermeabilityPercent*a.TerrainAreaSqM/100,"m²","Área permeável mínima = taxa mínima × área do terreno."),
            (23,"IF(ISNUMBER(C12),C7-C12,\"\")",p.ProjectionAreaSqM>0?a.TerrainAreaSqM-p.ProjectionAreaSqM:null,"m²","Área livre de projeção = terreno − projeção. Não equivale à permeável."),
            (24,"IF(ISNUMBER(C11),C10-C11,\"\")",p.ComputableAreaSqM.HasValue?p.BuiltAreaSqM-p.ComputableAreaSqM:null,"m²","Área não computável = construída total − computável; justificar exclusões.")
        };
        foreach(var f in formulas){Formula(s,"C"+f.Row,f.Formula,f.Cache);Set(s,"D"+f.Row,f.Unit=="%"?"":f.Unit);Set(s,"E"+f.Row,f.Method);}
        double? upper=p.FloorAreas.Any(f=>f.Number>=r.UpperOccupancyStartFloor)?p.FloorAreas.Where(f=>f.Number>=r.UpperOccupancyStartFloor).Max(f=>f.ProjectionAreaSqM):p.UpperProjectionAreaSqM;
        Formula(s,"C19","IF(AND(ISNUMBER(C18),C7>0),C18/C7,\"\")",upper/a.TerrainAreaSqM);
        int last=a.Rows.Count+5;
        Formula(s,"C27",$"IF(COUNTIF(Conferencia!H6:H{last},\"NÃO ATENDE\")>0,\"HÁ NÃO CONFORMIDADES\",IF(COUNTIF(Conferencia!H6:H{last},\"REVISAR\")>0,\"HÁ ITENS A REVISAR\",\"PARÂMETROS CONFERIDOS\"))",a.Rows.Any(x=>x.Status=="NÃO ATENDE")?"HÁ NÃO CONFORMIDADES":"HÁ ITENS A REVISAR");
        Formula(s,"C30","IF(OR(C7<=0,C10<0,AND(ISNUMBER(Dados!B41),OR(Dados!B36=\"\",NOT(ISNUMBER(Dados!F8)),Dados!B41<0,Dados!B41>Dados!F8)),AND(ISNUMBER(Dados!B42),OR(Dados!B36=\"\",NOT(ISNUMBER(Dados!F37)),Dados!B42<1,Dados!B42>Dados!F37)),AND(ISNUMBER(C11),OR(C11<0,C11>C10+0.01)),AND(ISNUMBER(C12),OR(C12<0,C12>C7+0.01)),AND(ISNUMBER(C15),OR(C15<0,C15>C7+0.01)),AND(ISNUMBER(C17),OR(C17<0,C17>C7+0.01)),AND(ISNUMBER(Dados!B20),ISNUMBER(Dados!B21),ABS(Dados!B20+Dados!B21-C7)>0.01),AND(ISNUMBER(C15),ISNUMBER(C12),C15+C12>C7+0.01)),\"REVISAR\",\"CONSISTENTE\")",a.Warnings.Any(x=>x.StartsWith("Áreas inconsistentes"))?"REVISAR":"CONSISTENTE");
        Set(s,"E34",r.LegalReference);Set(s,"E36",r.VerificationStatus);Set(s,"E38","A conferência não valida automaticamente uso, mapa, APP, estacionamento, drenagem, acessibilidade ou incêndio.");
        Set(s,"E40","Ver os dados e a fonte legal na aba Dados. Condições especiais estão na Conferencia.");
        foreach(int row in new[]{34,36,38,40})FitText(s,"E"+row,66);
    }
    private static double areaImp(MunicipalityAnalysis a)=>a.TerrainAreaSqM*a.ImpermeabilityProjectPercent/100;
    private static void WriteChecks(XDocument s,StudyData d,ZoneRule rule,MunicipalityAnalysis a)
    {
        var mapping=new Dictionary<string,(string Value,string Limit)>
        {
            ["Área mínima do lote"]=("Memorial!C7","Dados!F5"),["Testada mínima"]=("Memorial!C9","Dados!F6"),["Número de pavimentos"]=("Dados!B22","Dados!F13"),["Altura da edificação"]=("Dados!B23","Dados!F14"),
            ["Coeficiente de aproveitamento"]=("Memorial!C14","Dados!F9"),["Taxa de ocupação — térreo"]=("Memorial!C13*100","Dados!F10*100"),["Taxa de ocupação — superiores"]=("Memorial!C19*100","Dados!F11*100"),["Taxa de permeabilidade"]=("Memorial!C16*100","Dados!F12*100"),
            ["Recuo frontal"]=("Terreno!K4","Dados!F15"),["Recuo lateral mínimo"]=("Terreno!L4","Dados!F16"),["Recuo de fundos"]=("Terreno!M4","Dados!F17"),
            ["Área computável máxima"]=("Memorial!C11","Memorial!C20"),["Área de projeção máxima"]=("Memorial!C12","Memorial!C21"),["Área permeável mínima"]=("Memorial!C15","Memorial!C22")
        };
        var floors=d.Municipality.FloorAreas.OrderBy(f=>f.Number).ToList();
        for(int i=0;i<a.Rows.Count;i++)
        {
            int n=i+6;CopyRow(s,6,n,9);var row=a.Rows[i];Set(s,"A"+n,row.Item);Set(s,"B"+n,row.Calculation);Set(s,"D"+n,row.Unit);Set(s,"F"+n,row.Minimum?"mín.":"máx.");Set(s,"I"+n,row.RequiresReview || !row.NumericAllowed.HasValue || row.Status=="INFORMATIVO");
            if(mapping.TryGetValue(row.Item,out var map))
            {
                string guardV=map.Value.Split('*')[0],guardL=map.Limit.Split('*')[0];
                Formula(s,"C"+n,$"IF(ISNUMBER({guardV}),{map.Value},\"\")",row.NumericProject);
                if(row.NumericAllowed.HasValue)Formula(s,"E"+n,$"IF(ISNUMBER({guardL}),{map.Limit},\"\")",row.NumericAllowed);else Set(s,"E"+n,null);
            }
            else
            {
                Set(s,"C"+n,row.NumericProject);Set(s,"E"+n,row.NumericAllowed);
                for(int f=0;f<floors.Count;f++)
                {
                    int fn=f+6;string prefix=$"P{floors[f].Number} — "; if(!row.Item.StartsWith(prefix))continue;
                    string col=row.Item.EndsWith("ocupação")?"G":row.Item.EndsWith("frente")?"H":row.Item.EndsWith("lateral")?"I":"J";
                    string src=$"Pavimentos!{col}{fn}";Formula(s,"C"+n,$"IF(ISNUMBER({src}),{src}{(col=="G"?"*100":"")},\"\")",row.NumericProject);
                }
            }
            string compare=row.NumericAllowed.HasValue&&row.NumericProject.HasValue?(row.Minimum?row.NumericProject+1e-6>=row.NumericAllowed:row.NumericProject<=row.NumericAllowed+1e-6)?"DENTRO":"FORA":"PENDENTE";
            Formula(s,"G"+n,$"IF(AND(ISNUMBER(C{n}),ISNUMBER(E{n})),IF(C{n}{(row.Minimum?"+0.000001>=":"<=")}E{n}{(row.Minimum?"":"+0.000001")},\"DENTRO\",\"FORA\"),\"PENDENTE\")",compare);
            Formula(s,"H"+n,$"IF(OR(I{n},G{n}=\"PENDENTE\",Memorial!C30=\"REVISAR\"),\"REVISAR\",IF(G{n}=\"DENTRO\",\"ATENDE\",\"NÃO ATENDE\"))",row.Status);
        }
        foreach(var cf in s.Root!.Elements(Ns+"conditionalFormatting"))cf.SetAttributeValue("sqref","H6:H"+(a.Rows.Count+5));
        s.Root.Element(Ns+"dimension")?.SetAttributeValue("ref","A1:I"+(a.Rows.Count+5));
    }
    private static void PrintSettings(XDocument sheet,string range)
    {
        var root=sheet.Root!;
        foreach(string tag in new[]{"printOptions","pageMargins","pageSetup","headerFooter"})root.Element(Ns+tag)?.Remove();
        root.Add(new XElement(Ns+"printOptions",new XAttribute("horizontalCentered","1")),new XElement(Ns+"pageMargins",new XAttribute("left","0.3"),new XAttribute("right","0.3"),new XAttribute("top","0.4"),new XAttribute("bottom","0.4"),new XAttribute("header","0.15"),new XAttribute("footer","0.15")),new XElement(Ns+"pageSetup",new XAttribute("paperSize","9"),new XAttribute("orientation","landscape"),new XAttribute("fitToWidth","1"),new XAttribute("fitToHeight","0")),new XElement(Ns+"headerFooter",new XElement(Ns+"oddFooter","&LSTRUTURA — Memorial urbanístico&R&P / &N")));
        var props=root.Element(Ns+"sheetPr");if(props==null){props=new XElement(Ns+"sheetPr");root.AddFirst(props);}props.Element(Ns+"pageSetUpPr")?.Remove();props.Add(new XElement(Ns+"pageSetUpPr",new XAttribute("fitToPage","1")));
    }
    private static void HideColumns(XDocument sheet,int from)
    {
        var cols=sheet.Root!.Element(Ns+"cols");if(cols==null)return;
        foreach(var col in cols.Elements(Ns+"col").ToList())
        {
            int min=(int)col.Attribute("min")!,max=(int)col.Attribute("max")!;
            if(max<from)continue;
            if(min<from){var hidden=new XElement(col);hidden.SetAttributeValue("min",from);hidden.SetAttributeValue("hidden",1);col.SetAttributeValue("max",from-1);col.AddAfterSelf(hidden);}
            else col.SetAttributeValue("hidden",1);
        }
    }
    private static void FitText(XDocument sheet,string address,int width)
    {
        var c=Cell(sheet,address);int length=c.Value.Length;
        double height=Math.Min(400,Math.Max(30,Math.Ceiling((double)length/width)*15+10));
        var row=c.Parent!;height=Math.Max(height,(double?)row.Attribute("ht")??0);
        row.SetAttributeValue("ht",height.ToString(Inv));row.SetAttributeValue("customHeight","1");
    }
}
