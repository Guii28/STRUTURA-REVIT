# Correção v3.0.3

Corrige erro de parser do PowerShell em `BUILD_RELEASE.ps1` causado por `$LASTEXITCODE:` dentro de string interpolada.

A expressão foi alterada para `${LASTEXITCODE}:`, que é válida no Windows PowerShell.

Também foi feita uma busca nos scripts de build para garantir que não há outra ocorrência equivalente.
