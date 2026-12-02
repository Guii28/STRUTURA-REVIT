# Validação realizada neste pacote

## Verificado

- A base original v2.8.0 foi preservada integralmente em `legacy-v2.8.0`.
- Os arquivos funcionais do plugin foram migrados sem remoção de módulos.
- O algoritmo de Machine ID foi mantido compatível com a v2.8.
- A chave pública antiga permanece disponível apenas para validar licenças legadas.
- Um novo par ECDSA P-256 foi criado para a emissão comercial v3.
- O par de chaves novo foi validado criptograficamente.
- A chave privada nova não aparece no código do plugin nem do instalador.
- Os projetos e a solução possuem XML válido.
- Foi criado rollback de instalação para preservar a versão anterior caso o novo payload falhe.
- O desinstalador preserva a licença local por padrão.
- O pacote administrativo e o pacote de cliente ficam separados no build.

## Limitação desta sessão

O ambiente usado para preparar o pacote não possui o .NET SDK nem as DLLs do Autodesk Revit 2027 instaladas. Por isso não foi possível executar aqui o build final Windows nem abrir o Revit para um teste de carga real.

O script `build/BUILD_RELEASE.ps1` foi preparado para realizar esse build na máquina Windows de desenvolvimento que possui Revit 2027. Antes de enviar para clientes, execute o build, abra o Revit 2027 e faça o smoke test descrito abaixo.

## Smoke test obrigatório no Windows

1. Executar `build/BUILD_RELEASE.ps1`.
2. Abrir `dist/admin/STRUTURA_LicenseManager.exe` e importar a chave privada uma única vez.
3. Abrir `dist/client/STRUTURA_Setup.exe` e copiar o Machine ID.
4. Gerar uma licença de teste para esse Machine ID.
5. Selecionar a licença no Setup e instalar.
6. Confirmar `StruturaTerreno.addin` em `%APPDATA%\Autodesk\Revit\Addins\2027`.
7. Confirmar DLLs em `%LOCALAPPDATA%\STRUTURA\Revit2027\Plugin`.
8. Abrir Revit 2027 e executar ao menos um comando STRUTURA.
9. Alterar manualmente um caractere do arquivo de licença e confirmar que a licença passa a ser rejeitada.
10. Tentar a mesma licença em outra máquina e confirmar rejeição por Machine ID.
11. Executar a desinstalação pelo Windows e confirmar remoção do plugin e do `.addin`.
12. Reinstalar e confirmar que a licença preservada pode ser reutilizada na mesma máquina.
