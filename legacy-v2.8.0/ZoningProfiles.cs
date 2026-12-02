namespace StruturaTerreno;

internal static partial class ZoningCatalog
{
    private static List<ZoneRule> Imbituva()
    {
        var list = new List<ZoneRule>();
        var specs = new (string Code, string Name, double Basic, double Max, double To, double Tp, int? Floors, double Height, double Area, double Front, double Setback)[]
        {
            ("ZPA", "Zona de preservação ambiental", .10,.20,10,85,1,3,1000,20,5),
            ("ZIS", "Zona industrial e de serviços pesados", .50,2,70,25,3,9,1000,20,5),
            ("ZRC1", "Zona residencial e comercial de baixa densidade", .70,4.90,75,20,7,21,150,8,3),
            ("ZRC2", "Zona residencial e comercial de média densidade", .80,8,85,10,10,30,150,8,3),
            ("SAD", "Setor de alta densidade", .90,10.80,90,5,null,45,150,8,3),
            ("ZEIS", "Zona de especial interesse social", .90,4.5,90,5,5,15,125,6,3)
        };
        foreach (var s in specs)
        {
            var r = Reference("Imbituva - PR", s.Code, s.Name, "Sigla usada como identificador no plugin; confirmar localização no mapa. CA básico e máximo distintos; adicional não concedido automaticamente. Nota (a): até 2 pav. sem abertura dispensados, com abertura 1,50 m; do 3º em diante 1,50 m independente de abertura. Exceções frontais para uso não residencial nas notas (b–f) exigem análise. Conferir faixas não edificáveis e cone aeronáutico.");
            r.BasicFloorAreaRatio = s.Basic; r.MaxFloorAreaRatio = s.Max; r.MaxOccupancyGroundPercent = r.MaxOccupancyOtherPercent = s.To;
            r.MinPermeabilityPercent = s.Tp; r.MaxFloors = s.Floors; r.MaxHeightMeters = s.Height;
            r.MinAreaMiddleSqM = r.MinAreaCornerSqM = s.Area; r.MinFrontageMiddleMeters = r.MinFrontageCornerMeters = s.Front; r.FrontSetbackMeters = s.Setback;
            r.LateralSetbackUpTo2Meters = r.RearSetbackUpTo2Meters = s.Code == "ZPA" ? 5 : 1.5;
            r.LateralSetbackAbove2Meters = r.RearSetbackAbove2Meters = s.Code == "ZPA" ? 5 : 1.5;
            r.LateralNoOpeningExemptUpTo2 = r.RearNoOpeningExemptUpTo2 = s.Code != "ZPA";
            r.VerificationStatus = "Tabela 1 conferida; usos, exceções e potencial adicional pendentes";
            if (s.Code == "SAD") r.Notes += " A tabela publicada apresenta 45,00 m e 5 pavimentos, aparente inconsistência. Não se inferiu 15 pavimentos; confirmar por escrito na Prefeitura.";
            list.Add(r);
        }
        foreach (var code in new[] { "ZUR", "ZCA", "ZUI" }) list.Add(Reference("Imbituva - PR", code, "Zoneamento rural — " + code, "Lei 1.206/2007; tabela e mapa rurais não confirmados nesta revisão."));
        return list;
    }
    private static List<ZoneRule> RioAzul()
    {
        var list = new List<ZoneRule>();
        foreach (var code in new[] { "ZC", "ZR", "ZI", "ZI-T", "ZA", "ZEIS" })
        {
            string name = code switch { "ZC" => "Zona Central", "ZR" => "Zona Residencial", "ZI" => "Zona Industrial", "ZI-T" => "Zona Industrial de Transição", "ZA" => "Zona Agrícola", _ => "Zona Especial de Interesse Social" };
            var r = Reference("Rio Azul - PR", code, name, "Selecione a linha do uso do Anexo I. APP e áreas consolidadas são condicionantes adicionais. ZR, esquina até 200 m²: exceção da Lei 1.303/2026 condicionada à regularidade do lote e identificação de cada testada.");
            if (code == "ZEIS") { list.Add(r); continue; }
            void Add(string id, string use, double ca, double? to, double? tp, double front, bool conditional = false)
            {
                var p = Reference("Rio Azul - PR", code + ":" + id, name + " — " + use, r.Notes);
                p.BasicFloorAreaRatio = 1; p.MaxFloorAreaRatio = ca; p.MaxFloors = code == "ZC" ? 8 : 2;
                p.MaxOccupancyGroundPercent = p.MaxOccupancyOtherPercent = to; p.MinPermeabilityPercent = tp; p.FrontSetbackMeters = front;
                p.LateralSetbackUpTo2Meters = p.RearSetbackUpTo2Meters = code == "ZA" ? 5 : 1.5;
                p.LateralSetbackAbove2Meters = p.RearSetbackAbove2Meters = code == "ZA" ? null : 1.5;
                p.LateralNoOpeningExemptUpTo2 = p.RearNoOpeningExemptUpTo2 = code != "ZA"; p.NoOpeningExemptionMaxFloors = code == "ZC" ? 8 : 2;
                p.MinFrontageMiddleMeters = code switch { "ZI" => 20, "ZI-T" => 12, "ZA" => null, _ => 8 };
                p.MinFrontageCornerMeters = code switch { "ZI" => 24, "ZI-T" => 12, "ZA" => null, _ => 10 };
                p.MinAreaMiddleSqM = code switch { "ZI" => 1000, "ZI-T" => 500, "ZA" => null, _ => 125 };
                p.MinAreaCornerSqM = code switch { "ZI" => 1200, "ZI-T" => 500, "ZA" => null, _ => 125 };
                if (id == "HIS") { p.MinFrontageMiddleMeters = code == "ZR" ? 6 : 8; p.MinFrontageCornerMeters = code == "ZR" ? 8 : 10; p.MinAreaMiddleSqM = p.MinAreaCornerSqM = 125; }
                Confirm(p); p.RequiresManualReview = conditional; p.SpecialRule = conditional;
                if (code == "ZC") p.Notes += " CA adicional da nota (1) depende de legislação específica de outorga. Usar CA básico 1 sem autorização documentada.";
                r.UseProfiles.Add(new ZoneUseProfile { Id = id, Name = use, Rule = p });
            }
            if (code == "ZC")
            {
                Add("UNI", "Habitação unifamiliar",2,80,10,0);
                Add("SERIE", "Habitação unifamiliar em série (até 2 unidades)",2,80,10,0,true);
                Add("HIS", "Habitação de interesse social",2,80,10,0,true);
                Add("COL", "Habitação coletiva ou transitória",4,80,null,0,true);
                Add("COM", "Comércio/serviços centrais e vicinais; escritórios",4,80,null,0,true);
                Add("COMUNIT", "Comunitário (porte básico 300 m²)",1,80,10,0,true);
            }
            else if (code == "ZR")
            {
                Add("UNI", "Habitação unifamiliar",1,80,10,4);
                Add("SERIE", "Habitação unifamiliar em série",1,80,10,4,true);
                Add("HIS", "Habitação de interesse social",1,80,10,3,true);
                Add("CONJ", "Conjunto habitacional",1,null,null,4,true);
                Add("COM", "Comércio/serviços de bairro e vicinais",1,80,null,0,true);
                Add("IND", "Indústria tipo 1 / comércio geral e escritórios permissíveis",1,null,10,0,true);
                Add("COMUNIT", "Comunitário: saúde, lazer, ensino e culto",1,80,10,0,true);
            }
            else if (code == "ZI") { Add("IND", "Indústrias não poluentes/nocivas/perigosas",1,80,null,10,true); Add("COM", "Comércio e serviços setoriais (permissível)",1,80,null,10,true); }
            else if (code == "ZI-T")
            {
                Add("UNI", "Habitação unifamiliar",1,80,null,4);
                Add("SERIE", "Habitação unifamiliar em série",1,80,null,4,true);
                Add("HIS", "Habitação de interesse social",1,80,null,4,true);
                Add("IND", "Indústria tipo 1",1,80,null,4,true);
                Add("IND-GERAL", "Indústrias em geral e comércio/serviços setoriais (permissível)",1,80,null,4,true);
            }
            else { Add("RURAL", "Residência vinculada à propriedade rural",1,10,null,15,true); Add("TRANS", "Habitação transitória (permissível)",1,10,null,15,true); Add("AGRO", "Atividades extrativistas, silviagropastoris e hortifrutigranjeiras",1,10,null,15,true); Add("COMUNIT", "Comunitário, matadouros, frigoríficos e curtumes (permissível)",1,10,null,15,true); }
            if (code is "ZC" or "ZI" or "ZI-T" or "ZA") Add("POSTO", "Posto de combustíveis (uso permissível)",1,code == "ZA" ? 10 : 80,code == "ZA" ? null : 10,code == "ZA" ? 5 : code == "ZI" ? 10 : code == "ZI-T" ? 4 : 0,true);
            list.Add(r);
        }
        return list;
    }
}
