using System;
using System.Data;
using System.Windows;
using System.Windows.Input;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class TeachersListWindow : Window
    {
        private readonly string connectionString = "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";

        public TeachersListWindow()
        {
            InitializeComponent();
            LoadTeachers();
        }

        private void LoadTeachers()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            id AS ""ID"", 
                            full_name AS ""ФИО"", 
                            experience_years || ' лет' AS ""Стаж"", 
                            specialization AS ""Специализация""
                        FROM teachers
                        WHERE is_deleted = FALSE
                        ORDER BY full_name;";

                    NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    TeachersGrid.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке списка: " + ex.Message);
            }
        }

        private int? GetSelectedTeacherId()
        {
            if (TeachersGrid.SelectedItem == null) return null;
            DataRowView row = TeachersGrid.SelectedItem as DataRowView;
            if (row == null) return null;
            return Convert.ToInt32(row["ID"]);
        }

        private void TeachersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            int? id = GetSelectedTeacherId();
            if (id == null) return;
            TeacherWindow profileWindow = new TeacherWindow(id.Value);
            profileWindow.ShowDialog();
            LoadTeachers();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            TeacherEditWindow edit = new TeacherEditWindow(0);
            edit.Owner = this;
            if (edit.ShowDialog() == true)
                LoadTeachers();
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            int? id = GetSelectedTeacherId();
            if (id == null)
            {
                MessageBox.Show("Выберите преподавателя в списке.", "Редактирование", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            TeacherEditWindow edit = new TeacherEditWindow(id.Value);
            edit.Owner = this;
            if (edit.ShowDialog() == true)
                LoadTeachers();
        }

        private void DismissButton_Click(object sender, RoutedEventArgs e)
        {
            int? id = GetSelectedTeacherId();
            if (id == null)
            {
                MessageBox.Show("Выберите преподавателя в списке.", "Увольнение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                int lessonsCount = 0;
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (NpgsqlCommand cmd = new NpgsqlCommand(
                        "SELECT COUNT(*) FROM schedule WHERE teacher_id=@id AND is_deleted = FALSE;", conn))
                    {
                        cmd.Parameters.AddWithValue("id", id.Value);
                        lessonsCount = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }

                string message = lessonsCount > 0
                    ? "У преподавателя есть " + lessonsCount + " активных пар. Преподаватель будет перемещён в корзину, пары останутся, но не будут показываться в активном расписании. Продолжить?"
                    : "Переместить выбранного преподавателя в корзину?";
                if (MessageBox.Show(message, "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    return;

                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (NpgsqlCommand cmd = new NpgsqlCommand(
                        "UPDATE teachers SET is_deleted = TRUE WHERE id=@id;", conn))
                    {
                        cmd.Parameters.AddWithValue("id", id.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadTeachers();
                MessageBox.Show("Преподаватель перемещён в корзину. Восстановить можно в панели администратора.",
                    "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при увольнении: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadTeachers();
        }
    }
}