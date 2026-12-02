using System.Windows;

namespace SP_RezervaceMistnosti.Helpers
{
    internal enum VolbaZmen { Ulozit, Zahodit, Pokracovat }

    internal interface IDialogy
    {
        void Informace(string text, string titulek);
        void Varovani(string text, string titulek);
        void Chyba(string text, string titulek);
        bool Potvrdit(string text, string titulek);
        VolbaZmen NeulozeneZmeny();
    }

    internal sealed class Dialogy(Window? vlastnik) : IDialogy
    {
        public void Informace(string text, string titulek) =>
            Zobrazit(text, titulek, MessageBoxButton.OK, MessageBoxImage.Information, MessageBoxResult.OK);

        public void Varovani(string text, string titulek) =>
            Zobrazit(text, titulek, MessageBoxButton.OK, MessageBoxImage.Warning, MessageBoxResult.OK);

        public void Chyba(string text, string titulek) =>
            Zobrazit(text, titulek, MessageBoxButton.OK, MessageBoxImage.Error, MessageBoxResult.OK);

        public bool Potvrdit(string text, string titulek) =>
            Zobrazit(text, titulek, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)
                == MessageBoxResult.Yes;

        public VolbaZmen NeulozeneZmeny() =>
            Zobrazit("Uložit změny před zavřením?", "Neuložené změny",
                MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) switch
            {
                MessageBoxResult.Yes => VolbaZmen.Ulozit,
                MessageBoxResult.No => VolbaZmen.Zahodit,
                _ => VolbaZmen.Pokracovat
            };

        private MessageBoxResult Zobrazit(string text, string titulek, MessageBoxButton tlacitka,
            MessageBoxImage ikona, MessageBoxResult vychozi) => vlastnik is null
                ? MessageBox.Show(text, titulek, tlacitka, ikona, vychozi)
                : MessageBox.Show(vlastnik, text, titulek, tlacitka, ikona, vychozi);
    }
}
