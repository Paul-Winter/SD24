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

        // Вспомогательный класс для выпадающих списков, чтобы мы знали ID студента
        public class StudentComboItem
        {
            public int Id { get; set; }
            public string FullName { get; set; }
            public string StudentsGroup { get; set; }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadStudentsForComboBoxes();
        }

        // Загружаем студентов в оба ComboBox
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

            // Привязываем список к ComboBox
            CmbEditStudent.ItemsSource = students;
            CmbTargetStudent.ItemsSource = students;
        }

        // Когда выбираем студента для редактирования - заполняем поля
        private void CmbEditStudent_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbEditStudent.SelectedItem is StudentComboItem selected)
            {
                TxtFullName.Text = selected.FullName;
                TxtGroup.Text = selected.StudentsGroup;
            }
        }

        // СОХРАНЕНИЕ СТУДЕНТА (Добавление нового или обновление существующего)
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

                // Если ничего не выбрано - добавляем нового студента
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
                // Если выбран - обновляем данные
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

            // Очищаем поля и обновляем списки
            TxtFullName.Text = "";
            TxtGroup.Text = "";
            CmbEditStudent.SelectedItem = null;
            LoadStudentsForComboBoxes();
        }

        // Меняем подсказку в зависимости от типа записи
        private void CmbRecordType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbRecordType.SelectedItem is ComboBoxItem item)
            {
                string tag = item.Tag.ToString();
                if (tag == "CW" || tag == "HW")
                    LblValue.Text = "Оценка (1-12):";
                else if (tag == "NA")
                    LblValue.Text = "Кол-во попыток пересдачи:";
                else if (tag == "Overdue")
                    LblValue.Text = "Требует пересдачи? (1 - Да, 0 - Нет):";
                else
                {
                    LblValue.Text = "Оставьте пустым (опоздание):";
                    TxtValue.Text = "";
                }
            }
        }

        // ДОБАВЛЕНИЕ ЗАПИСИ (оценка, просрочка, неаттестация, опоздание)
        private void BtnAddRecord_Click(object sender, RoutedEventArgs e)
        {
            if (CmbTargetStudent.SelectedItem == null)
            {
                MessageBox.Show("Выберите студента!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (CmbRecordType.SelectedItem == null)
            {
                MessageBox.Show("Выберите тип записи!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(TxtSubject.Text))
            {
                MessageBox.Show("Введите предмет!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (DpDate.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var student = (StudentComboItem)CmbTargetStudent.SelectedItem;
            var recordType = ((ComboBoxItem)CmbRecordType.SelectedItem).Tag.ToString();
            string subject = TxtSubject.Text;
            DateTime date = DpDate.SelectedDate.Value;

            // Парсим значение (если нужно)
            int value = 0;
            if (recordType != "Late")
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

                // Выбираем запрос в зависимости от типа
                switch (recordType)
                {
                    case "CW": // Оценка за пару
                        query = "INSERT INTO cw_marks (student_id, subject, mark_date, mark) VALUES (@id, @subj, @date, @mark)";
                        break;
                    case "HW": // Оценка за ДЗ
                        query = "INSERT INTO hw_marks (student_id, subject, mark_date, mark, overdue) VALUES (@id, @subj, @date, @mark, FALSE)";
                        break;
                    case "Overdue": // Просрочка
                        query = "INSERT INTO overdue_hw (student_id, subject, overdue_date, retake) VALUES (@id, @subj, @date, @retake)";
                        updateCounterQuery = "UPDATE students SET overdue_hw_count = overdue_hw_count + 1 WHERE id = @id";
                        break;
                    case "NA": // Неаттестация
                        query = "INSERT INTO non_attestation (student_id, subject, na_date, retake_count) VALUES (@id, @subj, @date, @retake)";
                        updateCounterQuery = "UPDATE students SET non_attestation_count = non_attestation_count + 1 WHERE id = @id";
                        break;
                    case "Late": // Опоздание
                        query = "INSERT INTO lateness (student_id, subject, lateness_date) VALUES (@id, @subj, @date)";
                        updateCounterQuery = "UPDATE students SET lateness_count = lateness_count + 1 WHERE id = @id";
                        break;
                }

                // Выполняем добавление записи
                using (var cmd = new NpgsqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("id", student.Id);
                    cmd.Parameters.AddWithValue("subj", subject);
                    cmd.Parameters.AddWithValue("date", date);

                    if (recordType == "CW" || recordType == "HW")
                        cmd.Parameters.AddWithValue("mark", value);
                    else if (recordType == "Overdue")
                        cmd.Parameters.AddWithValue("retake", value == 1); // true, если 1
                    else if (recordType == "NA")
                        cmd.Parameters.AddWithValue("retake", value);

                    cmd.ExecuteNonQuery();
                }

                // Обновляем счетчик в таблице students (если нужно)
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

            // Очищаем поля после добавления
            TxtSubject.Text = "";
            TxtValue.Text = "";
            DpDate.SelectedDate = null;
        }



        // Кнопки переключения по меню (не забудь добавить остальные окна, если их нет)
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