using DataEntity;
using DataEntity.Data;
using SP_RezervaceMistnosti.Helpers;
using SP_RezervaceMistnosti.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SP_RezervaceMistnosti.View
{
    public partial class MainWindow : Window
    {
        private readonly MainWindowVM _vm;

        public MainWindow()
        {
            InitializeComponent();
            _vm = new MainWindowVM(new Dialogy(this), OtevritRezervaci, OtevritCiselnik);
            DataContext = _vm;
            Loaded += (_, _) => _vm.AktualizovatCommand.Execute(null);
        }

        private void Prehled_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is DependencyObject prvek &&
                ItemsControl.ContainerFromElement(Prehled, prvek) is DataGridRow { Item: Rezervace rezervace } &&
                _vm.ZmenitCommand.CanExecute(rezervace))
                _vm.ZmenitCommand.Execute(rezervace);
        }

        private bool OtevritRezervaci(RezervaceDbContext db, Rezervace? rezervace)
        {
            string nazev = rezervace is null ? "Přidání rezervace" : "Změna rezervace";
            var editor = new RezervaceEditView();
            var dialog = VytvoritDialog(nazev, editor, 790, 645, 740, 470);
            var vm = new RezervaceEditVM(db, rezervace, new Dialogy(dialog), nazev);

            ZobrazitDialog(dialog, editor, vm);
            return vm.Ulozeno;
        }

        private void OtevritCiselnik(RezervaceDbContext db, bool mistnosti)
        {
            string nazev = mistnosti ? "Zasedací místnosti" : "Zaměstnanci";
            var ciselnik = new CiselnikView(mistnosti);
            var dialog = VytvoritDialog(nazev, ciselnik, mistnosti ? 570 : 720, 500, mistnosti ? 490 : 650, 380);
            var vm = new CiselnikVM(db, mistnosti, new Dialogy(dialog), nazev, ciselnik.DokoncitEditaci, ciselnik.ZrusitEditaci);

            ZobrazitDialog(dialog, ciselnik, vm);
        }

        private static void ZobrazitDialog(Window dialog, UserControl obsah, EditorVM vm)
        {
            obsah.DataContext = vm;
            vm.ZavritPozadovano += dialog.Close;
            dialog.Closing += (_, e) => e.Cancel = !vm.PovolitZavreni();
            dialog.ShowDialog();
        }

        private Window VytvoritDialog(string nazev, UserControl obsah,
            double sirka, double vyska, double minimalniSirka, double minimalniVyska)
        {
            return new Window
            {
                Title = nazev,
                Content = obsah,
                Owner = this,
                Width = sirka,
                Height = vyska,
                MinWidth = minimalniSirka,
                MinHeight = minimalniVyska,
                Language = Language,
                FontFamily = FontFamily,
                FontSize = FontSize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ShowInTaskbar = false
            };
        }
    }
}
