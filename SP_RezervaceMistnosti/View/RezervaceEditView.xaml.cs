using System.Windows.Controls;

namespace SP_RezervaceMistnosti.View
{
    public partial class RezervaceEditView : UserControl
    {
        public RezervaceEditView()
        {
            InitializeComponent();
        }

        private void NeplatneDatum(object sender, DatePickerDateValidationErrorEventArgs e)
        {
            if (sender is DatePicker vyber)
                vyber.SetCurrentValue(DatePicker.SelectedDateProperty, null);
        }
    }
}
