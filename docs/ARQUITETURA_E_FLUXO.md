# STRUTURA v3.0.0 - Arquitetura comercial

## Objetivo
Transformar o plugin existente do Autodesk Revit 2027 em um produto distribuível, mantendo as funções atuais e isolando identidade, licenciamento, instalação e atualização.

## Projetos

- `STRUTURA.Plugin`: núcleo funcional do plugin Revit 2027, reaproveitado da v2.8.0.
- `STRUTURA.MachineIdentity`: gera o Machine ID. A regra v2.8 foi mantida para preservar IDs existentes.
- `STRUTURA.Licensing`: modelos, assinatura ECDSA P-256/SHA-256, validação, compatibilidade com licenças v2.8 e contratos para futura API.
- `STRUTURA.Installer`: instalador gráfico único. Detecta Revit 2027, mostra Machine ID, valida licença, instala payload e registra desinstalação.
- `STRUTURA.LicenseGenerator`: aplicativo administrativo para emissão de `.strutura.lic`.
- `STRUTURA.Updater`: contratos para atualização futura.
- `STRUTURA.Shared`: constantes e caminhos compartilhados.

## Fluxo atual

1. Cliente abre `STRUTURA_Setup.exe`.
2. O instalador procura Revit 2027 e `RevitAPI.dll`.
3. O Machine ID é calculado pela mesma regra da v2.8.
4. Cliente copia o Machine ID e envia ao administrador.
5. Administrador abre `STRUTURA_LicenseManager.exe` e gera a licença.
6. O arquivo é assinado com ECDSA usando a chave privada protegida localmente pelo DPAPI.
7. Cliente seleciona a licença no instalador.
8. O instalador valida produto, máquina, período e assinatura digital antes de instalar.
9. A licença válida é copiada para `%APPDATA%\STRUTURA\TerrenoRevit2027\license.strlic`.
10. O payload é extraído para `%LOCALAPPDATA%\STRUTURA\Revit2027\Plugin`.
11. O `.addin` é criado automaticamente em `%APPDATA%\Autodesk\Revit\Addins\2027`.
12. Ao executar um comando do plugin, a licença é validada novamente.

## Compatibilidade v2.8

A chave pública original foi mantida apenas para validação de licenças antigas. A v3 adiciona uma segunda chave pública para novas licenças comerciais. A chave privada antiga não estava presente no pacote v2.8 recebido e não foi inventada.

## Futuro servidor

`STRUTURA.Licensing` já contém interfaces de cliente de servidor e armazenamento de token offline. Isso permite adicionar `STRUTURA.API`, `STRUTURA.Server` e `STRUTURA.Admin` sem reescrever o plugin.

Modelo futuro sugerido:

- `POST /api/v1/licenses/validate`
- `GET /api/v1/products/STRUTURA-REVIT-2027/updates`
- token offline assinado pelo servidor com validade configurável, padrão 48 h
- bloqueio e renovação controlados pelo servidor
- versão instalada e último acesso enviados somente quando o modo online for ativado

## Proteção

- Assinatura de licença: ECDSA P-256 + SHA-256.
- Somente a chave pública fica no plugin/instalador.
- A chave privada nova fica em `secrets/AdminOnly` no projeto-fonte e deve ser importada uma vez no License Manager.
- Após importação, o License Manager armazena a chave protegida pelo DPAPI do usuário Windows.
- O pacote de cliente não inclui fonte, PDB, PEM ou License Manager.
- Para produção, assinar `STRUTURA_Setup.exe` e DLLs com certificado Authenticode.
- Ofuscação .NET pode ser aplicada após o build, mas deve preservar classes de entrada do Revit e ser testada em Revit 2027 antes da distribuição.

Nenhuma proteção torna uma DLL .NET impossível de analisar. A estratégia é combinar licença assinada, validação em mais de um ponto, ofuscação, assinatura de código e, futuramente, validação periódica no servidor.
