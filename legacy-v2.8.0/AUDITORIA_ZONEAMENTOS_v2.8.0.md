# Revisão de zoneamentos e memorial — STRUTURA 2.8.0

Pesquisa realizada em 01/10/2026. Projeto: `D:\STRUTURA PLUGIN\StruturaTerreno_Revit2027_v2.7.1_COMPLETO\StruturaTerrenoRevit2027`.

Foram analisados o catálogo das sete cidades, a seleção de usos, a configuração local, os cálculos, os relatórios e a exportação. O código foi corrigido e foi acrescentado o memorial urbanístico em Excel. **A conferência legal integral das sete cidades não está concluída.** A identificação da zona de um endereço também depende do mapa/consulta prévia municipal; o plugin não faz geolocalização automática do imóvel.

## O que mudou por cidade

| Cidade | Correções e conferência realizadas | Pendências concretas |
|---|---|---|
| Irati | Conferência dos anexos II/IIA da Lei 4.933/2021. TO da ZC1 distingue 1º/2º e pavimentos superiores; frente e afastamentos são calculados por pavimento. Acrescentados os valores publicados de ZPBO, ZPPA, ZA e ZCE. Na ZR1/ZPBO, a TO não é extrapolada para pavimentos além dos explicitamente indicados no quadro. | ZR1 acima de dois pavimentos, zonas especiais, ECS, mapa e eventuais alterações posteriores à fonte consultada. Fórmula ZC1 pressupõe pavimento de 3 m; outras alturas e balanços exigem revisão. |
| Rio Azul | Refeito por linhas de uso do Anexo I, incluindo alteração 1.303/2026. ZI-T incluída; ZA substitui o rótulo ZRU; APP passa a ser condicionante. ZC distingue CA básico 1, máximo 2 para unifamiliar e 4 para coletiva/comercial. HIS e esquina não recebem recuo genérico. | Outorga exige documento e índice autorizado; usos permissíveis, porte da atividade, HIS, ZEIS e esquina dependem de condições específicas. Traços do anexo permanecem indefinidos. |
| Imbituva | Referência atualizada da Lei 1.205/2007 para a consolidação 1.946/2023. Removido o cadastro fictício “Z5”; incluídos SAD e ZEIS. Transcritos CA básico/máximo, TO, TP, altura, lote e recuos da Tabela 1. | No SAD, a tabela apresenta 45 m e 5 pavimentos: o número de pavimentos permanece sem valor automático até esclarecer a divergência. Exceções de uso, potencial adicional, cone aeronáutico e catálogo rural precisam de confirmação. |
| Guarapuava | ZPBRC agregado substituído por ZPBC1/ZPBC2. ZI genérica substituída por ZI1, ZI2 e Eixos Industriais; lote 1.000 m² e testada 20 m conforme art.57. Conferidos os índices do texto para as quatro áreas da Bacia do Rio das Pedras. | Anexo II integral por via/célula de planejamento; condições de parcelamento e ambientais. Em Entre Rios, os índices anteriores permanecem como referência pendente de confirmação no original da LC 246/2025. |
| Prudentópolis | Retirados os números não confirmados da ZR1. O anexo original de 2022 diverge do cadastro e há indicação de substituição pela Lei 2.704/2026. Corrigido o identificador ZEPM3 para ZEPM. | Obter Anexo 6 e demais anexos vigentes de 2026 no documento original; conferir individualmente cada zona e a nomenclatura do macrozoneamento. Não foram inseridos números antigos como atuais. |
| Ponta Grossa | Atualizada a referência do Código de Obras para a Lei 15.785/2025 indicada no portal oficial. Mantido o catálogo de zonas da Lei 14.482/2022. | Anexo IV integral, alterações posteriores, índices básicos/máximos e condições por uso. As zonas seguem sem índices automáticos confirmados. |
| Rebouças | Conferidas a referência ao zoneamento 1.255/2008 e a consulta pública de revisão divulgada em dezembro de 2025. O sistema não trata minuta como lei sancionada. | Lei e anexos vigentes completos e confirmação de eventual aprovação da revisão. Zonas mantidas como referência pendente. |

“Tabela conferida” significa cotejo com a fonte indicada, não certificação de que todas as alterações posteriores foram localizadas. Regras pendentes e personalizadas exibem REVISAR, mesmo quando a comparação matemática está dentro do valor cadastrado.

## Fontes consultadas

- Irati: [Lei 4.933/2021 no SAPL da Câmara](https://sapl.irati.pr.leg.br/media/sapl/public/normajuridica/2021/4669/lei_no_4933-altera_o_anexo_ii_bem_como_acrescenta_o_anexo_iia_a_lei_de_uso_e_ocupacao_do_solo_urbano_lei_municipal_no_42312016_e_suas_alteracoes_e_da_outras_providencias.pdf), anexos II/IIA, páginas 2–4.
- Rio Azul: [Anexo I oficial](https://rioazul.pr.gov.br/uploads/pagina/arquivos/ANEXO-I-TABELA-DE-PARAMETROS-DE-OCUPACAO-DO-SOLO.pdf), cinco tabelas; [Plano Diretor](https://rioazul.pr.gov.br/pagina/357_Plano-Diretor.html).
- Imbituva: [Lei 1.946/2023](https://www.controlemunicipal.com.br/inga/sistema/arquivos/12056/290724100057_lei_19462023_pdf.pdf), Tabela 1/notas, páginas 12–13; [portal municipal](https://www.ingadigital.com.br/transparencia/?id_cliente=12056&sessao=b054603368pdb0).
- Guarapuava: [LC 69/2016 no portal legislativo](https://www.legislador.com.br/LegisladorWEB.ASP?ID=343&WCI=LeiTexto&aaLei=2016&dsVerbete=&inEspecieLei=2&nrLei=69), especialmente arts.18–35 e 57; [republicação da LC 246/2025](https://leis.org/prefeitura/pr/guarapuava/lei/lei-complementar/2025/246/lei-complementar-n-246-2025-dispoe-sobre-o-zoneamento-uso-e-ocupacao-do-solo-das-areas-urbanas-do-distrito-de-entre-rios-municipio-de-guarapuava), usada somente como referência pendente do original.
- Prudentópolis: [Diário Oficial 2426, lei original de 2022](https://prudentopolis.pr.gov.br/uploads/diarioOficial/Edicao-2426.pdf); [compilação de 17/06/2026](https://leggicomunali.it/plano-de-zoneamento-uso-e-ocupacao-do-solo-prudentopolis-pr-2026-06-17-versao-compilada), que indica a alteração. O download do anexo atualizado não pôde ser confirmado.
- Ponta Grossa: [leis urbanísticas no portal oficial](https://smip.pontagrossa.pr.gov.br/urbanismo/leis-urbanisticas/).
- Rebouças: [planos municipais](https://reboucas.pr.gov.br/planos-municipais/) e [divulgação da consulta pública](https://reboucas.pr.gov.br/prefeitura-de-reboucas-disponibiliza-documentos-do-plano-diretor-e-abre-consulta-publica-para-participacao-da-comunidade/).

## Correções no funcionamento

1. Município desconhecido não cai silenciosamente em Irati. Zona retirada ou sem correspondência exige nova seleção.
2. Arquivo de catálogo inválido é preservado e o erro aparece. O programa não o substitui silenciosamente.
3. Os padrões recebem a base revisada; personalizações são preservadas e sinalizadas. Gravações de catálogo são atômicas e geram backup.
4. CA utiliza área computável informada; área total construída permanece separada. Autorização de potencial exige o índice efetivamente concedido, sem liberar automaticamente o teto da zona.
5. TO dos pavimentos superiores passou a ser calculada. Há quadro de áreas/recuos por pavimento e identificação de subsolos para revisão específica.
6. Zero de permeabilidade é diferente de campo não preenchido. Áreas incompatíveis, pavimentos repetidos, NaN, recuos negativos e divergência de totais são detectados.
7. Área e perímetro são calculados pelo contorno horizontal; cruzamentos/segmentos nulos são rejeitados. Nenhuma lateral é presumida como frente.
8. Afastamentos são conferidos nos lados identificados. Lotes de esquina e recuos compostos exigem revisão. A fórmula de Irati não é aplicada a outra cidade por coincidência de sigla.
9. Editor de zoneamentos permite acessar perfis de uso, CA básico, altura, fonte e referência legal, com rolagem e validação. As alterações locais continuam identificadas como tal.
10. PDF usa a base legal da cidade selecionada, inclui memória e quadro por pavimento e cria páginas adicionais. Removido o texto fixo que atribuía a legislação de Irati a todas as cidades.
11. Referências Windows ajustadas para compilar com Revit 2027 sem conflito de WindowsBase; diálogo de licença qualificado sem alterar seu funcionamento.

## Memorial Excel

O botão **GERAR MEMORIAL DE CÁLCULO EM EXCEL (.xlsx)** fica na tela Prefeitura / Zoneamento Municipal. O usuário preenche os dados e, quando necessário, o quadro por pavimento. O arquivo não depende de Excel instalado para ser gerado.

| Aba | Conteúdo |
|---|---|
| Memorial | Áreas, perímetro, testada, CA, TO, TP, áreas máximas/mínimas, definição das fórmulas, coerência e resultado. |
| Conferencia | Valor do projeto, limite, critério mínimo/máximo, comparação matemática e situação ATENDE/NÃO ATENDE/REVISAR. |
| Pavimentos | Construída, computável, não computável, projeção, ocupação e recuos de cada pavimento. |
| Terreno | Vértices locais em metros, parcelas de Gauss, distâncias horizontais, classificação e recuos dos lados. |
| Dados | Identificação, responsável, registro, ART/RRT/TRT, entradas, parâmetros, fonte e pendências da regra. |

Há fórmulas reais e recálculo automático. Totais alimentados por pavimentos acompanham alterações desses valores. As colunas auxiliares estão ocultas e as áreas de impressão estão definidas. Ao mudar cidade, zona, uso, número de pavimentos, contorno, aberturas, regra legal ou autorização, gere novamente pelo plugin para reconstruir a conferência. Alterações no Excel não retornam ao modelo Revit.

Este é um **memorial urbanístico**. Vagas, retenção de água e dados de passeio são declarados; ele não dimensiona estrutura, instalações, drenagem, acessibilidade ou incêndio. Não há validação automática do mapa nem do uso permitido em todas as cidades. Esses pontos aparecem como pendências.

## Verificação e uso

- Compilação Release para Revit 2027 / .NET 10: zero erros e zero avisos na validação final.
- Ensaios do motor e dos catálogos: ver registro de testes entregue.
- Excel: 32 verificações de fórmulas, correspondência com o motor, alterações de área e campos vazios/zero; cinco abas renderizadas e inspecionadas.
- Telas de configuração: 108 zonas/perfis instanciados e percorridos sem exibir janelas, preservando os valores quando não houve edição.
- PDF: exemplo de três páginas e teste de seis páginas com 350 repetições de observação, sem perda de texto.
- **Não foi executado um teste dentro do Revit nem no Microsoft Excel.** A compilação e os testes independentes não substituem o ensaio do complemento no aplicativo. O layout das folhas/carimbos do Revit precisa ser conferido com o modelo real.

Na pasta original, feche o Revit e execute `INSTALAR.bat` para compilar e instalar a versão atualizada. A sessão de auditoria não instalou nem ativou o complemento. O script de instalação existente pode solicitar permissões e usa o fluxo de licença já presente no projeto.

Os ZIP/RAR e a pasta PACOTE_DISTRIBUICAO anteriores continuam sendo versões antigas. O gerador foi atualizado para nomear a próxima distribuição como 2.8.0, mas **não foi gerado nem validado um pacote ofuscado de cliente nesta revisão**. O ZIP entregue aqui contém somente os arquivos alterados e é para o desenvolvimento, sem chaves privadas e sem ferramentas de emissão de licença.

## Ordem recomendada para continuar

1. Recuperar os anexos oficiais pendentes de Prudentópolis, Ponta Grossa, Guarapuava/Entre Rios e Rebouças. Registrar data, artigo e condição de aplicação por parâmetro antes de habilitar novas verificações automáticas.
2. Fazer o ensaio no Revit com lote simples, esquina e ZC1 de vários pavimentos; abrir o Excel e comparar o arquivo salvo com os valores do projeto. Conferir também as folhas/carimbos.
3. Evoluir a identificação do zoneamento por mapa oficial e inscrição imobiliária, sempre mostrando a fonte e a necessidade de confirmação quando houver mais de uma zona.
4. Depois da base legal, acrescentar módulos separados de estacionamento, drenagem e acessibilidade com seus dados e critérios próprios. Não usar campos declarados como se fossem dimensionamentos calculados.
