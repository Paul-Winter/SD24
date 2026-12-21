using System.Windows;
using System.Windows.Input;

namespace TeacherScheduleApp
{
    public partial class PinWindow : Window
    {
        public string EnteredPin => PinBox.Password;

        public PinWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => PinBox.Focus();
        }

        private void PinBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !char.IsDigit(e.Text, 0);
        }

        private void PinBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) Ok_Click(sender, e);
            if (e.Key == Key.Escape) Cancel_Click(sender, e);
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (PinBox.Password.Length != 4)
            {
                MessageBox.Show("PIN-код должен состоять из 4 цифр.", "Проверка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                PinBox.Focus();
                return;
            }
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}