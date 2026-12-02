using DataEntity;
using Sklad;
using SP_RezervaceMistnosti.Helpers;
using System.Data.Common;
using System.Windows.Input;

namespace SP_RezervaceMistnosti.ViewModels
{
    internal abstract class EditorVM : BaseVM
    {
        protected EditorVM(RezervaceDbContext db, IDialogy dialogy, bool zavritPoUlozeni)
        {
            Db = db;
            Dialogy = dialogy;
            UlozitCommand = new RelayCommand(_ =>
            {
                if (Ulozit() && zavritPoUlozeni)
                    ZavritPozadovano?.Invoke();
            });
            ZavritCommand = new RelayCommand(_ => ZavritPozadovano?.Invoke());
        }

        protected RezervaceDbContext Db { get; }
        protected IDialogy Dialogy { get; }
        public ICommand UlozitCommand { get; }
        public ICommand ZavritCommand { get; }
        public bool Ulozeno { get; private set; }
        public event Action? ZavritPozadovano;

        public bool PovolitZavreni() => Globals.PovolitZavreni(Db, Dialogy, MaZmeny(), Ulozit);

        protected abstract bool MaZmeny();
        protected abstract bool PripravitUlozeni();
        protected abstract void PoUlozeni();

        private bool Ulozit()
        {
            try
            {
                if (!PripravitUlozeni() || !Globals.UlozitData(Db, Dialogy))
                    return false;

                Ulozeno = true;
                PoUlozeni();
                return true;
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(Dialogy, "Změny se nepodařilo ověřit.", chyba);
                return false;
            }
        }
    }
}
