using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class SubjectsWindow : Window
    {
        private readonly string connectionString = "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";
        private int selectedSubjectId;
        private bool loading;

        public SubjectsWindow()
        {
            InitializeComponent();
            LoadSubjects();
        }

        private void LoadSubjects()
        {
            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    const string sql = @"SELECT id, name AS ""Название"", assessment_type AS ""Аттестация""
                                         FROM subjects ORDER BY name;";
                    using (NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, connection))
                    {
                        DataTable table = new DataTable();
                        adapter.Fill(table);
                        SubjectsGrid.ItemsSource = table.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить дисциплины: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SubjectsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (loading || SubjectsGrid.SelectedItem == null) return;
            DataRowView row = SubjectsGrid.SelectedItem as DataRowView;
            if (row == null) return;

            loading = true;
            selectedSubjectId = Convert.ToInt32(row["id"]);
            NameTextBox.Text = Convert.ToString(row["Название"]);
            string assessment = Convert.ToString(row["Аттестация"]);
            foreach (ComboBoxItem item in AssessmentComboBox.Items)
            {
                if (Convert.ToString(item.Content) == assessment)
                {
                    AssessmentComboBox.SelectedItem = item;
                    break;
                }
            }
            FormTitle.Text = "Редактирование дисциплины";
            loading = false;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string name = NameTextBox.Text.Trim();
            ComboBoxItem selected = AssessmentComboBox.SelectedItem as ComboBoxItem;
            string assessment = selected == null ? "Нет" : Convert.ToString(selected.Content);

            if (name.Length == 0)
            {
                MessageBox.Show("Введите название дисциплины.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                NameTextBox.Focus();
                return;
            }

            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    const string duplicateSql = @"SELECT COUNT(*) FROM subjects
                                                  WHERE LOWER(name) = LOWER(@name) AND id <> @id;";
                    using (NpgsqlCommand duplicate = new NpgsqlCommand(duplicateSql, connection))
                    {
                        duplicate.Parameters.AddWithValue("name", name);
                        duplicate.Parameters.AddWithValue("id", selectedSubjectId);
                        if (Convert.ToInt32(duplicate.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show("Такая дисциплина уже существует.", "Дубликат", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }

                    string sql = selectedSubjectId == 0
                        ? "INSERT INTO subjects (name, assessment_type) VALUES (@name, @assessment);"
                        : "UPDATE subjects SET name=@name, assessment_type=@assessment WHERE id=@id;";
                    using (NpgsqlCommand command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("name", name);
                        command.Parameters.AddWithValue("assessment", assessment);
                        if (selectedSubjectId != 0) command.Parameters.AddWithValue("id", selectedSubjectId);
                        command.ExecuteNonQuery();
                    }
                }
                LoadSubjects();
                NewButton_Click(null, null);
                MessageBox.Show("Дисциплина сохранена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения дисциплины: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedSubjectId == 0)
            {
                MessageBox.Show("Сначала выберите дисциплину.", "Удаление", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    using (NpgsqlCommand check = new NpgsqlCommand("SELECT COUNT(*) FROM schedule WHERE subject_id=@id;", connection))
                    {
                        check.Parameters.AddWithValue("id", selectedSubjectId);
                        if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show("Нельзя удалить дисциплину: она уже используется в расписании.", "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }
                    if (MessageBox.Show("Удалить выбранную дисциплину?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                        return;
                    using (NpgsqlCommand command = new NpgsqlCommand("DELETE FROM subjects WHERE id=@id;", connection))
                    {
                        command.Parameters.AddWithValue("id", selectedSubjectId);
                        command.ExecuteNonQuery();
                    }
                }
                LoadSubjects();
                NewButton_Click(null, null);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления дисциплины: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void NewButton_Click(object sender, RoutedEventArgs e)
        {
            selectedSubjectId = 0;
            SubjectsGrid.SelectedItem = null;
            NameTextBox.Clear();
            AssessmentComboBox.SelectedIndex = 0;
            FormTitle.Text = "Новая дисциплина";
        }
    }
}
