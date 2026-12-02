using DataEntity;
using DataEntity.Data;
using DataEntity.Data.Base;
using Microsoft.EntityFrameworkCore;
using Sklad;
using SP_RezervaceMistnosti.Helpers;
using System.ComponentModel;
using System.Data.Common;
using System.Windows.Data;
using System.Windows.Input;

namespace SP_RezervaceMistnosti.ViewModels
{
    internal sealed class CiselnikVM : EditorVM
    {
        private readonly Func<bool> _dokoncitEditaci;
        private readonly Action _zrusitEditaci;

        public CiselnikVM(RezervaceDbContext db, bool mistnosti, IDialogy dialogy, string nazev,
            Func<bool> dokoncitEditaci, Action zrusitEditaci) : base(db, dialogy, zavritPoUlozeni: false)
        {
            Nazev = nazev;
            _dokoncitEditaci = dokoncitEditaci;
            _zrusitEditaci = zrusitEditaci;

            if (mistnosti)
            {
                db.Mistnosti.OrderBy(m => m.MistnostiId).Load();
                Polozky = CollectionViewSource.GetDefaultView(db.Mistnosti.Local.ToObservableCollection());
            }
            else
            {
                db.Zamestnanci.OrderBy(z => z.ZamestnanciId).Load();
                Polozky = CollectionViewSource.GetDefaultView(db.Zamestnanci.Local.ToObservableCollection());
            }

            NavigovatCommand = new RelayCommand(Navigovat, MuzeNavigovat);
            SmazatCommand = new RelayCommand(_ => Smazat(), _ => VybranyZaznam is BaseModel);
            Polozky.CollectionChanged += (_, _) => AktualizovatPozici();
            VybranyZaznam = Polozky.OfType<BaseModel>().FirstOrDefault();
        }

        public string Nazev { get; }
        public ICollectionView Polozky { get; }
        public object? VybranyZaznam { get; set; }
        public ICommand NavigovatCommand { get; }
        public ICommand SmazatCommand { get; }
        public string Vysledek { get; private set; } = string.Empty;

        public string Pozice
        {
            get
            {
                var radky = Polozky.OfType<BaseModel>().ToList();
                return $"{VybranyIndex(radky) + 1} z {radky.Count}";
            }
        }

        public void ZacitEditaci() => Vysledek = string.Empty;

        protected override bool MaZmeny() => !_dokoncitEditaci() || Db.ChangeTracker.HasChanges();

        protected override bool PripravitUlozeni()
        {
            Vysledek = string.Empty;
            if (_dokoncitEditaci())
                return true;

            Dialogy.Varovani("Opravte neplatnou hodnotu v upravovaném řádku.", "Zkontrolujte údaje");
            return false;
        }

        protected override void PoUlozeni() => Vysledek = "Změny uloženy.";

        private void OnVybranyZaznamChanged() => AktualizovatPozici();

        private void AktualizovatPozici()
        {
            OnPropertyChanged(nameof(Pozice));
            RelayCommand.ObnovitDostupnost();
        }

        private int VybranyIndex(List<BaseModel> radky) =>
            VybranyZaznam is BaseModel zaznam ? radky.IndexOf(zaznam) : -1;

        private int CilNavigace(object? smer, List<BaseModel> radky)
        {
            int index = VybranyIndex(radky);
            return smer switch
            {
                "Prvni" when index != 0 => 0,
                "Predchozi" => index - 1,
                "Dalsi" => index + 1,
                "Posledni" when index != radky.Count - 1 => radky.Count - 1,
                _ => -1
            };
        }

        private bool MuzeNavigovat(object? smer)
        {
            var radky = Polozky.OfType<BaseModel>().ToList();
            int cil = CilNavigace(smer, radky);
            return cil >= 0 && cil < radky.Count;
        }

        private void Navigovat(object? smer)
        {
            if (!_dokoncitEditaci())
                return;

            var radky = Polozky.OfType<BaseModel>().ToList();
            int cil = CilNavigace(smer, radky);
            if (cil >= 0 && cil < radky.Count)
                VybranyZaznam = radky[cil];
        }

        private void Smazat()
        {
            if (VybranyZaznam is not BaseModel zaznam)
                return;

            try
            {
                bool maRezervace = zaznam switch
                {
                    Mistnosti { MistnostiId: > 0 } mistnost => Db.Rezervace.Any(r => r.MistnostiId == mistnost.MistnostiId),
                    Zamestnanci { ZamestnanciId: > 0 } zamestnanec => Db.Rezervace.Any(r => r.ZamestnanciId == zamestnanec.ZamestnanciId),
                    _ => false
                };

                if (maRezervace)
                {
                    Dialogy.Informace("Tento záznam nelze smazat, protože k němu existuje rezervace.", "Záznam se používá");
                    return;
                }
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(Dialogy, "Záznam se nepodařilo ověřit.", chyba);
                return;
            }

            if (!Dialogy.Potvrdit($"Smazat záznam „{zaznam}“? Změna se projeví po uložení.", "Smazat záznam"))
                return;

            _zrusitEditaci();
            if (Db.Entry(zaznam).State != EntityState.Detached)
                Db.Remove(zaznam);
            Vysledek = "Smazání potvrďte tlačítkem Uložit.";
        }
    }
}
