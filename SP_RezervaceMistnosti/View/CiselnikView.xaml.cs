using DataEntity.Data;
using DataEntity.Data.Base;
using SP_RezervaceMistnosti.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace SP_RezervaceMistnosti.View
{
    public partial class CiselnikView : UserControl
    {
        internal CiselnikView(bool mistnosti)
        {
            InitializeComponent();

            if (mistnosti)
            {
                Tabulka.Columns.Add(Sloupec("ID", nameof(Mistnosti.MistnostiId), new(52), pouzeCteni: true));
                Tabulka.Columns.Add(Sloupec("Název místnosti", nameof(Mistnosti.NazevMistnosti), new(1, DataGridLengthUnitType.Star)));
                Tabulka.Columns.Add(Sloupec("Kapacita", nameof(Mistnosti.Kapacita), new(105)));
            }
            else
            {
                Tabulka.Columns.Add(Sloupec("ID", nameof(Zamestnanci.ZamestnanciId), new(52), pouzeCteni: true));
                Tabulka.Columns.Add(Sloupec("Jméno", nameof(Zamestnanci.Jmeno), new(1, DataGridLengthUnitType.Star)));
                Tabulka.Columns.Add(Sloupec("Příjmení", nameof(Zamestnanci.Prijmeni), new(1.15, DataGridLengthUnitType.Star)));
                Tabulka.Columns.Add(Sloupec("E-mail", nameof(Zamestnanci.Email), new(1.65, DataGridLengthUnitType.Star)));
            }

            Tabulka.BeginningEdit += (_, _) => (DataContext as CiselnikVM)?.ZacitEditaci();
            Tabulka.SelectionChanged += (_, _) =>
            {
                if (Tabulka.IsLoaded && Tabulka.SelectedItem is BaseModel zaznam)
                    Tabulka.ScrollIntoView(zaznam);
            };
        }

        private DataGridTextColumn Sloupec(string titulek, string vlastnost, DataGridLength sirka, bool pouzeCteni = false)
        {
            var vazba = new Binding(vlastnost)
            {
                Mode = pouzeCteni ? BindingMode.OneWay : BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                ValidatesOnDataErrors = !pouzeCteni,
                ValidatesOnExceptions = !pouzeCteni
            };
            if (pouzeCteni)
                vazba.StringFormat = "{0:#}";

            return new DataGridTextColumn
            {
                Header = titulek,
                Binding = vazba,
                Width = sirka,
                IsReadOnly = pouzeCteni,
                EditingElementStyle = (Style)FindResource(typeof(TextBox))
            };
        }

        internal bool DokoncitEditaci() =>
            Tabulka.CommitEdit(DataGridEditingUnit.Cell, true) && Tabulka.CommitEdit(DataGridEditingUnit.Row, true);

        internal void ZrusitEditaci()
        {
            Tabulka.CancelEdit(DataGridEditingUnit.Cell);
            Tabulka.CancelEdit(DataGridEditingUnit.Row);
        }
    }
}
