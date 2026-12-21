using System;
using System.Data;
using System.Windows;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class TrashWindow : Window
    {
        private readonly string connectionString =
            "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";

        public TrashWindow()
        {
            InitializeComponent();
            LoadAll();
        }

        private void LoadAll()
        {
            LoadTable("SELECT id, lesson_date, start_time, end_time, status, lesson_type FROM schedule WHERE is_deleted = TRUE ORDER BY lesson_date DESC;", LessonsGrid);
            LoadTable("SELECT id, full_name, experience_years, specialization FROM teachers WHERE is_deleted = TRUE ORDER BY full_name;", TeachersGrid);
            LoadTable("SELECT id, name, assessment_type FROM subjects WHERE is_deleted = TRUE ORDER BY name;", SubjectsGrid);
            LoadTable("SELECT id, number, capacity, room_type FROM classrooms WHERE is_deleted = TRUE ORDER BY number;", ClassroomsGrid);
            LoadTable("SELECT id, holiday_date, title, day_type FROM holidays WHERE is_deleted = TRUE ORDER BY holiday_date;", HolidaysGrid);
        }

        private void LoadTable(string sql, System.Windows.Controls.DataGrid grid)
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                var adapter = new NpgsqlDataAdapter(sql, conn);
                var dt = new DataTable();
                adapter.Fill(dt);
                grid.ItemsSource = dt.DefaultView;
            }
        }

        private int? GetSelectedId(System.Windows.Controls.DataGrid grid)
        {
            if (grid.SelectedItem == null) return null;
            var row = grid.SelectedItem as DataRowView;
            if (row == null) return null;
            return Convert.ToInt32(row["id"]);
        }

        private void Restore(string table, System.Windows.Controls.DataGrid grid)
        {
            int? id = GetSelectedId(grid);
            if (id == null)
            {
                MessageBox.Show("Выберите запись.", "Восстановление", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand($"UPDATE {table} SET is_deleted = FALSE WHERE id = @id;", conn))
                {
                    cmd.Parameters.AddWithValue("id", id.Value);
                    cmd.ExecuteNonQuery();
                }
            }
            LoadAll();
        }

        private void RestoreLesson_Click(object sender, RoutedEventArgs e) => Restore("schedule", LessonsGrid);
        private void RestoreTeacher_Click(object sender, RoutedEventArgs e) => Restore("teachers", TeachersGrid);
        private void RestoreSubject_Click(object sender, RoutedEventArgs e) => Restore("subjects", SubjectsGrid);
        private void RestoreClassroom_Click(object sender, RoutedEventArgs e) => Restore("classrooms", ClassroomsGrid);
        private void RestoreHoliday_Click(object sender, RoutedEventArgs e) => Restore("holidays", HolidaysGrid);
    }
}