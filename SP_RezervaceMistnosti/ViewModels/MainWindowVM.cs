using DataEntity;
using DataEntity.Data;
using Microsoft.EntityFrameworkCore;
using Sklad;
using SP_RezervaceMistnosti.Helpers;
using System.Collections.ObjectModel;
using System.Data.Common;
using System.Windows.Input;

namespace SP_RezervaceMistnosti.ViewModels
{
    public enum FiltrTerminu { Vsechny, Budouci, Historie }

    internal sealed record PolozkaFiltru(int? Id, string Nazev);

    internal sealed class MainWindowVM : BaseVM
    {
        private readonly IDialogy _dialogy;
        private readonly Func<RezervaceDbContext, Rezervace?, bool> _otevritEditor;
        private readonly Action<RezervaceDbContext, bool> _otevritCiselnik;

        public MainWindowVM(IDialogy dialogy, Func<RezervaceDbContext, Rezervace?, bool> otevritEditor,
            Action<RezervaceDbContext, bool> otevritCiselnik)
        {
            _dialogy = dialogy;
            _otevritEditor = otevritEditor;
            _otevritCiselnik = otevritCiselnik;

            AktualizovatCommand = new RelayCommand(_ => Nacist(true));
            VyhledatCommand = new RelayCommand(_ => Nacist(false));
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
        public ObservableCollection<Rezervace> Rezervace { get; private set; } = [];
        public PolozkaFiltru? FiltrMistnosti { get; set; }
        public PolozkaFiltru? FiltrZamestnance { get; set; }
        public Rezervace? VybranaRezervace { get; set; }
        public bool PrazdnyPrehled => Rezervace.Count == 0;

        private void OnVybranaRezervaceChanged() => RelayCommand.ObnovitDostupnost();

        private void Nacist(bool nacistCiselniky)
        {
            try
            {
                using var db = new RezervaceDbContext();
                Nacist(db, Termin, nacistCiselniky);
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(_dialogy, "Přehled se nepodařilo načíst.", chyba);
            }
        }

        private void Nacist(RezervaceDbContext db, FiltrTerminu termin, bool nacistCiselniky)
        {
            int? mistnostId = FiltrMistnosti?.Id;
            int? zamestnanecId = FiltrZamestnance?.Id;
            int? rezervaceId = VybranaRezervace?.RezervaceId;

            if (nacistCiselniky)
            {
                var mistnosti = db.Mistnosti.AsNoTracking()
                    .OrderBy(m => m.NazevMistnosti).ThenBy(m => m.MistnostiId)
                    .Select(m => new PolozkaFiltru(m.MistnostiId, m.NazevMistnosti)).ToList();
                var zamestnanci = db.Zamestnanci.AsNoTracking()
                    .OrderBy(z => z.Prijmeni).ThenBy(z => z.Jmeno).ThenBy(z => z.ZamestnanciId)
                    .Select(z => new PolozkaFiltru(z.ZamestnanciId, z.Jmeno + " " + z.Prijmeni)).ToList();

                mistnosti.Insert(0, new(null, "Všechny"));
                zamestnanci.Insert(0, new(null, "Všichni"));
                Mistnosti = new(mistnosti);
                Zamestnanci = new(zamestnanci);
                FiltrMistnosti = mistnosti.FirstOrDefault(m => m.Id == mistnostId) ?? mistnosti[0];
                FiltrZamestnance = zamestnanci.FirstOrDefault(z => z.Id == zamestnanecId) ?? zamestnanci[0];
            }

            var nyni = DateTime.Now;
            IQueryable<Rezervace> dotaz = db.Rezervace.AsNoTracking()
                .Include(r => r.Mistnost)
                .Include(r => r.Zamestnanec);

            dotaz = termin switch
            {
                FiltrTerminu.Budouci => dotaz.Where(r => r.CasOd > nyni),
                FiltrTerminu.Historie => dotaz.Where(r => r.CasDo <= nyni),
                _ => dotaz
            };

            if (FiltrMistnosti?.Id is int vybranaMistnostId)
                dotaz = dotaz.Where(r => r.MistnostiId == vybranaMistnostId);
            if (FiltrZamestnance?.Id is int vybranyZamestnanecId)
                dotaz = dotaz.Where(r => r.ZamestnanciId == vybranyZamestnanecId);

            var rezervace = termin == FiltrTerminu.Historie
                ? dotaz.OrderByDescending(r => r.CasOd)
                : dotaz.OrderBy(r => r.CasOd);

            var vysledky = rezervace.ThenBy(r => r.RezervaceId).ToList();
            Rezervace = new(vysledky);
            VybranaRezervace = vysledky.FirstOrDefault(r => r.RezervaceId == rezervaceId);
            OnPropertyChanged(nameof(PrazdnyPrehled));
        }

        private void OtevritRezervaci(int? id)
        {
            try
            {
                using var db = new RezervaceDbContext();
                var rezervace = id.HasValue ? db.Rezervace.Find(id.Value) : null;
                if (id.HasValue && rezervace is null)
                {
                    _dialogy.Informace("Vybraná rezervace už neexistuje.", "Záznam se změnil");
                    Nacist(false);
                    return;
                }

                if (_otevritEditor(db, rezervace))
                    Nacist(false);
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(_dialogy, "Formulář rezervace se nepodařilo načíst.", chyba);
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

            using var db = new RezervaceDbContext();
            db.Rezervace.Remove(new Rezervace { RezervaceId = rezervace.RezervaceId, RowVersion = rezervace.RowVersion });
            Globals.UlozitData(db, _dialogy);
            Nacist(false);
        }

        private void OtevritCiselnik(bool mistnosti)
        {
            try
            {
                using var db = new RezervaceDbContext();
                _otevritCiselnik(db, mistnosti);
                Nacist(true);
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(_dialogy, "Číselník se nepodařilo načíst.", chyba);
            }
        }
    }
}
