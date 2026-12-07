using Npgsql;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Linq;

namespace TeachersAssistant
{
    public partial class AddStudentsInfo_wpf : Window
    {
        private string connectionString = "Host=localhost;Port=5432;Database=teacher_ass;Username=postgres;Password=0000";

        public AddStudentsInfo_wpf()
        {
            InitializeComponent();
        }

        public class StudentComboItem
        {
            public int Id { get; set; }
            public string FullName { get; set; }
            public string StudentsGroup { get; set; }

            public override string ToString()
            {
                return FullName;
            }
        }

        public class OverdueItem
        {
            public int Id { get; set; }
            public string Subject { get; set; }
            public DateTime Date { get; set; }
            public int Mark { get; set; }
            public bool Retake { get; set; }
        }

        public class NaItem
        {
            public int Id { get; set; }
            public string Subject { get; set; }
            public DateTime Date { get; set; }
            public int RetakeCount { get; set; }
            public bool CanSubmit => RetakeCount < 3;
            public bool CanRetake => RetakeCount < 3;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadStudentsForComboBoxes();
        }

        private void LoadStudentsForComboBoxes()
        {
            List<StudentComboItem> students = new List<StudentComboItem>();

            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT id, full_name, students_group FROM students ORDER BY full_name;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        students.Add(new StudentComboItem
                        {
                            Id = reader.GetInt32(0),
                            FullName = reader.GetString(1),
                            StudentsGroup = reader.GetString(2)
                        });
                    }
                }
            }

            CmbEditStudent.ItemsSource = students;
            CmbTargetStudent.ItemsSource = students;
        }

        private void CmbEditStudent_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbEditStudent.SelectedItem is StudentComboItem selected)
            {
                TxtFullName.Text = selected.FullName;
                TxtGroup.Text = selected.StudentsGroup;
                BtnDeleteStudent.IsEnabled = true;
                LoadOverdueHW(selected.Id);
                LoadNa(selected.Id);
            }
            else
            {
                OverdueDataGrid.ItemsSource = null;
                NaDataGrid.ItemsSource = null;
                BtnDeleteStudent.IsEnabled = false;
            }
        }

        private void BtnDeleteStudent_Click(object sender, RoutedEventArgs e)
        {
            if (CmbEditStudent.SelectedItem is StudentComboItem selected)
            {
                var result = MessageBox.Show($"Вы уверены, что хотите удалить студента {selected.FullName} и ВСЕ его оценки, просрочки и опоздания?",
                                             "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                    {
                        conn.Open();
                        using (var transaction = conn.BeginTransaction())
                        {
                            try
                            {
                                string[] deleteQueries = {
                                    "DELETE FROM overdue_hw WHERE student_id = @id",
                                    "DELETE FROM lateness WHERE student_id = @id",
                                    "DELETE FROM non_attestation WHERE student_id = @id",
                                    "DELETE FROM hw_marks WHERE student_id = @id",
                                    "DELETE FROM cw_marks WHERE student_id = @id",
                                    "DELETE FROM students WHERE id = @id"
                                };

                                foreach (var query in deleteQueries)
                                {
                                    using (var cmd = new NpgsqlCommand(query, conn))
                                    {
                                        cmd.Transaction = transaction;
                                        cmd.Parameters.AddWithValue("id", selected.Id);
                                        cmd.ExecuteNonQuery();
                                    }
                                }

                                transaction.Commit();
                                MessageBox.Show("Студент и все его данные успешно удалены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                            catch (Exception ex)
                            {
                                transaction.Rollback();
                                MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                    }

                    TxtFullName.Text = "";
                    TxtGroup.Text = "";
                    CmbEditStudent.SelectedItem = null;
                    OverdueDataGrid.ItemsSource = null;
                    NaDataGrid.ItemsSource = null;
                    LoadStudentsForComboBoxes();
                }
            }
        }

        private void LoadOverdueHW(int studentId)
        {
            List<OverdueItem> list = new List<OverdueItem>();
            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT id, subject, overdue_date, mark, retake FROM overdue_hw WHERE student_id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("id", studentId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new OverdueItem
                            {
                                Id = reader.GetInt32(0),
                                Subject = reader.GetString(1),
                                Date = reader.GetDateTime(2),
                                Mark = reader.GetInt32(3),
                                Retake = reader.GetBoolean(4)
                            });
                        }
                    }
                }
            }
            OverdueDataGrid.ItemsSource = list;
        }

        private void BtnSubmitHW_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is OverdueItem item)
            {
                if (!item.Retake)
                {
                    MessageBox.Show("Это задание уже сдано или пересдача запрещена.", "Отказ", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string input = Microsoft.VisualBasic.Interaction.InputBox("Введите новую оценку (1-12):", "Сдача ДЗ", "5");

                if (int.TryParse(input, out int newMark) && newMark >= 1 && newMark <= 12)
                {
                    var selectedStudent = (StudentComboItem)CmbEditStudent.SelectedItem;

                    using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                    {
                        conn.Open();
                        string query = "UPDATE overdue_hw SET mark = @mark, retake = false WHERE id = @id";
                        using (var cmd = new NpgsqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("mark", newMark);
                            cmd.Parameters.AddWithValue("id", item.Id);
                            cmd.ExecuteNonQuery();
                        }

                        string updateCounter = "UPDATE students SET overdue_hw_count = GREATEST(overdue_hw_count - 1, 0) WHERE id = @studentId";
                        using (var cmdCount = new NpgsqlCommand(updateCounter, conn))
                        {
                            cmdCount.Parameters.AddWithValue("studentId", selectedStudent.Id);
                            cmdCount.ExecuteNonQuery();
                        }

                        string insertMarkQuery = "INSERT INTO hw_marks (student_id, subject, mark_date, mark, overdue) VALUES (@id, @subj, @date, @mark, TRUE)";
                        using (var cmdMark = new NpgsqlCommand(insertMarkQuery, conn))
                        {
                            cmdMark.Parameters.AddWithValue("id", selectedStudent.Id);
                            cmdMark.Parameters.AddWithValue("subj", item.Subject);
                            cmdMark.Parameters.AddWithValue("date", DateTime.Now.Date);
                            cmdMark.Parameters.AddWithValue("mark", newMark);
                            cmdMark.ExecuteNonQuery();
                        }
                    }

                    MessageBox.Show("ДЗ успешно сдано! Оценка внесена в журнал, счетчик обновлен.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                    LoadOverdueHW(selectedStudent.Id);
                }
                else
                {
                    MessageBox.Show("Некорректная оценка. Введите число от 1 до 12.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void LoadNa(int studentId)
        {
            List<NaItem> list = new List<NaItem>();
            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT id, subject, na_date, retake_count FROM non_attestation WHERE student_id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("id", studentId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NaItem
                            {
                                Id = reader.GetInt32(0),
                                Subject = reader.GetString(1),
                                Date = reader.GetDateTime(2),
                                RetakeCount = reader.GetInt32(3)
                            });
                        }
                    }
                }
            }
            NaDataGrid.ItemsSource = list;
        }

        private void BtnSubmitNa_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is NaItem item)
            {
                var selectedStudent = (StudentComboItem)CmbEditStudent.SelectedItem;

                var result = MessageBox.Show($"Вы уверены, что студент сдал неаттестацию по предмету '{item.Subject}'?",
                                             "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                    {
                        conn.Open();
                        using (var cmd = new NpgsqlCommand("DELETE FROM non_attestation WHERE id = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("id", item.Id);
                            cmd.ExecuteNonQuery();
                        }
                        using (var cmdCount = new NpgsqlCommand("UPDATE students SET non_attestation_count = GREATEST(non_attestation_count - 1, 0) WHERE id = @studentId", conn))
                        {
                            cmdCount.Parameters.AddWithValue("studentId", selectedStudent.Id);
                            cmdCount.ExecuteNonQuery();
                        }
                    }
                    MessageBox.Show("Неаттестация сдана и удалена из списка!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadNa(selectedStudent.Id);
                }
            }
        }

        private void BtnAddRetake_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is NaItem item)
            {
                var selectedStudent = (StudentComboItem)CmbEditStudent.SelectedItem;

                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand("UPDATE non_attestation SET retake_count = retake_count + 1 WHERE id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("id", item.Id);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadNa(selectedStudent.Id);
            }
        }

        private void BtnSaveStudent_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtFullName.Text) || string.IsNullOrWhiteSpace(TxtGroup.Text))
            {
                MessageBox.Show("Заполните ФИО и Группу!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                if (CmbEditStudent.SelectedItem == null)
                {
                    string query = "INSERT INTO students (students_group, full_name) VALUES (@group, @name)";
                    using (var cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("group", TxtGroup.Text);
                        cmd.Parameters.AddWithValue("name", TxtFullName.Text);
                        cmd.ExecuteNonQuery();
                    }
                    MessageBox.Show("Студент успешно добавлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    var selected = (StudentComboItem)CmbEditStudent.SelectedItem;
                    string query = "UPDATE students SET full_name = @name, students_group = @group WHERE id = @id";
                    using (var cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("name", TxtFullName.Text);
                        cmd.Parameters.AddWithValue("group", TxtGroup.Text);
                        cmd.Parameters.AddWithValue("id", selected.Id);
                        cmd.ExecuteNonQuery();
                    }
                    MessageBox.Show("Данные студента обновлены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }

            TxtFullName.Text = "";
            TxtGroup.Text = "";
            CmbEditStudent.SelectedItem = null;
            LoadStudentsForComboBoxes();
        }

        private void CmbRecordType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbRecordType.SelectedItem is ComboBoxItem item)
            {
                string tag = item.Tag.ToString();

                TxtValue.IsEnabled = true;
                TxtValue.Text = "";

                if (tag == "CW" || tag == "HW")
                    LblValue.Text = "Оценка (1-12):";
                else if (tag == "NA")
                    LblValue.Text = "Кол-во неуд. пересдач (0-3):";
                else if (tag == "Overdue")
                {
                    LblValue.Text = "Оценка добавленна автоматически";
                    TxtValue.Text = "";
                    TxtValue.IsEnabled = false;
                }
                else if (tag == "Late")
                {
                    LblValue.Text = "Оставьте пустым:";
                    TxtValue.IsEnabled = false;
                }
            }
        }

        private void BtnAddRecord_Click(object sender, RoutedEventArgs e)
        {
            if (CmbTargetStudent.SelectedItem == null || CmbRecordType.SelectedItem == null)
            {
                MessageBox.Show("Выберите студента и тип записи!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(TxtSubject.Text) || DpDate.SelectedDate == null)
            {
                MessageBox.Show("Введите предмет и дату!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var student = (StudentComboItem)CmbTargetStudent.SelectedItem;
            var recordType = ((ComboBoxItem)CmbRecordType.SelectedItem).Tag.ToString();
            string subject = TxtSubject.Text;
            DateTime date = DpDate.SelectedDate.Value;

            int value = 0;
            if (recordType == "CW" || recordType == "HW" || recordType == "NA")
            {
                if (!int.TryParse(TxtValue.Text, out value))
                {
                    MessageBox.Show("Введите корректное число в поле значения!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                string query = "";
                string updateCounterQuery = "";

                switch (recordType)
                {
                    case "CW":
                        query = "INSERT INTO cw_marks (student_id, subject, mark_date, mark) VALUES (@id, @subj, @date, @mark)";
                        break;
                    case "HW":
                        query = "INSERT INTO hw_marks (student_id, subject, mark_date, mark, overdue) VALUES (@id, @subj, @date, @mark, FALSE)";
                        break;
                    case "Overdue":
                        query = "INSERT INTO overdue_hw (student_id, subject, overdue_date, mark, retake) VALUES (@id, @subj, @date, 1, true)";
                        updateCounterQuery = "UPDATE students SET overdue_hw_count = overdue_hw_count + 1 WHERE id = @id";
                        break;
                    case "NA":
                        query = "INSERT INTO non_attestation (student_id, subject, na_date, retake_count) VALUES (@id, @subj, @date, @retake)";
                        updateCounterQuery = "UPDATE students SET non_attestation_count = non_attestation_count + 1 WHERE id = @id";
                        break;
                    case "Late":
                        query = "INSERT INTO lateness (student_id, subject, lateness_date) VALUES (@id, @subj, @date)";
                        updateCounterQuery = "UPDATE students SET lateness_count = lateness_count + 1 WHERE id = @id";
                        break;
                }

                using (var cmd = new NpgsqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("id", student.Id);
                    cmd.Parameters.AddWithValue("subj", subject);
                    cmd.Parameters.AddWithValue("date", date);

                    if (recordType == "CW" || recordType == "HW")
                        cmd.Parameters.AddWithValue("mark", value);
                    else if (recordType == "NA")
                        cmd.Parameters.AddWithValue("retake", value);

                    cmd.ExecuteNonQuery();
                }

                if (!string.IsNullOrEmpty(updateCounterQuery))
                {
                    using (var cmdUpdate = new NpgsqlCommand(updateCounterQuery, conn))
                    {
                        cmdUpdate.Parameters.AddWithValue("id", student.Id);
                        cmdUpdate.ExecuteNonQuery();
                    }
                }
            }

            MessageBox.Show("Запись успешно добавлена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

            TxtSubject.Text = "";
            TxtValue.Text = "";
            DpDate.SelectedDate = null;
        }

        private void ExpiredHW_ButtonClick(object sender, RoutedEventArgs e)
        {
            ExpiredHW_wpf expiredHW_wpf = new ExpiredHW_wpf();
            expiredHW_wpf.Show();
            this.Close();
        }
        private void Na_ButtonClick(object sender, RoutedEventArgs e)
        {
            Na_wpf na_wpf = new Na_wpf();
            na_wpf.Show();
            this.Close();
        }
        private void StatisticsOnLateness_ButtonClick(object sender, RoutedEventArgs e)
        {
            StatisticsOnLateness_wpf statisticsOnLateness_wpf = new StatisticsOnLateness_wpf();
            statisticsOnLateness_wpf.Show();
            this.Close();
        }
        private void AverageGrades_ButtonClick(object sender, RoutedEventArgs e)
        {
            AverageGrades_wpf averageGrades_wpf = new AverageGrades_wpf();
            averageGrades_wpf.Show();
            this.Close();
        }
    }
}