using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class GroupsWindow : Window
    {
        private readonly string connectionString = DatabaseInitializer.AppConnectionString;
        private int selectedGroupId;
        private bool loadingSelection;

        public GroupsWindow()
        {
            InitializeComponent();
            LoadGroups();
        }

        private void LoadGroups()
        {
            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    const string sql = @"SELECT id, name AS ""Группа"", student_count AS ""Студентов"", course AS ""Курс""
                                         FROM groups ORDER BY name;";
                    using (NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, connection))
                    {
                        DataTable table = new DataTable();
                        adapter.Fill(table);
                        GroupsGrid.ItemsSource = table.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить группы: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GroupsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (loadingSelection || GroupsGrid.SelectedItem == null) return;
            DataRowView row = GroupsGrid.SelectedItem as DataRowView;
            if (row == null) return;

            loadingSelection = true;
            try
            {
                selectedGroupId = Convert.ToInt32(row["id"]);
                GroupNameTextBox.Text = Convert.ToString(row["Группа"]);
                StudentCountTextBox.Text = Convert.ToString(row["Студентов"]);
                int course = Convert.ToInt32(row["Курс"]);
                CourseComboBox.SelectedIndex = course - 1;
                FormTitle.Text = "Редактирование группы";
            }
            finally { loadingSelection = false; }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string name = GroupNameTextBox.Text.Trim();
            int studentCount;
            if (name.Length == 0)
            {
                MessageBox.Show("Введите название группы. Например: ИСП-21.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                GroupNameTextBox.Focus();
                return;
            }
            if (!int.TryParse(StudentCountTextBox.Text.Trim(), out studentCount) || studentCount <= 0)
            {
                MessageBox.Show("Количество студентов должно быть целым положительным числом. Например: 25.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                StudentCountTextBox.Focus();
                return;
            }
            if (CourseComboBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите курс обучения.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            int course = CourseComboBox.SelectedIndex + 1;

            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    const string duplicateSql = @"SELECT COUNT(*) FROM groups
                                                  WHERE LOWER(name) = LOWER(@name) AND id <> @id;";
                    using (NpgsqlCommand duplicate = new NpgsqlCommand(duplicateSql, connection))
                    {
                        duplicate.Parameters.AddWithValue("name", name);
                        duplicate.Parameters.AddWithValue("id", selectedGroupId);
                        if (Convert.ToInt32(duplicate.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show("Группа с таким названием уже существует.", "Дубликат", MessageBoxButton.OK, MessageBoxImage.Warning);
                            GroupNameTextBox.Focus();
                            return;
                        }
                    }

                    string sql = selectedGroupId == 0
                        ? "INSERT INTO groups (name, student_count, course) VALUES (@name, @count, @course);"
                        : "UPDATE groups SET name=@name, student_count=@count, course=@course WHERE id=@id;";
                    using (NpgsqlCommand command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("name", name);
                        command.Parameters.AddWithValue("count", studentCount);
                        command.Parameters.AddWithValue("course", course);
                        if (selectedGroupId != 0) command.Parameters.AddWithValue("id", selectedGroupId);
                        command.ExecuteNonQuery();
                    }
                }

                LoadGroups();
                ClearForm();
                MessageBox.Show("Группа успешно сохранена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                MessageBox.Show("Группа с таким названием уже существует.", "Дубликат", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить группу: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedGroupId == 0)
            {
                MessageBox.Show("Сначала выберите группу в списке.", "Удаление", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    const string checkSql = @"SELECT
                        (SELECT COUNT(*) FROM schedule WHERE group_id=@id) +
                        (SELECT COUNT(*) FROM schedule_additional_groups WHERE group_id=@id);";
                    using (NpgsqlCommand check = new NpgsqlCommand(checkSql, connection))
                    {
                        check.Parameters.AddWithValue("id", selectedGroupId);
                        if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show("Нельзя удалить группу: она уже используется в расписании. Сначала удалите или переназначьте связанные занятия.",
                                "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }

                    if (MessageBox.Show("Удалить выбранную группу? Связанные записи учебной нагрузки этой группы также будут удалены.",
                        "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

                    using (NpgsqlCommand command = new NpgsqlCommand("DELETE FROM groups WHERE id=@id;", connection))
                    {
                        command.Parameters.AddWithValue("id", selectedGroupId);
                        command.ExecuteNonQuery();
                    }
                }
                LoadGroups();
                ClearForm();
                MessageBox.Show("Группа удалена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось удалить группу: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void NewButton_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        private void ClearForm()
        {
            selectedGroupId = 0;
            GroupsGrid.SelectedItem = null;
            FormTitle.Text = "Новая группа";
            GroupNameTextBox.Clear();
            StudentCountTextBox.Clear();
            CourseComboBox.SelectedIndex = 0;
        }

        private void btnCalcLoad_Click(object sender, RoutedEventArgs e)
        {
            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    WITH lesson_groups AS (
                        SELECT id AS schedule_id, group_id FROM schedule
                        UNION ALL
                        SELECT schedule_id, group_id FROM schedule_additional_groups
                    )
                    SELECT
                        g.name AS ""Группа"",
                        sub.name AS ""Дисциплина"",
                        s.lesson_type AS ""Тип пары"",
                        SUM(s.hours_count) AS ""Всего академических часов за семестр"",
                        ROUND(SUM(s.hours_count) / 18, 1) AS ""Академических часов в неделю""
                    FROM lesson_groups lg
                    JOIN schedule s ON s.id = lg.schedule_id
                    JOIN groups g ON g.id = lg.group_id
                    JOIN subjects sub ON sub.id = s.subject_id
                    WHERE s.status <> 'отменено'
                    GROUP BY g.name, sub.name, s.lesson_type
                    ORDER BY g.name, sub.name";
                NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, conn);
                DataTable dt = new DataTable();
                adapter.Fill(dt);
                LoadGrid.ItemsSource = dt.DefaultView;
            }
        }

        private void btnCompare_Click(object sender, RoutedEventArgs e)
        {
            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    WITH lesson_groups AS (
                        SELECT id AS schedule_id, group_id FROM schedule
                        UNION ALL
                        SELECT schedule_id, group_id FROM schedule_additional_groups
                    )
                    SELECT
                        g.name AS ""Группа"",
                        g.student_count AS ""Студентов"",
                        COALESCE(SUM(s.hours_count), 0) AS ""Академических часов за семестр"",
                        ROUND(COALESCE(SUM(s.hours_count), 0) / 18, 1) AS ""Академических часов в неделю"",
                        COUNT(CASE WHEN sub.assessment_type = 'Экзамен' THEN 1 END) AS ""Экзаменов"",
                        COUNT(CASE WHEN sub.assessment_type = 'Зачёт' THEN 1 END) AS ""Зачётов"",
                        CASE
                            WHEN ROUND(COALESCE(SUM(s.hours_count), 0) / 18, 1) > 30 THEN 'ПРЕВЫШЕНИЕ!'
                            ELSE 'Норма'
                        END AS ""Контроль нагрузки""
                    FROM groups g
                    LEFT JOIN lesson_groups lg ON g.id = lg.group_id
                    LEFT JOIN schedule s ON s.id = lg.schedule_id AND s.status <> 'отменено'
                    LEFT JOIN subjects sub ON sub.id = s.subject_id
                    GROUP BY g.id, g.name, g.student_count
                    ORDER BY g.name";
                NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, conn);
                DataTable dt = new DataTable();
                adapter.Fill(dt);
                CompareGrid.ItemsSource = dt.DefaultView;
            }
        }
    }
}
