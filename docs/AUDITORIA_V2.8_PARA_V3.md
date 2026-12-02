# Auditoria da v2.8.0 recebida

## O que já estava correto

- Plugin direcionado exclusivamente ao Revit 2027.
- `MachineGuid` + SHA-256 para gerar Machine ID estável.
- Licença vinculada à máquina.
- Assinatura ECDSA validada por chave pública.
- Chave privada não estava no pacote de distribuição.
- Instalação por usuário em `%LOCALAPPDATA%` e manifesto em `%APPDATA%`.
- Geração do XML `.addin` por API, evitando XML inválido.
- Remoção de cópias antigas do próprio plugin sem mexer em outros add-ins.

## Pontos encontrados

- Licenciamento, UI de licença e Machine ID estavam todos no mesmo arquivo do plugin.
- Distribuição dependia de ZIP + BAT + PowerShell.
- O ZIP recebido referenciava `DeveloperLicenseTools`, mas essa ferramenta não estava presente.
- Não havia um `STRUTURA_Setup.exe` único.
- Não havia um desinstalador registrado no Windows.
- Não havia contratos claros para servidor, token offline ou updater.
- O gerador administrativo não veio no pacote recebido.

## Mudanças realizadas

- Separação em sete projetos independentes.
- Migração do núcleo de licença para biblioteca própria.
- Compatibilidade com licença v2.8 preservada.
- Nova licença v3 com campos de cliente, versão, início, fim, vitalícia, recursos e offline hours.
- Novo instalador gráfico e auto-contido.
- Novo gerador gráfico de licença.
- Registro de desinstalação no perfil do usuário.
- Payload do plugin incorporado ao instalador.
- Base pronta para API e updater.
