using DataEntity;
using Sklad;
using SP_RezervaceMistnosti.Helpers;
using System.Data.Common;
using System.Windows;

namespace SP_RezervaceMistnosti
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            try
            {
                Globals.context = new RezervaceDbContext();
                Globals.context.EnsureCreatedAndSeed();
                Globals.context.ChangeTracker.Clear();
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(new Dialogy(null), "Databázi rezervací se nepodařilo otevřít.", chyba);
                Shutdown(1);
                return;
            }

            MainWindow = new View.MainWindow();
            MainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Globals.context?.Dispose();
            base.OnExit(e);
        }
    }
}
