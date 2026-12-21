using System;
using System.Data;
using System.Windows;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class ManagersWindow : Window
    {
        private readonly string connectionString =
            "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";

        public ManagersWindow()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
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
                    ManagersGrid.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки менеджеров: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            string name = txtName.Text.Trim();
            if (name.Length == 0)
            {
                MessageBox.Show("Введите ФИО менеджера.", "Проверка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(
                        "INSERT INTO managers (full_name) VALUES (@name);", conn))
                    {
                        cmd.Parameters.AddWithValue("name", name);
                        cmd.ExecuteNonQuery();
                    }
                }
                txtName.Clear();
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка добавления: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (ManagersGrid.SelectedItem == null) return;
            DataRowView row = (DataRowView)ManagersGrid.SelectedItem;
            int id = Convert.ToInt32(row["id"]);

            try
            {
                using (var conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(
                        "UPDATE managers SET is_deleted = TRUE WHERE id = @id;", conn))
                    {
                        cmd.Parameters.AddWithValue("id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}