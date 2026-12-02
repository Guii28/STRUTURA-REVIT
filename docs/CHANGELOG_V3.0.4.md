# STRUTURA v3.0.4 - Memorial Excel técnico

## Alterações

- Memorial Excel reorganizado em tabela técnica legível.
- Cabeçalho do memorial mostra responsável técnico, registro profissional, ART/RRT/TRT, proprietário, endereço, município e zoneamento.
- Coluna exclusiva para fórmula e substituição numérica.
- TO, CA, TP, área máxima computável, projeção máxima, permeabilidade mínima, área livre e área não computável apresentam a conta utilizada.
- Células de resultado continuam sendo fórmulas do Excel, não apenas valores estáticos.
- Aba Pavimentos ganhou resumo de áreas e mantém cálculo por pavimento.
- Aba Terreno mantém e evidencia o método de Gauss/Shoelace e as parcelas usadas no cálculo da área.
- Aba Conferencia foi ajustada como quadro comparativo entre projeto, exigência, critério e situação.
- Aba Dados mantém os dados brutos do projeto e parâmetros da norma para rastreabilidade.
- O template atualizado foi incorporado diretamente à DLL funcional v2.8 usada como núcleo da distribuição, sem remover recursos do plugin.

## Observação
O campo de profissão/título continua salvo no estudo pelo plugin atual. O núcleo compilado v2.8 não exportava esse campo diretamente para o Excel; nome do responsável, CREA/UF/registro e ART/RRT/TRT são exportados normalmente nesta versão. Quando o núcleo completo for recompilável, a profissão poderá ser incluída como campo separado sem alteração do formato do estudo.
