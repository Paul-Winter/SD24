using Npgsql;
using System;
using System.Collections.Generic;
using System.Windows;

namespace TeachersAssistant
{
    public partial class StudentDetails_wpf : Window
    {
        private string connectionString = "Host=localhost;Port=5432;Database=teacher_ass;Username=postgres;Password=0000";
        private int _studentId;
        private string _detailType;

        public StudentDetails_wpf(int studentId, string studentName, string detailType)
        {
            try
            {
                // 1. Пытаемся отрисовать окно
                InitializeComponent();

                _studentId = studentId;
                _detailType = detailType;

                // 2. Пытаемся загрузить данные
                LoadDetails(studentName);
            }
            catch (Exception ex)
            {
                // Если что-то упало при создании окна, мы это увидим
                MessageBox.Show($"Критическая ошибка при открытии окна: {ex.Message}\n\n{ex.StackTrace}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadDetails(string studentName)
        {
            List<DetailItem> list = new List<DetailItem>();
            string query = "";

            try
            {
                switch (_detailType)
                {
                    case "NA":
                        TxtHeader.Text = $"Неаттестации: {studentName}";
                        query = "SELECT subject, na_date, 'Пересдач: ' || retake_count::text FROM non_attestation WHERE student_id = @id ORDER BY na_date DESC";
                        break;
                    case "Overdue":
                        TxtHeader.Text = $"Просроченные ДЗ: {studentName}";
                        query = "SELECT subject, overdue_date, CASE WHEN retake THEN 'Время сдачи истекло' ELSE 'Ожидает сдачи' END FROM overdue_hw WHERE student_id = @id ORDER BY overdue_date DESC";
                        break;
                    case "Lateness":
                        TxtHeader.Text = $"Опоздания: {studentName}";
                        query = "SELECT subject, lateness_date, 'Опоздание' FROM lateness WHERE student_id = @id ORDER BY lateness_date DESC";
                        break;
                    case "Marks":
                        TxtHeader.Text = $"Все оценки: {studentName}";
                        query = @"
                            SELECT subject, mark_date, 'Оценка: ' || mark::text || ' (Пара)' 
                            FROM cw_marks WHERE student_id = @id
                            UNION ALL
                            SELECT subject, mark_date, 'Оценка: ' || mark::text || ' (ДЗ)' 
                            FROM hw_marks WHERE student_id = @id
                            ORDER BY mark_date DESC";
                        break;
                }

                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("id", _studentId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                list.Add(new DetailItem
                                {
                                    // Используем безопасное чтение
                                    Subject = reader.IsDBNull(0) ? "Нет данных" : reader.GetString(0),
                                    Date = reader.IsDBNull(1) ? DateTime.MinValue : reader.GetDateTime(1),
                                    ExtraInfo = reader.IsDBNull(2) ? "" : reader.GetString(2)
                                });
                            }
                        }
                    }
                }
                DetailsDataGrid.ItemsSource = list;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка SQL-запроса: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public class DetailItem
    {
        public string Subject { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string ExtraInfo { get; set; } = string.Empty;
    }
}