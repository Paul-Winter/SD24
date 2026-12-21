using System;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class GroupSubjectLoadWindow : Window
    {
        private readonly string connectionString = "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";
        private int selectedLoadId;
        private bool loadingSelection;

        public GroupSubjectLoadWindow()
        {
            InitializeComponent();
            IndependentHoursTextBox.Text = "0";
            LoadReferences();
            LoadRows();
        }

        private void LoadReferences()
        {
            using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
            {
                connection.Open();
                LoadCombo(GroupComboBox, "SELECT id, name FROM groups WHERE is_deleted = FALSE ORDER BY name;", connection);
                LoadCombo(SubjectComboBox, "SELECT id, name FROM subjects WHERE is_deleted = FALSE ORDER BY name;", connection);
            }
            if (GroupComboBox.Items.Count > 0) GroupComboBox.SelectedIndex = 0;
            if (SubjectComboBox.Items.Count > 0) SubjectComboBox.SelectedIndex = 0;
        }

        private void LoadCombo(ComboBox combo, string sql, NpgsqlConnection connection)
        {
            using (NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, connection))
            {
                DataTable table = new DataTable();
                adapter.Fill(table);
                combo.ItemsSource = table.DefaultView;
            }
        }

        private void LoadRows()
        {
            using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
            {
                connection.Open();
                const string sql = @"SELECT l.id, g.name AS ""Группа"", s.name AS ""Дисциплина"",
                    l.academic_year AS ""УчебныйГод"", l.semester AS ""Семестр"",
                    l.planned_hours AS ""ПланЧасов"", l.independent_work_hours AS ""СРЧасов"",
                    l.group_id, l.subject_id
                    FROM group_subject_load l
                    JOIN groups g ON g.id=l.group_id
                    JOIN subjects s ON s.id=l.subject_id
                    WHERE l.is_deleted = FALSE
                    ORDER BY l.academic_year DESC, l.semester, g.name, s.name;";
                using (NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, connection))
                {
                    DataTable table = new DataTable();
                    adapter.Fill(table);
                    LoadGrid.ItemsSource = table.DefaultView;
                }
            }
        }

        private void LoadGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (loadingSelection || LoadGrid.SelectedItem == null) return;
            DataRowView row = LoadGrid.SelectedItem as DataRowView;
            if (row == null) return;
            loadingSelection = true;
            try
            {
                selectedLoadId = Convert.ToInt32(row["id"]);
                GroupComboBox.SelectedValue = Convert.ToInt32(row["group_id"]);
                SubjectComboBox.SelectedValue = Convert.ToInt32(row["subject_id"]);
                AcademicYearTextBox.Text = Convert.ToString(row["УчебныйГод"]);
                SemesterComboBox.SelectedIndex = Convert.ToInt32(row["Семестр"]) - 1;
                PlannedHoursTextBox.Text = Convert.ToString(row["ПланЧасов"], CultureInfo.CurrentCulture);
                IndependentHoursTextBox.Text = Convert.ToString(row["СРЧасов"], CultureInfo.CurrentCulture);
                FormTitle.Text = "Редактирование нагрузки";
            }
            finally { loadingSelection = false; }
        }

        private bool TryReadHours(TextBox box, out decimal value)
        {
            string text = box.Text.Trim().Replace('.', ',');
            return decimal.TryParse(text, NumberStyles.Number, CultureInfo.GetCultureInfo("ru-RU"), out value) && value >= 0;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (GroupComboBox.SelectedValue == null || SubjectComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите группу и дисциплину.", "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            string year = AcademicYearTextBox.Text.Trim();
            Match match = Regex.Match(year, @"^(\d{4})-(\d{4})$");
            if (!match.Success || int.Parse(match.Groups[2].Value) != int.Parse(match.Groups[1].Value) + 1)
            {
                MessageBox.Show("Учебный год вводится в формате ГГГГ-ГГГГ, например 2026-2027.", "Неверный формат", MessageBoxButton.OK, MessageBoxImage.Warning);
                AcademicYearTextBox.Focus();
                return;
            }
            decimal planned, independent;
            if (!TryReadHours(PlannedHoursTextBox, out planned) || planned <= 0)
            {
                MessageBox.Show("Плановые академические часы должны быть положительным числом. Пример: 72 или 72,5.", "Проверка часов", MessageBoxButton.OK, MessageBoxImage.Warning);
                PlannedHoursTextBox.Focus();
                return;
            }
            if (!TryReadHours(IndependentHoursTextBox, out independent))
            {
                MessageBox.Show("Академические часы самостоятельной работы должны быть числом не меньше нуля. Пример: 12,5.", "Проверка часов", MessageBoxButton.OK, MessageBoxImage.Warning);
                IndependentHoursTextBox.Focus();
                return;
            }
            int semester = SemesterComboBox.SelectedIndex + 1;
            int groupId = Convert.ToInt32(GroupComboBox.SelectedValue);
            int subjectId = Convert.ToInt32(SubjectComboBox.SelectedValue);

            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();

                    if (selectedLoadId == 0)
                    {
                        int existingId = 0;
                        bool existingDeleted = false;

                        using (NpgsqlCommand find = new NpgsqlCommand(@"
                            SELECT id, is_deleted FROM group_subject_load
                            WHERE group_id=@group_id AND subject_id=@subject_id
                              AND academic_year=@year AND semester=@semester
                            LIMIT 1;", connection))
                        {
                            find.Parameters.AddWithValue("group_id", groupId);
                            find.Parameters.AddWithValue("subject_id", subjectId);
                            find.Parameters.AddWithValue("year", year);
                            find.Parameters.AddWithValue("semester", semester);
                            using (NpgsqlDataReader reader = find.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    existingId = Convert.ToInt32(reader["id"]);
                                    existingDeleted = Convert.ToBoolean(reader["is_deleted"]);
                                }
                            }
                        }

                        if (existingId != 0 && !existingDeleted)
                        {
                            MessageBox.Show("Для этой группы, дисциплины, учебного года и семестра запись уже существует. Выберите её в списке для редактирования.", "Дубликат нагрузки", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        if (existingId != 0 && existingDeleted)
                        {
                            using (NpgsqlCommand restore = new NpgsqlCommand(@"
                                UPDATE group_subject_load
                                SET planned_hours=@planned, independent_work_hours=@independent, is_deleted=FALSE
                                WHERE id=@id;", connection))
                            {
                                restore.Parameters.AddWithValue("planned", planned);
                                restore.Parameters.AddWithValue("independent", independent);
                                restore.Parameters.AddWithValue("id", existingId);
                                restore.ExecuteNonQuery();
                            }
                            LoadRows();
                            ClearForm();
                            MessageBox.Show("Учебная нагрузка восстановлена из корзины и обновлена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                            return;
                        }

                        using (NpgsqlCommand command = new NpgsqlCommand(@"
                            INSERT INTO group_subject_load (group_id, subject_id, academic_year, semester, planned_hours, independent_work_hours)
                            VALUES (@group_id, @subject_id, @year, @semester, @planned, @independent);", connection))
                        {
                            command.Parameters.AddWithValue("group_id", groupId);
                            command.Parameters.AddWithValue("subject_id", subjectId);
                            command.Parameters.AddWithValue("year", year);
                            command.Parameters.AddWithValue("semester", semester);
                            command.Parameters.AddWithValue("planned", planned);
                            command.Parameters.AddWithValue("independent", independent);
                            command.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        using (NpgsqlCommand command = new NpgsqlCommand(@"
                            UPDATE group_subject_load
                            SET group_id=@group_id, subject_id=@subject_id, academic_year=@year,
                                semester=@semester, planned_hours=@planned, independent_work_hours=@independent
                            WHERE id=@id;", connection))
                        {
                            command.Parameters.AddWithValue("group_id", groupId);
                            command.Parameters.AddWithValue("subject_id", subjectId);
                            command.Parameters.AddWithValue("year", year);
                            command.Parameters.AddWithValue("semester", semester);
                            command.Parameters.AddWithValue("planned", planned);
                            command.Parameters.AddWithValue("independent", independent);
                            command.Parameters.AddWithValue("id", selectedLoadId);
                            command.ExecuteNonQuery();
                        }
                    }
                }
                LoadRows();
                ClearForm();
                MessageBox.Show("Учебная нагрузка сохранена в академических часах.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                MessageBox.Show("Для этой группы, дисциплины, учебного года и семестра запись уже существует. Выберите её в списке для редактирования.", "Дубликат нагрузки", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить нагрузку: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedLoadId == 0)
            {
                MessageBox.Show("Сначала выберите запись в списке.", "Удаление", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (MessageBox.Show("Переместить выбранную запись учебной нагрузки в корзину?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    using (NpgsqlCommand command = new NpgsqlCommand(
                        "UPDATE group_subject_load SET is_deleted = TRUE WHERE id=@id;", connection))
                    {
                        command.Parameters.AddWithValue("id", selectedLoadId);
                        command.ExecuteNonQuery();
                    }
                }
                LoadRows();
                ClearForm();
                MessageBox.Show("Запись нагрузки перемещена в корзину.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show("Ошибка удаления: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void NewButton_Click(object sender, RoutedEventArgs e) { ClearForm(); }

        private void ClearForm()
        {
            selectedLoadId = 0;
            LoadGrid.SelectedItem = null;
            FormTitle.Text = "Новая запись нагрузки";
            if (GroupComboBox.Items.Count > 0) GroupComboBox.SelectedIndex = 0;
            if (SubjectComboBox.Items.Count > 0) SubjectComboBox.SelectedIndex = 0;
            AcademicYearTextBox.Text = DateTime.Today.Month >= 9
                ? DateTime.Today.Year + "-" + (DateTime.Today.Year + 1)
                : (DateTime.Today.Year - 1) + "-" + DateTime.Today.Year;
            SemesterComboBox.SelectedIndex = DateTime.Today.Month >= 9 || DateTime.Today.Month == 1 ? 0 : 1;
            PlannedHoursTextBox.Clear();
            IndependentHoursTextBox.Text = "0";
        }
    }
}