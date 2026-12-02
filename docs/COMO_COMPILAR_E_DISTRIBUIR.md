# Como compilar

## Pré-requisitos na máquina de desenvolvimento

- Windows x64.
- Autodesk Revit 2027 instalado em `C:\Program Files\Autodesk\Revit 2027`, ou informar outro caminho ao script.
- .NET SDK capaz de compilar `net10.0-windows`.
- PowerShell 5.1+ ou PowerShell 7.
- Opcional: Windows SDK `signtool.exe` e certificado de Code Signing.

## Primeiro build

Abra PowerShell na raiz e execute:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\build\BUILD_RELEASE.ps1
```

Saída esperada em `dist`:

- `client/STRUTURA_Setup.exe`
- `admin/STRUTURA_LicenseManager.exe`
- `admin/ADMIN_ONLY_IMPORT_ONCE_PRIVATE_KEY.pem`
- arquivos `SHA256.txt` separados por área

Depois gere o pacote que pode ser enviado ao cliente:

```powershell
.\build\BUILD_CLIENT_PACKAGE.ps1
.\build\CHECK_RELEASE.ps1
```

Envie somente `dist\STRUTURA_Cliente.zip` ou `dist\STRUTURA_Setup.exe`.

## Configuração inicial do administrador

1. Abra `STRUTURA_LicenseManager.exe`.
2. Clique em `Importar chave privada`.
3. Selecione `ADMIN_ONLY_IMPORT_ONCE_PRIVATE_KEY.pem`.
4. Depois de importada, guarde o PEM em local seguro e fora de pastas compartilhadas.
5. Nunca envie esse PEM ao cliente.

## Geração de licença

Preencha nome, ID do cliente, Machine ID, validade, tipo e recursos. Clique em `Gerar licença`. O resultado é um arquivo `cliente.strutura.lic` assinado digitalmente.

## Assinatura Authenticode

Para assinar os executáveis, defina antes do build:

```powershell
$env:STRUTURA_CODESIGN_PFX = "C:\segredos\strutura-codesign.pfx"
$env:STRUTURA_CODESIGN_PASSWORD = "SENHA_DO_CERTIFICADO"
.\build\BUILD_RELEASE.ps1
```

Use certificado de Code Signing emitido para a empresa. Não confundir este certificado com a chave ECDSA das licenças.
