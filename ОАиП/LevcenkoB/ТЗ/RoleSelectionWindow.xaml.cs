using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class RoleSelectionWindow : Window
    {
        private readonly string connectionString =
            "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";

        public RoleSelectionWindow()
        {
            InitializeComponent();
        }

        private void ManagerButton_Click(object sender, RoutedEventArgs e)
        {
            string managerName = SelectManager();
            if (managerName == null) return;

            Session.CurrentRole = UserRole.Manager;
            Session.CurrentManagerName = managerName;
            DialogResult = true;
            Close();
        }

        private string SelectManager()
        {
            try
            {
                using (var conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    var adapter = new NpgsqlDataAdapter(
                        "SELECT id, full_name FROM managers WHERE is_deleted = FALSE ORDER BY full_name;", conn);
                    var dt = new DataTable();
                    adapter.Fill(dt);

                    if (dt.Rows.Count == 0)
                    {
                        MessageBox.Show("Нет ни одного менеджера. Администратор должен добавить менеджера.",
                            "Нет менеджеров", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return null;
                    }

                    Window dialog = new Window
                    {
                        Title = "Выбор менеджера",
                        Width = 380,
                        Height = 220,
                        WindowStartupLocation = WindowStartupLocation.CenterOwner,
                        Owner = this,
                        ResizeMode = ResizeMode.NoResize,
                        Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#F3F4F6"),
                        FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
                    };

                    var grid = new Grid { Margin = new Thickness(16) };
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                    var lbl = new TextBlock
                    {
                        Text = "Выберите менеджера:",
                        FontSize = 14,
                        FontWeight = FontWeights.SemiBold,
                        Margin = new Thickness(0, 0, 0, 8)
                    };
                    Grid.SetRow(lbl, 0);
                    grid.Children.Add(lbl);

                    var combo = new ComboBox
                    {
                        DisplayMemberPath = "full_name",
                        SelectedValuePath = "id",
                        ItemsSource = dt.DefaultView,
                        Height = 32
                    };
                    Grid.SetRow(combo, 1);
                    grid.Children.Add(combo);

                    var btnPanel = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = HorizontalAlignment.Right
                    };
                    var btnOk = new Button { Content = "Войти", Width = 90, Height = 32, Background = System.Windows.Media.Brushes.Indigo, Foreground = System.Windows.Media.Brushes.White, BorderThickness = new Thickness(0), Margin = new Thickness(0, 0, 8, 0) };
                    var btnCancel = new Button { Content = "Отмена", Width = 90, Height = 32, Background = System.Windows.Media.Brushes.Gray, Foreground = System.Windows.Media.Brushes.White, BorderThickness = new Thickness(0) };
                    btnPanel.Children.Add(btnOk);
                    btnPanel.Children.Add(btnCancel);
                    Grid.SetRow(btnPanel, 3);
                    grid.Children.Add(btnPanel);

                    dialog.Content = grid;

                    btnOk.Click += (s, args) =>
                    {
                        if (combo.SelectedValue == null)
                        {
                            MessageBox.Show("Выберите менеджера.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                        dialog.DialogResult = true;
                    };
                    btnCancel.Click += (s, args) => dialog.DialogResult = false;

                    if (dialog.ShowDialog() == true)
                    {
                        Session.CurrentManagerId = Convert.ToInt32(combo.SelectedValue);
                        return Convert.ToString(((DataRowView)combo.SelectedItem)["full_name"]);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка выбора менеджера: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return null;
        }

        private void AdminButton_Click(object sender, RoutedEventArgs e)
        {
            PinWindow pinWindow = new PinWindow { Owner = this };
            if (pinWindow.ShowDialog() == true)
            {
                if (pinWindow.EnteredPin == Session.AdminPin)
                {
                    Session.CurrentRole = UserRole.Admin;
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Неверный PIN-код. Доступ запрещён.", "Ошибка доступа",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }
    }
}