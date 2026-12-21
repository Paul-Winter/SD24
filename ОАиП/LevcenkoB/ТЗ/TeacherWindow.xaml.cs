using System;
using System.Data;
using System.Windows;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class TeacherWindow : Window
    {
        private readonly string connectionString = "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";
        private readonly int currentTeacherId;

        public TeacherWindow(int teacherId)
        {
            InitializeComponent();
            currentTeacherId = teacherId;
            if (!Session.IsAdmin)
            {
                btnEditTeacher.Visibility = Visibility.Collapsed;
                btnDismissTeacher.Visibility = Visibility.Collapsed;
            }
            LoadTeacherInfo();
        }

        private void btnEditTeacher_Click(object sender, RoutedEventArgs e)
        {
            TeacherEditWindow editWindow = new TeacherEditWindow(currentTeacherId);
            editWindow.Owner = this;
            if (editWindow.ShowDialog() == true)
                LoadTeacherInfo();
        }

        private void btnDismissTeacher_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int lessonsCount = 0;
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (NpgsqlCommand cmd = new NpgsqlCommand("SELECT COUNT(*) FROM schedule WHERE teacher_id=@id;", conn))
                    {
                        cmd.Parameters.AddWithValue("id", currentTeacherId);
                        lessonsCount = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }

                string message = lessonsCount > 0
                    ? "У преподавателя есть " + lessonsCount + " пар в расписании. При увольнении они будут удалены. Продолжить?"
                    : "Уволить выбранного преподавателя?";
                if (MessageBox.Show(message, "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    return;

                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (NpgsqlCommand cmd = new NpgsqlCommand("DELETE FROM teachers WHERE id=@id;", conn))
                    {
                        cmd.Parameters.AddWithValue("id", currentTeacherId);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Преподаватель уволен.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при увольнении: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTeacherInfo()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    string sqlInfo = "SELECT full_name, email, birth_year, experience_years, specialization FROM teachers WHERE id = @id";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(sqlInfo, conn))
                    {
                        cmd.Parameters.AddWithValue("id", currentTeacherId);
                        using (NpgsqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                txtName.Text = reader["full_name"].ToString();
                                txtEmail.Text = "Email: " + reader["email"].ToString();
                                txtBirthYear.Text = reader["birth_year"].ToString() + " г.";
                                txtExperience.Text = reader["experience_years"].ToString() + " лет";

                                string specs = reader["specialization"].ToString();
                                string[] specsArray = specs.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
                                SpecializationsList.ItemsSource = specsArray;
                            }
                        }
                    }

                    string sqlSubjects = @"
                        SELECT DISTINCT sub.name AS ""Предмет""
                        FROM schedule s
                        JOIN subjects sub ON s.subject_id = sub.id
                        WHERE s.teacher_id = @id";

                    using (NpgsqlCommand cmd = new NpgsqlCommand(sqlSubjects, conn))
                    {
                        cmd.Parameters.AddWithValue("id", currentTeacherId);
                        NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(cmd);
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        SubjectsGrid.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке данных препода: " + ex.Message);
            }
        }
    }
}