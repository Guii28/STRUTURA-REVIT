# STRUTURA v3.0.5 — limites dinâmicos

## Adicionado

- Complemento `STRUTURA.LiveCompliance` carregado automaticamente no Revit 2027.
- Limites máximos/mínimos exibidos ao lado dos campos do formulário municipal.
- Atualização em tempo real ao alterar cidade, zoneamento, perfil de uso, posição do lote, pavimentos e valores do projeto.
- Área do terreno e testada lidas automaticamente do estudo existente.
- Cálculo em tempo real de máximos/mínimos em m² para TO, CA e permeabilidade.
- Cálculo derivado da área impermeabilizada máxima.
- Recuos efetivos conforme pavimentos, aberturas e regras especiais cadastradas.
- Asterisco vermelho para campos fora do limite, com tooltip explicando excesso ou déficit.
- Resumo ao vivo de TO, CA, TP e recuos na própria tela.
- Coluna de conferência em tempo real no detalhamento por pavimento.

## Arquitetura

O núcleo compilado v2.8 continua intacto. O comportamento novo é fornecido por uma segunda DLL, reduzindo o risco de quebra das funções existentes enquanto o código-fonte histórico incompleto é mantido apenas como referência.

O instalador passou a registrar dois `Application AddIn` no mesmo manifesto:

- `StruturaTerreno.App`
- `STRUTURA.LiveCompliance.LiveComplianceApp`
