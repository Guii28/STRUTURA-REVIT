# STRUTURA v3.0.3 - Correção do build

O pacote-fonte v2.8.0 fornecido contém `StruturaTerreno.dll` funcional, porém não contém todos os arquivos-fonte usados para gerar essa DLL. Entre os tipos ausentes estão `TerrainCommand`, `LicenseCommand`, `CreditsCommand`, `StudyRepository`, `RevitRenderer`, `MunicipalityRenderer` e `SheetPackageGenerator`.

Por isso, a v3.0.3 adota uma migração binária segura:

1. preserva a DLL v2.8.0 funcional como núcleo do plugin;
2. durante o build, substitui somente a chave pública ECDSA incorporada pela chave pública comercial v3, mantendo exatamente o mesmo tamanho do dado no assembly;
3. gera licenças no formato legado que a DLL funcional já entende, assinadas pela nova chave privada comercial;
4. o instalador v3 valida a mesma licença antes da instalação;
5. o `BUILD_RELEASE.ps1` agora aborta imediatamente se qualquer comando `dotnet` falhar.

Isso evita reconstruir funcionalidades sem os fontes originais e reduz o risco de regressão no plugin.

## Build

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\build\BUILD_RELEASE.ps1
```

Saídas:

- `dist\client\STRUTURA_Setup.exe`
- `dist\admin\STRUTURA_LicenseManager.exe`
- `dist\admin\ADMIN_ONLY_IMPORT_ONCE_PRIVATE_KEY.pem`

A chave privada jamais deve ser enviada ao cliente.

## Licenças antigas

O instalador v3.0.3 usa o núcleo v2.8 com a chave pública comercial nova aplicada. Portanto, para máquinas migradas para este pacote, emita uma nova licença pelo `STRUTURA_LicenseManager.exe`. Guarde o pacote v2.8 original para instalações antigas que ainda dependam de licenças assinadas pela chave anterior.
