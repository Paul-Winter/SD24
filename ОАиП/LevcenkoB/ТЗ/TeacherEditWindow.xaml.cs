using System;
using System.Text.RegularExpressions;
using System.Windows;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class TeacherEditWindow : Window
    {
        private readonly string connectionString = "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";
        private readonly int teacherId;

        public TeacherEditWindow(int id)
        {
            InitializeComponent();
            teacherId = id;
            if (!Session.IsAdmin)
            {
                txtYear.IsEnabled = false;
                txtExp.IsEnabled = false;
            }
            WindowTitleText.Text = teacherId > 0 ? "Редактирование преподавателя" : "Новый преподаватель";
            Title = WindowTitleText.Text;
            if (teacherId > 0) LoadTeacher();
        }

        private void LoadTeacher()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (NpgsqlCommand cmd = new NpgsqlCommand(
                        "SELECT full_name, email, birth_year, experience_years, specialization FROM teachers WHERE id=@id;", conn))
                    {
                        cmd.Parameters.AddWithValue("id", teacherId);
                        using (NpgsqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                MessageBox.Show("Преподаватель не найден.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                                Close();
                                return;
                            }
                            txtFio.Text = reader["full_name"] == DBNull.Value ? "" : Convert.ToString(reader["full_name"]);
                            txtEmail.Text = reader["email"] == DBNull.Value ? "" : Convert.ToString(reader["email"]);
                            txtYear.Text = reader["birth_year"] == DBNull.Value ? "" : Convert.ToString(reader["birth_year"]);
                            txtExp.Text = reader["experience_years"] == DBNull.Value ? "" : Convert.ToString(reader["experience_years"]);
                            txtSpec.Text = reader["specialization"] == DBNull.Value ? "" : Convert.ToString(reader["specialization"]);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить данные преподавателя: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            string fio = txtFio.Text.Trim();
            string email = txtEmail.Text.Trim();
            string yearText = txtYear.Text.Trim();
            string experienceText = txtExp.Text.Trim();
            int birthYear, experience;

            if (fio.Length == 0)
            {
                MessageBox.Show("Укажите ФИО преподавателя. Пример: Иванов Иван Иванович.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtFio.Focus(); return;
            }
            if (email.Length > 0 && !Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
            {
                MessageBox.Show("Проверьте электронную почту. Пример правильного формата: name@example.com.", "Неверная почта", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtEmail.Focus(); return;
            }
            if (!int.TryParse(yearText, out birthYear) || birthYear < 1900 || birthYear > DateTime.Today.Year)
            {
                MessageBox.Show("Год рождения должен быть целым числом от 1900 до " + DateTime.Today.Year + ". Пример: 1985.", "Неверный год", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtYear.Focus(); return;
            }
            if (!int.TryParse(experienceText, out experience) || experience < 0 || experience > 80)
            {
                MessageBox.Show("Стаж должен быть целым числом от 0 до 80. Пример: 12.", "Неверный стаж", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtExp.Focus(); return;
            }
            if (experience > DateTime.Today.Year - birthYear)
            {
                MessageBox.Show("Стаж не может быть больше возраста преподавателя.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtExp.Focus(); return;
            }

            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = teacherId > 0
                        ? "UPDATE teachers SET full_name=@fio, email=@email, birth_year=@year, experience_years=@exp, specialization=@spec WHERE id=@id;"
                        : "INSERT INTO teachers (full_name, email, birth_year, experience_years, specialization) VALUES (@fio, @email, @year, @exp, @spec);";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("fio", fio);
                        cmd.Parameters.AddWithValue("email", email.Length == 0 ? (object)DBNull.Value : email);
                        cmd.Parameters.AddWithValue("year", birthYear);
                        cmd.Parameters.AddWithValue("exp", experience);
                        cmd.Parameters.AddWithValue("spec", txtSpec.Text.Trim().Length == 0 ? (object)DBNull.Value : txtSpec.Text.Trim());
                        if (teacherId > 0) cmd.Parameters.AddWithValue("id", teacherId);
                        cmd.ExecuteNonQuery();
                    }
                }
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении преподавателя: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}