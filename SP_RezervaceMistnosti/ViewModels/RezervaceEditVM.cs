using DataEntity.Data;
using Microsoft.EntityFrameworkCore;
using Sklad;
using SP_RezervaceMistnosti.Helpers;
using System.Collections.ObjectModel;
using System.Data.Common;
using System.Globalization;
using System.Windows.Input;

namespace SP_RezervaceMistnosti.ViewModels
{
    internal sealed class RezervaceEditVM : EditorVM
    {
        private static readonly string[] FormatyCasu = ["H:mm", "H:mm:ss", "H:mm:ss.FFFFFFF"];
        private readonly Rezervace _rezervace;
        private readonly DateTime _puvodniCasOd;
        private readonly DateTime _puvodniCasDo;
        private readonly int _puvodniMistnostId;
        private int? _preferovanaMistnostId;
        private StavFormulare _puvodniStav;

        public RezervaceEditVM(Rezervace? rezervace, IDialogy dialogy, string nazev)
            : base(dialogy, zavritPoUlozeni: true)
        {
            Nazev = nazev;
            VyhledatCommand = new RelayCommand(_ => Vyhledat());
            var nyni = DateTime.Now;
            var zacatek = nyni.Date.AddHours(nyni.Hour + 1);
            _rezervace = rezervace ?? new Rezervace
            {
                CasOd = zacatek,
                CasDo = zacatek.AddHours(1)
            };
            DatumOd = _rezervace.CasOd.Date;
            DatumDo = _rezervace.CasDo.Date;
            _puvodniCasOd = _rezervace.CasOd;
            _puvodniCasDo = _rezervace.CasDo;
            _puvodniMistnostId = _rezervace.MistnostiId;
            CasOd = FormatovatCas(_rezervace.CasOd);
            CasDo = FormatovatCas(_rezervace.CasDo);
            Ucel = _rezervace.Ucel;
            _preferovanaMistnostId = rezervace?.MistnostiId;

            Zamestnanci = new(Globals.context.Zamestnanci.AsNoTracking()
                .OrderBy(z => z.Prijmeni).ThenBy(z => z.Jmeno).ThenBy(z => z.ZamestnanciId).ToList());
            VybranyZamestnanec = Zamestnanci.FirstOrDefault(z => z.ZamestnanciId == rezervace?.ZamestnanciId);
            NacistDostupneMistnosti();
            _puvodniStav = ZachytitStav();
        }

        public string Nazev { get; }
        public ICommand VyhledatCommand { get; }
        private bool JeNova => _rezervace.RezervaceId == 0;
        public ObservableCollection<Zamestnanci> Zamestnanci { get; }
        public ObservableCollection<Mistnosti> DostupneMistnosti { get; private set; } = [];
        public string StavHledani { get; private set; } = string.Empty;
        public string ChybaFormulare { get; private set; } = string.Empty;

        public DateTime? DatumOd { get; set; }
        public DateTime? DatumDo { get; set; }
        public string CasOd { get; set; } = string.Empty;
        public string CasDo { get; set; } = string.Empty;
        public string MinimalniKapacita { get; set; } = "1";
        public Mistnosti? VybranaMistnost { get; set; }
        public Zamestnanci? VybranyZamestnanec { get; set; }
        public string Ucel { get; set; } = string.Empty;

        private void OnDatumOdChanged() => ZrusitVysledky();
        private void OnDatumDoChanged() => ZrusitVysledky();
        private void OnCasOdChanged() => ZrusitVysledky();
        private void OnCasDoChanged() => ZrusitVysledky();
        private void OnMinimalniKapacitaChanged() => ZrusitVysledky();

        private void OnVybranaMistnostChanged()
        {
            if (VybranaMistnost is not null)
                _preferovanaMistnostId = VybranaMistnost.MistnostiId;
        }

        protected override bool MaZmeny() => ZachytitStav() != _puvodniStav || Globals.context.ChangeTracker.HasChanges();

        protected override bool PripravitUlozeni()
        {
            ChybaFormulare = OveritUlozeni() ?? string.Empty;
            return ChybaFormulare.Length == 0;
        }

        protected override void PoUlozeni() => _puvodniStav = ZachytitStav();

        private StavFormulare ZachytitStav() => new(DatumOd, DatumDo, CasOd, CasDo, MinimalniKapacita,
            VybranaMistnost?.MistnostiId, VybranyZamestnanec?.ZamestnanciId, Ucel);

        private readonly record struct StavFormulare(DateTime? DatumOd, DateTime? DatumDo, string CasOd,
            string CasDo, string Kapacita, int? Mistnost, int? Zamestnanec, string Ucel);

        private void Vyhledat()
        {
            ChybaFormulare = string.Empty;
            try
            {
                NacistDostupneMistnosti();
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(Dialogy, "Místnosti se nepodařilo vyhledat.", chyba);
            }
        }

        private void NacistDostupneMistnosti()
        {
            var chyba = ZkontrolovatTermin(out var od, out var konec, out int kapacita);
            if (chyba is not null)
            {
                ZrusitVysledky(chyba);
                return;
            }

            var mistnosti = DotazNaDostupneMistnosti(od, konec, kapacita)
                .OrderBy(m => m.NazevMistnosti).ThenBy(m => m.MistnostiId).ToList();
            DostupneMistnosti = new(mistnosti);
            VybranaMistnost = mistnosti.FirstOrDefault(m => m.MistnostiId == _preferovanaMistnostId);
            StavHledani = mistnosti.Count == 0
                ? "Pro zadaný termín a kapacitu není žádná místnost dostupná."
                : string.Empty;
        }

        private string? OveritUlozeni()
        {
            var chyba = ZkontrolovatTermin(out var od, out var konec, out int kapacita);
            if (chyba is not null)
                return chyba;

            if (VybranaMistnost is null)
                return "Vyhledejte dostupné místnosti a jednu vyberte.";
            if (VybranyZamestnanec is null)
                return "Vyberte zaměstnance.";
            if (string.IsNullOrWhiteSpace(Ucel))
                return "Vyplňte účel rezervace.";

            int mistnostId = VybranaMistnost.MistnostiId;
            if (!DotazNaDostupneMistnosti(od, konec, kapacita).Any(m => m.MistnostiId == mistnostId))
            {
                NacistDostupneMistnosti();
                return "Vybraná místnost už pro tento termín a kapacitu není dostupná.";
            }

            bool jeNova = JeNova;
            _rezervace.MistnostiId = mistnostId;
            _rezervace.ZamestnanciId = VybranyZamestnanec.ZamestnanciId;
            _rezervace.Ucel = Ucel.Trim();

            _rezervace.CasOd = od;
            _rezervace.CasDo = konec;

            if (jeNova && Globals.context.Entry(_rezervace).State == EntityState.Detached)
            {
                _rezervace.DatumVytvoreni = DateTime.Now;
                Globals.context.Rezervace.Add(_rezervace);
            }
            else if (!jeNova)
            {
                var entry = Globals.context.Entry(_rezervace);
                entry.Property(r => r.CasOd).IsModified = od != _puvodniCasOd;
                entry.Property(r => r.CasDo).IsModified = konec != _puvodniCasDo;
            }

            return null;
        }

        private void ZrusitVysledky(string zprava = "Pro změněný termín nebo kapacitu znovu vyhledejte místnosti.")
        {
            DostupneMistnosti.Clear();
            VybranaMistnost = null;
            StavHledani = zprava;
        }

        private string? ZkontrolovatTermin(out DateTime od, out DateTime konec, out int kapacita)
        {
            od = default;
            konec = default;
            kapacita = default;
            if (DatumOd is null || DatumDo is null)
                return "Zadejte datum zahájení i ukončení.";
            if (!TimeOnly.TryParseExact(CasOd.Trim(), FormatyCasu, CultureInfo.InvariantCulture, DateTimeStyles.None, out var casOd) ||
                !TimeOnly.TryParseExact(CasDo.Trim(), FormatyCasu, CultureInfo.InvariantCulture, DateTimeStyles.None, out var casDo))
                return "Zadejte časy ve formátu HH:mm, například 09:30.";
            if (!int.TryParse(MinimalniKapacita, out kapacita) || kapacita < 1)
                return "Minimální kapacita musí být kladné celé číslo.";

            od = DatumOd.Value.Date.Add(casOd.ToTimeSpan());
            konec = DatumDo.Value.Date.Add(casDo.ToTimeSpan());
            if (JeNova && od <= DateTime.Now)
                return "Zahájení nové rezervace musí být v budoucnosti.";

            bool bezeZmenyTerminu = !JeNova && od == _puvodniCasOd && konec == _puvodniCasDo;
            if (!bezeZmenyTerminu && konec <= od)
                return "Ukončení musí být pozdější než zahájení.";
            if (!bezeZmenyTerminu && konec - od > TimeSpan.FromHours(8))
                return "Rezervace smí trvat nejvýše 8 hodin.";
            return null;
        }

        private IQueryable<Mistnosti> DotazNaDostupneMistnosti(DateTime od, DateTime konec, int kapacita)
        {
            var rezervaceId = _rezervace.RezervaceId;
            var mistnosti = Globals.context.Mistnosti.AsNoTracking().Where(m => m.Kapacita >= kapacita);

            // U historie bez původních časů lze upravit detail ve stávající místnosti.
            if (!JeNova && od == _puvodniCasOd && konec == _puvodniCasDo
                && (konec <= od || konec - od > TimeSpan.FromHours(8)))
                return mistnosti.Where(m => m.MistnostiId == _puvodniMistnostId);

            return mistnosti.Where(m => !Globals.context.Rezervace.Any(r => r.RezervaceId != rezervaceId
                && r.MistnostiId == m.MistnostiId && r.CasOd < konec && od < r.CasDo));
        }

        private static string FormatovatCas(DateTime datum)
        {
            var format = datum.Ticks % TimeSpan.TicksPerMinute == 0 ? "HH:mm" : "HH:mm:ss.FFFFFFF";
            return datum.ToString(format, CultureInfo.InvariantCulture);
        }
    }
}
