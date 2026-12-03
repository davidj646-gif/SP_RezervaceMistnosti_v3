using DataEntity.Data;
using Microsoft.EntityFrameworkCore;
using Sklad;
using SP_RezervaceMistnosti.Helpers;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.Common;
using System.Windows.Data;
using System.Windows.Input;

namespace SP_RezervaceMistnosti.ViewModels
{
    public enum FiltrTerminu { Vsechny, Budouci, Historie }

    internal sealed record PolozkaFiltru(int? Id, string Nazev);

    internal sealed class MainWindowVM : BaseVM
    {
        private readonly IDialogy _dialogy;
        private readonly Func<Rezervace?, bool> _otevritEditor;
        private readonly Action<bool> _otevritCiselnik;
        private FiltrPrehledu _pouzityFiltr;

        public MainWindowVM(IDialogy dialogy, Func<Rezervace?, bool> otevritEditor, Action<bool> otevritCiselnik)
        {
            _dialogy = dialogy;
            _otevritEditor = otevritEditor;
            _otevritCiselnik = otevritCiselnik;
            RezervaceView = CollectionViewSource.GetDefaultView(Rezervace);
            RezervaceView.Filter = OdpovidaFiltru;

            AktualizovatCommand = new RelayCommand(_ => Nacist(true));
            VyhledatCommand = new RelayCommand(_ => PouzitFiltr(VybranaRezervace?.RezervaceId));
            PridatCommand = new RelayCommand(_ => OtevritRezervaci(null));
            ZmenitCommand = new RelayCommand(p =>
            {
                if ((p as Rezervace ?? VybranaRezervace) is { } rezervace)
                    OtevritRezervaci(rezervace.RezervaceId);
            }, p => p is Rezervace || VybranaRezervace is not null);
            SmazatCommand = new RelayCommand(_ => Smazat(), _ => VybranaRezervace?.CasDo > DateTime.Now);
            MistnostiCommand = new RelayCommand(_ => OtevritCiselnik(true));
            ZamestnanciCommand = new RelayCommand(_ => OtevritCiselnik(false));
        }

        public ICommand AktualizovatCommand { get; }
        public ICommand VyhledatCommand { get; }
        public ICommand PridatCommand { get; }
        public ICommand ZmenitCommand { get; }
        public ICommand SmazatCommand { get; }
        public ICommand MistnostiCommand { get; }
        public ICommand ZamestnanciCommand { get; }

        public FiltrTerminu Termin { get; set; }
        public ObservableCollection<PolozkaFiltru> Mistnosti { get; private set; } = [];
        public ObservableCollection<PolozkaFiltru> Zamestnanci { get; private set; } = [];
        public ObservableCollection<Rezervace> Rezervace { get; } = [];
        public ICollectionView RezervaceView { get; }
        public PolozkaFiltru? FiltrMistnosti { get; set; }
        public PolozkaFiltru? FiltrZamestnance { get; set; }
        public Rezervace? VybranaRezervace { get; set; }
        public bool PrazdnyPrehled => RezervaceView.IsEmpty;

        private void OnVybranaRezervaceChanged() => RelayCommand.ObnovitDostupnost();

        private void Nacist(bool nacistCiselniky)
        {
            int? rezervaceId = VybranaRezervace?.RezervaceId;

            try
            {
                var vysledky = Globals.context.Rezervace.AsNoTracking()
                    .Include(r => r.Mistnost)
                    .Include(r => r.Zamestnanec)
                    .ToList();

                if (nacistCiselniky)
                    NacistCiselniky();

                Rezervace.Clear();
                foreach (var rezervace in vysledky)
                    Rezervace.Add(rezervace);

                PouzitFiltr(rezervaceId);
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(_dialogy, "Přehled se nepodařilo načíst.", chyba);
            }
        }

        private void NacistCiselniky()
        {
            int? mistnostId = FiltrMistnosti?.Id;
            int? zamestnanecId = FiltrZamestnance?.Id;

            var mistnosti = Globals.context.Mistnosti.AsNoTracking()
                .OrderBy(m => m.NazevMistnosti).ThenBy(m => m.MistnostiId)
                .Select(m => new PolozkaFiltru(m.MistnostiId, m.NazevMistnosti)).ToList();
            var zamestnanci = Globals.context.Zamestnanci.AsNoTracking()
                .OrderBy(z => z.Prijmeni).ThenBy(z => z.Jmeno).ThenBy(z => z.ZamestnanciId)
                .Select(z => new PolozkaFiltru(z.ZamestnanciId, z.Jmeno + " " + z.Prijmeni)).ToList();

            mistnosti.Insert(0, new(null, "Všechny"));
            zamestnanci.Insert(0, new(null, "Všichni"));
            Mistnosti = new(mistnosti);
            Zamestnanci = new(zamestnanci);
            FiltrMistnosti = mistnosti.FirstOrDefault(m => m.Id == mistnostId) ?? mistnosti[0];
            FiltrZamestnance = zamestnanci.FirstOrDefault(z => z.Id == zamestnanecId) ?? zamestnanci[0];
        }

        private void PouzitFiltr(int? rezervaceId)
        {
            _pouzityFiltr = new(Termin, FiltrMistnosti?.Id, FiltrZamestnance?.Id, DateTime.Now);

            // Změna řazení uvnitř DeferRefresh vyvolá jedno společné přefiltrování.
            using (RezervaceView.DeferRefresh())
            {
                var smer = Termin == FiltrTerminu.Historie ? ListSortDirection.Descending : ListSortDirection.Ascending;
                RezervaceView.SortDescriptions.Clear();
                RezervaceView.SortDescriptions.Add(new(nameof(DataEntity.Data.Rezervace.CasOd), smer));
                RezervaceView.SortDescriptions.Add(new(nameof(DataEntity.Data.Rezervace.RezervaceId), ListSortDirection.Ascending));
            }

            VybranaRezervace = RezervaceView.OfType<Rezervace>().FirstOrDefault(r => r.RezervaceId == rezervaceId);
            OnPropertyChanged(nameof(PrazdnyPrehled));
        }

        private bool OdpovidaFiltru(object polozka)
        {
            if (polozka is not Rezervace rezervace)
                return false;

            var filtr = _pouzityFiltr;
            if (filtr.MistnostId is int mistnostId && rezervace.MistnostiId != mistnostId)
                return false;
            if (filtr.ZamestnanecId is int zamestnanecId && rezervace.ZamestnanciId != zamestnanecId)
                return false;

            return filtr.Termin switch
            {
                FiltrTerminu.Budouci => rezervace.CasOd > filtr.Nyni,
                FiltrTerminu.Historie => rezervace.CasDo <= filtr.Nyni,
                _ => true
            };
        }

        private readonly record struct FiltrPrehledu(FiltrTerminu Termin, int? MistnostId, int? ZamestnanecId, DateTime Nyni);

        private void OtevritRezervaci(int? id)
        {
            try
            {
                var rezervace = id.HasValue ? Globals.context.Rezervace.Find(id.Value) : null;
                if (id.HasValue && rezervace is null)
                {
                    _dialogy.Informace("Vybraná rezervace už neexistuje.", "Záznam se změnil");
                    Nacist(false);
                    return;
                }

                if (_otevritEditor(rezervace))
                    Nacist(false);
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(_dialogy, "Formulář rezervace se nepodařilo načíst.", chyba);
            }
            finally
            {
                Globals.UvolnitNactene<Rezervace>();
            }
        }

        private void Smazat()
        {
            if (VybranaRezervace is not { } rezervace)
                return;

            if (rezervace.CasDo <= DateTime.Now)
            {
                _dialogy.Informace("Uskutečněnou rezervaci nelze smazat.", "Historie rezervací");
                Nacist(false);
                return;
            }

            var text = $"Smazat rezervaci místnosti {rezervace.Mistnost.NazevMistnosti} od {rezervace.CasOd:dd.MM.yyyy HH:mm}?";
            if (!_dialogy.Potvrdit(text, "Smazat rezervaci"))
                return;

            var zaznam = Globals.context.Rezervace.Remove(new Rezervace
            {
                RezervaceId = rezervace.RezervaceId,
                RowVersion = rezervace.RowVersion
            });
            try
            {
                Globals.UlozitData(_dialogy);
            }
            finally
            {
                if (zaznam.State == EntityState.Deleted)
                    zaznam.State = EntityState.Detached;
            }

            Nacist(false);
        }

        private void OtevritCiselnik(bool mistnosti)
        {
            try
            {
                _otevritCiselnik(mistnosti);
                Nacist(true);
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(_dialogy, "Číselník se nepodařilo načíst.", chyba);
            }
            finally
            {
                if (mistnosti)
                    Globals.UvolnitNactene<Mistnosti>();
                else
                    Globals.UvolnitNactene<Zamestnanci>();
            }
        }
    }
}
