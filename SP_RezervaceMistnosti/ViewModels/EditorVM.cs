using Sklad;
using SP_RezervaceMistnosti.Helpers;
using System.Data.Common;
using System.Windows.Input;

namespace SP_RezervaceMistnosti.ViewModels
{
    internal abstract class EditorVM : BaseVM
    {
        protected EditorVM(IDialogy dialogy, bool zavritPoUlozeni)
        {
            Dialogy = dialogy;
            UlozitCommand = new RelayCommand(_ =>
            {
                if (Ulozit() && zavritPoUlozeni)
                    ZavritPozadovano?.Invoke();
            });
            ZavritCommand = new RelayCommand(_ => ZavritPozadovano?.Invoke());
        }

        protected IDialogy Dialogy { get; }
        public ICommand UlozitCommand { get; }
        public ICommand ZavritCommand { get; }
        public bool Ulozeno { get; private set; }
        public event Action? ZavritPozadovano;

        public bool PovolitZavreni() => Globals.PovolitZavreni(Dialogy, MaZmeny(), Ulozit, PredVracenim);

        protected abstract bool MaZmeny();
        protected abstract bool PripravitUlozeni();
        protected abstract void PoUlozeni();
        protected virtual void PredVracenim() { }

        private bool Ulozit()
        {
            try
            {
                if (!PripravitUlozeni() || !Globals.UlozitData(Dialogy))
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
