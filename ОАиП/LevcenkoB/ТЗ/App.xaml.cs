using System;
using System.Windows;

namespace TeacherScheduleApp
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                DbInitializer.Initialize();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка инициализации БД:\n" + ex.Message, "Ошибка БД",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(-1);
                return;
            }

            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var roleWindow = new RoleSelectionWindow();
            if (roleWindow.ShowDialog() != true)
            {
                Shutdown();
                return;
            }

            Window startWindow;
            if (Session.IsAdmin)
                startWindow = new AdminPanelWindow();
            else
                startWindow = new MainWindow();

            MainWindow = startWindow;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            startWindow.Show();
        }
    }
}