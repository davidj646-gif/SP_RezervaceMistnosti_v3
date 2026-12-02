using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SP_RezervaceMistnosti.ViewModels
{
    internal abstract class BaseVM : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
