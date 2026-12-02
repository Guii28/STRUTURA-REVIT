using System.Reflection;
using Autodesk.Revit.UI;

namespace StruturaTerreno;

[System.Reflection.Obfuscation(Exclude = true, ApplyToMembers = true)]
public sealed class App : IExternalApplication
{
    public Result OnStartup(UIControlledApplication application)
    {
        const string tabName = "STRUTURA";
        try { application.CreateRibbonTab(tabName); } catch { }

        RibbonPanel panel = application.GetRibbonPanels(tabName)
            .FirstOrDefault(p => p.Name == "Implantação")
            ?? application.CreateRibbonPanel(tabName, "Implantação");

        string assemblyPath = Assembly.GetExecutingAssembly().Location;
        var buttonData = new PushButtonData(
            "StruturaTerrenoCommand",
            "Estudo do\nTerreno",
            assemblyPath,
            typeof(TerrainCommand).FullName!);

        PushButton button = (PushButton)panel.AddItem(buttonData);
        button.ToolTip = "Cria e edita estudo de implantação: terreno, recuos, taxa de ocupação e quadro-resumo.";
        button.LongDescription = "Permite criar um terreno por dimensões ou selecionar um contorno já desenhado, definir recuos por lado, taxa de ocupação e gerar linhas de orientação.";

        var prefeituraData = new PushButtonData(
            "StruturaMunicipalityCommand",
            "Prefeitura /\nMunicípio",
            assemblyPath,
            typeof(MunicipalityCommand).FullName!);

        PushButton prefeitura = (PushButton)panel.AddItem(prefeituraData);
        prefeitura.ToolTip = "Configura zoneamento, valida índices urbanísticos, gera quadro de áreas e relatório PDF.";
        prefeitura.LongDescription = "Catálogos de sete municípios, fontes e pendências legais, comparação dos parâmetros, relatório PDF e memorial de cálculo Excel com detalhamento por pavimento.";

        var licenseData = new PushButtonData(
            "StruturaLicenseCommand",
            "Licença",
            assemblyPath,
            typeof(LicenseCommand).FullName!);

        PushButton license = (PushButton)panel.AddItem(licenseData);
        license.ToolTip = "Ativação e status da licença STRUTURA vinculada ao computador.";
        license.LongDescription = "Exibe o ID da máquina, permite importar uma licença assinada e consultar cliente/validade.";

        var creditsData = new PushButtonData(
            "StruturaCreditsCommand",
            "Créditos",
            assemblyPath,
            typeof(CreditsCommand).FullName!);

        PushButton credits = (PushButton)panel.AddItem(creditsData);
        credits.ToolTip = "Créditos e contato do desenvolvedor do plugin STRUTURA.";
        credits.LongDescription = Credits.CompactLine;

        return Result.Succeeded;
    }

    public Result OnShutdown(UIControlledApplication application) => Result.Succeeded;
}
