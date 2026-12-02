# STRUTURA v3.0.6 - correcao de compilacao

- Corrigido conflito CS0104 entre controles `System.Windows.Forms` e tipos homonimos da API do Revit (`TextBox` e `ComboBox`).
- A integracao com Revit agora referencia explicitamente `Autodesk.Revit.UI.IExternalApplication`, `UIControlledApplication` e `Result`, sem importar todo o namespace `Autodesk.Revit.UI`.
- Mantidos limites dinamicos, asterisco vermelho, tooltips, memorial Excel, licenciamento, instalador e identidade visual da v3.0.5.
- O aviso MSB3277 de WindowsBase pode aparecer dependendo do SDK/Revit, mas nao deve interromper o build; o erro fatal CS0104 foi removido.
