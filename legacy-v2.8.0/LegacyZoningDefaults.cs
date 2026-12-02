namespace StruturaTerreno;
internal static class LegacyZoningDefaults
{
    public static List<ZoneRule> CreateDefaults(string city) => city switch
    {
        "Guarapuava - PR" => CreateGuarapuavaDefaults(),
        "Rio Azul - PR" => CreateRioAzulDefaults(),
        "Prudentópolis - PR" => CreatePrudentopolisDefaults(),
        "Ponta Grossa - PR" => CreatePontaGrossaDefaults(),
        "Imbituva - PR" => CreateImbituvaDefaults(),
        "Rebouças - PR" => CreateReboucasDefaults(),
        _ => CreateIratiDefaults()
    };

    private static ZoneRule Review(string code, string name, string notes) => new()
    {
        Code = code, Name = name, SpecialRule = true, Notes = notes
    };

    public static List<ZoneRule> CreateIratiDefaults() => new()
    {
        new ZoneRule { Code="ZC1", Name="Zona Central 1", MinFrontageMiddleMeters=10, MinAreaMiddleSqM=250, MinFrontageCornerMeters=14, MinAreaCornerSqM=350, MaxFloors=30, MaxFloorAreaRatio=15.0, MaxOccupancyGroundPercent=100, MaxOccupancyOtherPercent=70, MinPermeabilityPercent=0, FrontSetbackMeters=0, LateralSetbackUpTo2Meters=1.5, RearSetbackUpTo2Meters=1.5, LateralNoOpeningExemptUpTo2=true, RearNoOpeningExemptUpTo2=true, SpecialRule=true, Notes="Lei 4.933/2021, Anexo IIA. Térreo/base: TO 100% e recuo frontal dispensado. Do 3º ao 4º pavimento: TO 70% e recuo frontal dispensado; a partir do 5º: recuo frontal 4,00 m. Conferir fórmula específica dos afastamentos." },
        new ZoneRule { Code="ZC2", Name="Zona Central 2", MinFrontageMiddleMeters=10, MinAreaMiddleSqM=250, MinFrontageCornerMeters=14, MinAreaCornerSqM=350, MaxFloors=2, MaxFloorAreaRatio=1.0, MaxOccupancyGroundPercent=70, MaxOccupancyOtherPercent=70, MinPermeabilityPercent=30, FrontSetbackMeters=4, LateralSetbackUpTo2Meters=1.5, RearSetbackUpTo2Meters=1.5, LateralNoOpeningExemptUpTo2=true, RearNoOpeningExemptUpTo2=true, Notes="Sem abertura na divisa lateral/fundos: afastamento dispensado; com abertura: 1,50 m." },
        new ZoneRule { Code="ZI", Name="Zona Industrial", MinFrontageMiddleMeters=40, MinAreaMiddleSqM=2000, MinFrontageCornerMeters=50, MinAreaCornerSqM=2500, MaxFloors=2, MaxFloorAreaRatio=1.0, MaxOccupancyGroundPercent=70, MaxOccupancyOtherPercent=70, MinPermeabilityPercent=30, FrontSetbackMeters=4, LateralSetbackUpTo2Meters=1.5, RearSetbackUpTo2Meters=1.5, LateralNoOpeningExemptUpTo2=true, RearNoOpeningExemptUpTo2=true, Notes="Sem abertura na divisa lateral/fundos: afastamento dispensado; com abertura: 1,50 m." },
        new ZoneRule { Code="ZR1", Name="Zona Residencial 1", MinFrontageMiddleMeters=10, MinAreaMiddleSqM=250, MinFrontageCornerMeters=14, MinAreaCornerSqM=350, MaxFloors=4, MaxFloorAreaRatio=2.4, MaxOccupancyGroundPercent=60, MaxOccupancyOtherPercent=60, MinPermeabilityPercent=40, FrontSetbackMeters=4, LateralSetbackUpTo2Meters=1.5, RearSetbackUpTo2Meters=1.5, LateralNoOpeningExemptUpTo2=true, RearNoOpeningExemptUpTo2=true, SpecialRule=true, Notes="TO 60%. Até 2 pavimentos, sem abertura lateral/fundos: afastamento dispensado; com abertura: 1,50 m. Acima de 2 pavimentos, conferir enquadramento municipal." },
        new ZoneRule { Code="ZR2", Name="Zona Residencial 2", MinFrontageMiddleMeters=10, MinAreaMiddleSqM=250, MinFrontageCornerMeters=14, MinAreaCornerSqM=350, MaxFloors=8, MaxFloorAreaRatio=5.0, MaxOccupancyGroundPercent=70, MaxOccupancyOtherPercent=50, MinPermeabilityPercent=30, FrontSetbackMeters=4, LateralSetbackUpTo2Meters=1.5, LateralSetbackAbove2Meters=3, RearSetbackUpTo2Meters=1.5, RearSetbackAbove2Meters=3, LateralNoOpeningExemptUpTo2=true, RearNoOpeningExemptUpTo2=true, Notes="Térreo: TO 70%; demais pavimentos: TO 50%. Até 2 pavimentos, sem abertura: afastamento dispensado; com abertura: 1,50 m. Acima de 2 pavimentos: 3,00 m." },
        new ZoneRule { Code="ZR3", Name="Zona Residencial 3", MinFrontageMiddleMeters=10, MinAreaMiddleSqM=250, MinFrontageCornerMeters=14, MinAreaCornerSqM=350, MaxFloors=2, MaxFloorAreaRatio=1.0, MaxOccupancyGroundPercent=50, MaxOccupancyOtherPercent=50, MinPermeabilityPercent=50, FrontSetbackMeters=4, LateralSetbackUpTo2Meters=1.5, RearSetbackUpTo2Meters=1.5, LateralNoOpeningExemptUpTo2=true, RearNoOpeningExemptUpTo2=true, Notes="Sem abertura na divisa lateral/fundos: afastamento dispensado; com abertura: 1,50 m." },
        Review("ZPBO", "Zona de Proteção de Bosque Nativo", "Parâmetros especiais de proteção ambiental. Conferir Anexo II da Lei 4.933/2021 e condicionantes ambientais."),
        Review("ZPPA", "Zona de Proteção Paisagística", "Parâmetros especiais de proteção paisagística. Conferir Anexo II da Lei 4.933/2021."),
        Review("ZA", "Zona Agrícola", "Uso rural/agrícola. Dimensão mínima e afastamentos dependem do enquadramento e módulo rural; conferir legislação aplicável."),
        Review("ZCE", "Zona de Cota Especial", "A Lei 4.933/2021 prevê parâmetros especiais; o plugin marca como REVISAR."),
        Review("ECS", "Eixo de Comércio e Serviços", "Aplicam-se os requisitos da zona-base e regras específicas do eixo. Conferir mapa e legislação."),
        Review("ARU", "Área de Restrição de Uso", "Área sujeita a restrições e análise específica. Confirmar mapa, estudos e parecer municipal.")
    };

    public static List<ZoneRule> CreateGuarapuavaDefaults() => new()
    {
        Review("ZCE", "Zona Central Estendida", "Lei Complementar 69/2016 (texto compilado). Zona central de maior adensamento; parâmetros completos variam com vias de adensamento, centros de célula e Anexo II. Lote mínimo nas demais vias: meio de quadra 7 m / 125 m²; esquina 7 m + recuos / 162,50 m². Conferir Anexo II vigente antes da aprovação."),
        Review("ZD", "Zona de Densificação", "LC 69/2016. Parâmetros dependem do Anexo II e das vias/células de planejamento; conferir versão vigente e mapa."),
        Review("ZEC", "Zona de Expansão Controlada", "LC 69/2016. Conferir parâmetros do Anexo II e mapa vigente."),
        Review("ZPBRC", "Zona de Proteção da Bacia do Rio Cascavel", "LC 69/2016. Zona ambiental com regras próprias; verificar Anexo II e condicionantes ambientais."),
        new ZoneRule { Code="ZPBRP-01", Name="Proteção/Recuperação Bacia Rio das Pedras — Área 01", MinFrontageMiddleMeters=10, MinAreaMiddleSqM=360, MaxFloorAreaRatio=0.7, MaxOccupancyGroundPercent=65, MaxOccupancyOtherPercent=65, MinPermeabilityPercent=25, SpecialRule=true, Notes="LC 69/2016, art. 26: uso residencial unifamiliar; rede coletora de esgoto para novos desmembramentos. Conferir mapa e requisitos adicionais." },
        new ZoneRule { Code="ZPBRP-02", Name="Proteção/Recuperação Bacia Rio das Pedras — Área 02", MinFrontageMiddleMeters=12, MinAreaMiddleSqM=800, MaxFloorAreaRatio=0.7, MaxOccupancyGroundPercent=50, MaxOccupancyOtherPercent=50, MinPermeabilityPercent=35, SpecialRule=true, Notes="LC 69/2016, art. 27: residencial unifamiliar; rede coletora de esgoto para novos parcelamentos. Conferir requisitos adicionais." },
        new ZoneRule { Code="ZPBRP-03", Name="Proteção/Recuperação Bacia Rio das Pedras — Área 03", MinFrontageMiddleMeters=10, MinAreaMiddleSqM=450, MaxFloorAreaRatio=2, MaxOccupancyGroundPercent=60, MaxOccupancyOtherPercent=60, MinPermeabilityPercent=25, SpecialRule=true, Notes="LC 69/2016, art. 31. Há exceções para desmembramentos/condomínios; conferir art. 32 e rede de esgoto." },
        new ZoneRule { Code="ZPBRP-04", Name="Proteção/Recuperação Bacia Rio das Pedras — Área 04", MinFrontageMiddleMeters=10, MinAreaMiddleSqM=600, MaxFloorAreaRatio=2, MaxOccupancyGroundPercent=50, MaxOccupancyOtherPercent=50, MinPermeabilityPercent=30, SpecialRule=true, Notes="LC 69/2016, art. 33. Há regras específicas para condomínios e infraestrutura; conferir arts. 34-35." },
        Review("ZE", "Zona Especial", "LC 69/2016. Sobrepõe o zoneamento base e exige análise específica; inclui áreas ambientais, paisagísticas, históricas, interesse público/social e controle de gabarito."),
        Review("ZI", "Zona Industrial", "LC 69/2016. Conferir Anexo II e classificação do sistema viário/usos."),
        Review("ZUR", "Zona Urbana com Características Rurais", "LC 69/2016. Conferir parâmetros específicos e mapa vigente."),
        new ZoneRule { Code="ER-ZRH", Name="Entre Rios — Zona Residencial Histórica", MinFrontageMiddleMeters=15, MinAreaMiddleSqM=1000, MaxFloors=3, MaxFloorAreaRatio=2, MaxOccupancyGroundPercent=66.67, MaxOccupancyOtherPercent=66.67, MinPermeabilityPercent=30, FrontSetbackMeters=5, LateralSetbackUpTo2Meters=2.5, RearSetbackUpTo2Meters=2.5, SpecialRule=true, Notes="LC 246/2025. Tabela do Anexo II. Para 1 pav. sem aberturas há condições especiais para encostar na divisa; conferir observações do quadro." },
        new ZoneRule { Code="ER-ZEC", Name="Entre Rios — Zona de Expansão Controlada", MaxFloors=3, MaxFloorAreaRatio=2, MaxOccupancyGroundPercent=66.67, MaxOccupancyOtherPercent=66.67, MinPermeabilityPercent=25, FrontSetbackMeters=5, LateralSetbackUpTo2Meters=1.5, RearSetbackUpTo2Meters=1.5, LateralNoOpeningExemptUpTo2=true, RearNoOpeningExemptUpTo2=true, Notes="LC 246/2025, Anexo II. Até 3 pavimentos com aproveitamento de sótão; conferir lote mínimo e usos no texto/anexos." },
        new ZoneRule { Code="ER-ZD", Name="Entre Rios — Zona de Densificação", MaxFloors=3, MaxFloorAreaRatio=2, MaxOccupancyGroundPercent=80, MaxOccupancyOtherPercent=80, MinPermeabilityPercent=15, FrontSetbackMeters=3, LateralSetbackUpTo2Meters=1.5, RearSetbackUpTo2Meters=1.5, LateralNoOpeningExemptUpTo2=true, RearNoOpeningExemptUpTo2=true, Notes="LC 246/2025, Anexo II. Até 3 pavimentos com aproveitamento de sótão; conferir demais parâmetros." },
        new ZoneRule { Code="ER-ZI", Name="Entre Rios — Zona Industrial", MaxFloorAreaRatio=2, MinPermeabilityPercent=25, FrontSetbackMeters=5, LateralSetbackUpTo2Meters=2.5, RearSetbackUpTo2Meters=2.5, SpecialRule=true, Notes="LC 246/2025, Anexo II. Taxa de ocupação/número máximo de pavimentos dependem do caso; conferir quadro vigente." },
        Review("ER-ZE", "Entre Rios — Zonas Especiais", "LC 246/2025: parâmetros definidos pela Câmara Técnica do Distrito de Entre Rios para cada caso/protocolo.")
    };

    public static List<ZoneRule> CreateRioAzulDefaults() => new()
    {
        new ZoneRule { Code="ZC", Name="Zona Central", MinFrontageMiddleMeters=8, MinAreaMiddleSqM=125, MinFrontageCornerMeters=10, MinAreaCornerSqM=125, MaxFloors=8, MaxFloorAreaRatio=4, MaxOccupancyGroundPercent=80, MaxOccupancyOtherPercent=80, MinPermeabilityPercent=10, FrontSetbackMeters=0, LateralSetbackUpTo2Meters=1.5, RearSetbackUpTo2Meters=1.5, LateralNoOpeningExemptUpTo2=true, RearNoOpeningExemptUpTo2=true, SpecialRule=true, Notes="Lei 1.286/2025 (vigente), Anexo I. Os índices variam conforme o uso; estes valores representam limites típicos/máximos da tabela da ZC. Conferir a linha do uso específico antes de aprovar." },
        new ZoneRule { Code="ZR", Name="Zona Residencial", MinFrontageMiddleMeters=8, MinAreaMiddleSqM=125, MinFrontageCornerMeters=10, MinAreaCornerSqM=125, MaxFloors=2, MaxFloorAreaRatio=1, MaxOccupancyGroundPercent=80, MaxOccupancyOtherPercent=80, MinPermeabilityPercent=10, FrontSetbackMeters=4, LateralSetbackUpTo2Meters=1.5, RearSetbackUpTo2Meters=1.5, LateralNoOpeningExemptUpTo2=true, RearNoOpeningExemptUpTo2=true, SpecialRule=true, Notes="Lei 1.286/2025, Anexo I. Para usos não residenciais o recuo frontal pode ser facultado; para residencial há linhas com 4,00/3,00 m. Conferir uso e observações da tabela." },
        Review("ZI", "Zona Industrial", "Lei 1.286/2025. Conferir Anexo I vigente para parâmetros por atividade e porte."),
        Review("ZEIS", "Zona Especial de Interesse Social", "Lei 1.286/2025, art. 10: parâmetros podem ser estabelecidos conforme Plano Diretor e regulamentação específica."),
        Review("ZRU", "Zona Rural / usos rurais", "Lei 1.286/2025 regula também solo rural. Aplicar legislação rural/ambiental e parâmetros específicos do Anexo I, conforme o uso."),
        Review("APP", "Áreas consolidadas / APP — análise especial", "Decreto 143/2026 regulamenta o §3º do art. 7º da Lei 1.286/2025 para áreas consolidadas em APP. Exige verificação específica.")
    };

    public static List<ZoneRule> CreatePrudentopolisDefaults() => new()
    {
        new ZoneRule { Code="ZR1", Name="Zona Residencial 1", MinFrontageMiddleMeters=11, MinAreaMiddleSqM=330, MaxFloors=6, MaxFloorAreaRatio=2, MaxOccupancyGroundPercent=60, MaxOccupancyOtherPercent=60, MinPermeabilityPercent=25, FrontSetbackMeters=3, LateralSetbackUpTo2Meters=1.5, RearSetbackUpTo2Meters=1.5, SpecialRule=true, Notes="Lei 2.536/2022, compilada até Lei 2.704/2026. Regras de afastamento lateral/fundos variam com pavimentos e aberturas; conferir Anexo 6 vigente." },
        Review("ZR2", "Zona Residencial 2", "Lei 2.536/2022, versão compilada até 17/06/2026. Densidade média; consultar Anexo 6 para parâmetros vigentes e alterações recentes."),
        Review("SEC", "Setor Especial de Comércio", "Lei 2.536/2022. Setor central consolidado; índices definidos no Anexo 6 vigente."),
        Review("SECSS", "Setor Especial de Comércio e Serviço Setorial", "Lei 2.536/2022. Uso comercial/serviços setoriais; conferir Anexo 6 e sistema viário."),
        Review("ZI", "Zona Industrial", "Lei 2.536/2022. Conferir Anexo 6 e classificação dos usos industriais."),
        Review("SEAV", "Setor Especial de Áreas Verdes", "Lei 2.536/2022. Setor de proteção/áreas verdes; análise ambiental e parâmetros específicos."),
        Review("ZEIS", "Zona Especial de Interesse Social", "Lei 2.536/2022. Parâmetros e enquadramento dependem da área/projeto de interesse social."),
        Review("SEOC", "Setor Especial de Ocupação Consolidada — distritos", "Lei 2.536/2022. Aplicável aos distritos; conferir mapas e parâmetros do Anexo 6."),
        Review("SEUC", "Setor Especial de Urbanização Consolidada", "Macrozoneamento municipal; regras próprias conforme lei e mapas."),
        Review("ZEC", "Zona Especial de Conservação", "Macrozoneamento municipal; proteção ambiental e parâmetros específicos."),
        Review("ZUA1", "Zona de Uso Agrossilvipastoril 1", "Macrozoneamento rural; parâmetros dependem de legislação federal/ambiental e regras locais."),
        Review("ZUA2", "Zona de Uso Agrossilvipastoril 2", "Macrozoneamento rural; parâmetros dependem de legislação federal/ambiental e regras locais."),
        Review("ZEPM3", "Zona Especial de Proteção dos Mananciais", "Macrozoneamento municipal. Exige análise ambiental específica.")
    };

    public static List<ZoneRule> CreatePontaGrossaDefaults() => new()
    {
        Review("ZCH", "Zona do Centro Histórico", "Lei 14.482/2022. Parâmetros definidos no Anexo IV e sujeitos a proteção patrimonial/COMPAC quando aplicável."),
        Review("ZT", "Zona de Transição", "Lei 14.482/2022: média densidade; lei prevê altura básica de 12 pavimentos e máxima de 20, observados índices do Anexo IV e regras vigentes."),
        Review("ZEU1", "Zona de Estruturação Urbana 1", "Lei 14.482/2022. Eixo de maior adensamento/verticalização; conferir Anexo IV, mapas e eventuais alterações."),
        Review("ZEU2", "Zona de Estruturação Urbana 2", "Lei 14.482/2022. Incentiva verticalização em grau inferior à ZEU1; conferir Anexo IV."),
        Review("ZEA", "Zona de Estruturação Ambiental", "Lei 14.482/2022. Exige maiores recuos e permeabilidade; plantio de árvores nativas em no mínimo 10% da área do lote, além dos índices do Anexo IV."),
        Review("ZM1", "Zona Mista 1", "Lei 14.482/2022. Baixa densidade e maior controle ambiental; conferir Anexo IV."),
        Review("ZM2", "Zona Mista 2", "Lei 14.482/2022. Média densidade; conferir Anexo IV."),
        Review("ZM3", "Zona Mista 3", "Lei 14.482/2022. Conferir Anexo IV vigente."),
        Review("ZM4", "Zona Mista 4", "Lei 14.482/2022. Alta densidade e transição no entorno da ZEU1; conferir Anexo IV."),
        Review("ZUC", "Zona de Uso Controlado", "Lei 14.482/2022. Área com forte restrição ambiental e baixíssima densidade; conferir Anexo IV e unidades de conservação."),
        Review("ZI", "Zona Industrial", "Lei 14.482/2022. Destinada a atividades industriais de médio e grande porte; conferir Anexo IV."),
        Review("ZEIS", "Zona Especial de Interesse Social", "Lei 14.482/2022. Regras específicas de interesse social e Anexo IV."),
        Review("ZEL", "Zona Especial de Logística", "Lei 14.482/2022. Conferir Anexo IV e mapa."),
        Review("ZEI", "Zona Especial de Indústria", "Lei 14.482/2022. Conferir Anexo IV e mapa."),
        Review("ZEINS", "Zona Especial Institucional", "Lei 14.482/2022. Conferir Anexo IV e mapa."),
        Review("ZEF", "Zona Especial Ferroviária", "Lei 14.482/2022. Conferir Anexo IV, faixas ferroviárias e condicionantes específicas."),
        Review("ZEPP", "Zona Especial de Preservação Permanente", "Lei 14.482/2022. Proteção ambiental; parâmetros dependem das restrições ambientais."),
        Review("ZEPA", "Zona Especial de Parques", "Lei 14.482/2022. Área destinada à consolidação de parques e instrumentos urbanísticos específicos.")
    };

    public static List<ZoneRule> CreateImbituvaDefaults() => new()
    {
        Review("ZPA", "Zona de Preservação Ambiental", "Lei municipal 1.205/2007 (uso e ocupação do solo urbano) e Plano Diretor. Confirmar versão consolidada e parâmetros vigentes na Prefeitura antes da aprovação."),
        Review("ZIS", "Zona Industrial e de Serviços Pesados", "Lei 1.205/2007. Confirmar parâmetros atuais, alterações posteriores e mapa vigente."),
        Review("ZRC1", "Zona Residencial e Comercial 1", "Lei 1.205/2007. Confirmar tabela de ocupação e alterações posteriores."),
        Review("ZRC2", "Zona Residencial e Comercial 2", "Lei 1.205/2007. Confirmar tabela de ocupação e alterações posteriores."),
        Review("Z5", "Quinta zona urbana — conferir denominação no mapa vigente", "A Lei 1.205/2007 divide o perímetro urbano em cinco zonas. A fonte pública localizada confirma quatro denominações, mas não expõe de forma confiável a quinta; por segurança o plugin exige revisão manual."),
        Review("ZUR", "Zona de Uso Restrito — rural", "Lei 1.206/2007 / mapa de zoneamento rural. Conferir condicionantes ambientais e legislação vigente."),
        Review("ZCA", "Zona de Conservação Ambiental — rural", "Mapa do Plano Diretor/zoneamento rural. Conferir legislação vigente."),
        Review("ZUI", "Zona de Uso Intensivo — rural", "Mapa do Plano Diretor/zoneamento rural. Conferir legislação vigente.")
    };

    public static List<ZoneRule> CreateReboucasDefaults() => new()
    {
        Review("Z0", "Zona de Preservação Ambiental e Uso Restrito", "Zoneamento aprovado pela Lei Municipal 1.255/2008. O Município iniciou revisão do Plano Diretor e disponibilizou documentos de consulta pública em 2025; confirmar se houve nova lei antes de aprovar projeto."),
        Review("Z1", "Zona Urbana de Baixa Densidade", "Lei Municipal 1.255/2008. Conferir tabela de parâmetros e eventual legislação nova da revisão do Plano Diretor."),
        Review("Z2", "Zona Urbana de Média Densidade", "Lei Municipal 1.255/2008. Conferir tabela de parâmetros e eventual legislação nova."),
        Review("Z3", "Zona Urbana de Alta Densidade", "Lei Municipal 1.255/2008. Conferir tabela de parâmetros e eventual legislação nova."),
        Review("ZIS", "Zona de Indústrias Leves e Serviços Pesados", "Lei Municipal 1.255/2008. Conferir parâmetros e mapa vigente."),
        Review("ZIP", "Zona de Indústrias Pesadas", "Lei Municipal 1.255/2008. Conferir parâmetros e mapa vigente."),
        Review("ZEIS", "Zona Especial de Interesse Social", "Lei Municipal 1.255/2008. Conferir parâmetros e delimitação vigente."),
        Review("ZRURAL", "Zona Rural", "Lei Municipal 1.255/2008 / Plano Diretor. Aplicam-se também regras ambientais e rurais específicas.")
    };
}

