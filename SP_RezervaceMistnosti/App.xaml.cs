using DataEntity;
using Microsoft.EntityFrameworkCore;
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
                using var context = new RezervaceDbContext();
                context.Database.Migrate();
                context.SeedIfEmpty();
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
    }
}
