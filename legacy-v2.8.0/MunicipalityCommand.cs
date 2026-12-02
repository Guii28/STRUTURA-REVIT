using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using WinForms = System.Windows.Forms;
using RevitView = Autodesk.Revit.DB.View;
using RevitTaskDialog = Autodesk.Revit.UI.TaskDialog;

namespace StruturaTerreno;

[Transaction(TransactionMode.Manual)]
[System.Reflection.Obfuscation(Exclude = true, ApplyToMembers = true)]
public sealed class MunicipalityCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        if (!LicenseManager.EnsureInteractive()) return Result.Cancelled;

        UIDocument uidoc = commandData.Application.ActiveUIDocument;
        Document doc = uidoc.Document;
        RevitView view = doc.ActiveView;

        if (view is not ViewPlan || view.IsTemplate)
        {
            RevitTaskDialog.Show("STRUTURA", "Abra uma vista de planta e execute o comando novamente.");
            return Result.Cancelled;
        }

        try
        {
            StudyData? data = StudyRepository.Load(doc);
            if (data == null || data.BasePolygonFeet.Count < 3)
            {
                RevitTaskDialog.Show("STRUTURA", "Gere primeiro o 'Estudo do Terreno'. Depois use o botão 'Prefeitura / Municípios'.");
                return Result.Cancelled;
            }

            using var form = new MunicipalityForm(data);
            if (form.ShowDialog() != WinForms.DialogResult.OK || form.Action == MunicipalityAction.None)
                return Result.Cancelled;

            data.Municipality = form.ResultData;
            ZoneRule rule = MunicipalityEngine.GetRule(data);

            if (form.Action == MunicipalityAction.ApplyRules)
            {
                MunicipalityEngine.ApplyRuleToStudy(data, rule);
                MunicipalityAnalysis analysis = MunicipalityEngine.Analyze(data, rule);
                using Transaction tx = new(doc, "STRUTURA - Aplicar norma municipal");
                tx.Start();
                RevitRenderer.Regenerate(doc, view, data);
                MunicipalityRenderer.RegenerateLegend(doc, view, data, rule, analysis);
                tx.Commit();
                RevitTaskDialog.Show("STRUTURA", $"Parâmetros de {rule.Code} aplicados ao estudo e legenda municipal atualizada. Itens especiais permanecem como REVISAR.");
                return Result.Succeeded;
            }

            MunicipalityAnalysis report = MunicipalityEngine.Analyze(data, rule);

            if (form.Action == MunicipalityAction.ExportExcel && !string.IsNullOrWhiteSpace(form.ExportPath))
            {
                ExcelMemorialWriter.Write(form.ExportPath, data, rule, report);
                using var tx = new Transaction(doc, "STRUTURA - Salvar dados do memorial");
                tx.Start(); StudyRepository.Save(doc, data); tx.Commit();
                RevitTaskDialog.Show("STRUTURA", $"Memorial de cálculo Excel gerado:\n{form.ExportPath}\n\nResultado: {report.Overall}. Veja as condições e fontes no arquivo.");
                return Result.Succeeded;
            }

            if (form.Action == MunicipalityAction.SaveLegend)
            {
                using Transaction tx = new(doc, "STRUTURA - Quadro Prefeitura");
                tx.Start();
                MunicipalityRenderer.RegenerateLegend(doc, view, data, rule, report);
                tx.Commit();
                RevitTaskDialog.Show("STRUTURA", "Quadro de áreas / Prefeitura gerado na vista atual.");
                return Result.Succeeded;
            }


            if (form.Action == MunicipalityAction.GenerateSheets)
            {
                using Transaction tx = new(doc, "STRUTURA - Gerar folhas Prefeitura");
                tx.Start();
                StudyRepository.Save(doc, data);
                SheetPackageResult generated = SheetPackageGenerator.Generate(doc, (ViewPlan)view, data, rule, report);
                tx.Commit();
                RevitTaskDialog.Show("STRUTURA", $"Pacote de aprovação gerado no Navegador do Projeto:\n{string.Join("\n", generated.Sheets.Select(s => s.SheetNumber + " — " + s.Name))}\n\nCarimbo utilizado: {generated.TitleBlockDescription}");
                return Result.Succeeded;
            }

            if (form.Action == MunicipalityAction.ExportPdf && !string.IsNullOrWhiteSpace(form.ExportPath))
            {
                using (Transaction tx = new(doc, "STRUTURA - Salvar dados Prefeitura"))
                {
                    tx.Start();
                    StudyRepository.Save(doc, data);
                    tx.Commit();
                }
                PdfReportWriter.Write(form.ExportPath, data, rule, report);
                RevitTaskDialog.Show("STRUTURA", $"Relatório PDF gerado com sucesso:\n{form.ExportPath}");
                return Result.Succeeded;
            }

            return Result.Cancelled;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            RevitTaskDialog.Show("STRUTURA - Erro", ex.Message);
            return Result.Failed;
        }
    }
}
