# STRUTURA Professional v3.0.9

Versão comercial para Autodesk Revit 2027.

## Novidade principal: limites dinâmicos no próprio menu

A tela `Prefeitura / Zoneamento Municipal` agora recebe uma camada de conferência em tempo real sem substituir o núcleo v2.8 já funcional.

Ao trocar cidade, zoneamento, perfil de uso, posição do lote ou dados do projeto, o menu atualiza automaticamente:

- área do terreno calculada pelo contorno já criado no STRUTURA;
- testada detectada pelos lados marcados como frente;
- taxa de ocupação máxima e área de projeção máxima em m²;
- coeficiente de aproveitamento aplicável e área computável máxima em m²;
- taxa de permeabilidade mínima e área permeável mínima em m²;
- área impermeabilizada máxima derivada da permeabilidade mínima;
- número máximo de pavimentos;
- altura máxima;
- projeção máxima dos pavimentos superiores quando o cadastro permitir validação automática;
- recuos frontal, lateral e fundos aplicáveis ao número de pavimentos e às aberturas informadas;
- TO, CA e TP atuais conforme os valores digitados;
- margem restante, excesso ou déficit nos campos preenchidos.

Quando um valor informado estiver fora de um limite automático, aparece um `*` vermelho ao lado do campo. Passe o mouse sobre o `*` para ver o motivo e a diferença calculada.

O quadro `Detalhar áreas e recuos por pavimento` também recebe uma coluna de conferência ao vivo. Ela mostra `ATENDE`, `PENDENTE / REVISAR` ou o motivo do não atendimento por pavimento.

## Segurança da migração

O núcleo `StruturaTerreno.dll` v2.8 permanece preservado para evitar regressões nas ferramentas já existentes. A função de limites dinâmicos é carregada por `STRUTURA.LiveCompliance.dll`, instalada automaticamente pelo mesmo Setup e registrada no mesmo arquivo `.addin`.

Licenciamento, instalador, identidade visual, relatórios, comandos do Revit e desinstalação continuam no mesmo fluxo da versão anterior.

## Compilar

No PowerShell, na raiz do projeto:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\build\BUILD_RELEASE.ps1
```

O script compila o complemento de conferência dinâmica usando as DLLs do Revit 2027 e depois gera:

- `dist\client\STRUTURA_Setup.exe`
- `dist\admin\STRUTURA_LicenseManager.exe`
- `dist\admin\ADMIN_ONLY_IMPORT_ONCE_PRIVATE_KEY.pem`

A chave privada nunca deve ser enviada ao cliente.

## Teste recomendado após instalar

1. Abra o Revit 2027.
2. Gere ou abra um Estudo do Terreno existente.
3. Abra `STRUTURA > Prefeitura / Município`.
4. Troque entre cidades e zoneamentos e confirme se os limites ao lado dos campos mudam imediatamente.
5. Informe uma projeção acima do máximo e confirme o `*` vermelho e o tooltip.
6. Informe permeabilidade abaixo do mínimo e confirme o alerta.
7. Altere pavimentos e confira a mudança dos recuos e limites aplicáveis.
8. Abra `Detalhar áreas e recuos por pavimento` e confira a coluna `Conferência ao vivo`.


## Correcao v3.0.6

Esta versao corrige o erro de compilacao CS0104 causado por nomes `TextBox` e `ComboBox` existentes tanto no Windows Forms quanto na API do Revit. Use `build\BUILD_RELEASE.ps1` normalmente.


## Identidade visual do Ribbon v3.0.9

A v3.0.9 adiciona ícones incorporados diretamente ao `STRUTURA.LiveCompliance.dll`. Nenhum PNG precisa ser distribuído separadamente ao cliente.

Mapeamento dos botões:

- **Estudo do Terreno**: ícone de lote/área com vértices e contorno técnico.
- **Prefeitura / Município**: ícone de edifício institucional/prefeitura.
- **Licença**: ícone de escudo/chave.
- **Créditos**: símbolo oficial da STRUTURA.

Os ícones existem em 16x16 e 32x32. O Revit usa a imagem de 32x32 no botão grande e a de 16x16 na Quick Access Toolbar, conforme o padrão da API do Revit.

O sistema de instalação, licenciamento, memorial Excel, limites dinâmicos e demais funções da v3.0.6 foram mantidos. Nenhum desinstalador BAT adicional foi incluído nesta versão.
