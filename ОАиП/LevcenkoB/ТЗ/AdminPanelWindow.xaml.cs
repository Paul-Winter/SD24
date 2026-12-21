using System.Windows;

namespace TeacherScheduleApp
{
    public partial class AdminPanelWindow : Window
    {
        public AdminPanelWindow()
        {
            InitializeComponent();
        }

        private void Managers_Click(object sender, RoutedEventArgs e)
        {
            new ManagersWindow().ShowDialog();
        }

        private void Trash_Click(object sender, RoutedEventArgs e)
        {
            new TrashWindow().ShowDialog();
        }

        private void Teachers_Click(object sender, RoutedEventArgs e)
        {
            new TeachersListWindow().ShowDialog();
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}