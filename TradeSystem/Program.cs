using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using TradeSystem.Services;
using TradeSystem.Examples;
namespace TradeSystem
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            try
            {
                // Initialize dependency injection container
                ServiceLocator.Initialize();
                
                ApplicationConfiguration.Initialize();
                Application.Run(new RefactoredGameExample()); // abre o login primeiro
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro fatal na aplicação: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // Cleanup services
                ServiceLocator.Shutdown();
            }
        }
    }
}
