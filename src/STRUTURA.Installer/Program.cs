using STRUTURA.Shared;

namespace STRUTURA.Installer;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Any(x => x.Equals("/uninstall", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                InstallerEngine.Uninstall();
                MessageBox.Show("STRUTURA removido com sucesso. A licença local foi preservada para facilitar uma futura reinstalação.", "STRUTURA");
                InstallerEngine.ScheduleSelfDelete();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Falha na desinstalação: " + ex.Message, "STRUTURA", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return;
        }
        Application.Run(new SetupForm());
    }
}
