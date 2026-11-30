using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class HolidaysWindow : Window
    {
        private readonly string connectionString = "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";
        private int selectedHolidayId;
        private bool loading;

        public HolidaysWindow()
        {
            InitializeComponent();
            HolidayDatePicker.SelectedDate = DateTime.Today;
            LoadHolidays();
        }

        private void LoadHolidays()
        {
            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    const string sql = @"SELECT id, holiday_date AS ""Дата"", title AS ""Название"", day_type AS ""Тип""
                                         FROM holidays ORDER BY holiday_date;";
                    using (NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, connection))
                    {
                        DataTable table = new DataTable();
                        adapter.Fill(table);
                        HolidaysGrid.ItemsSource = table.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить календарь: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void HolidaysGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (loading || HolidaysGrid.SelectedItem == null) return;
            DataRowView row = HolidaysGrid.SelectedItem as DataRowView;
            if (row == null) return;
            loading = true;
            selectedHolidayId = Convert.ToInt32(row["id"]);
            HolidayDatePicker.SelectedDate = Convert.ToDateTime(row["Дата"]);
            TitleTextBox.Text = Convert.ToString(row["Название"]);
            string dayType = Convert.ToString(row["Тип"]);
            foreach (ComboBoxItem item in DayTypeComboBox.Items)
            {
                if (Convert.ToString(item.Content) == dayType)
                {
                    DayTypeComboBox.SelectedItem = item;
                    break;
                }
            }
            LoadNotes(selectedHolidayId);
            FormTitle.Text = "Редактирование дня";
            loading = false;
        }

        private void LoadNotes(int id)
        {
            using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
            {
                connection.Open();
                using (NpgsqlCommand command = new NpgsqlCommand("SELECT notes FROM holidays WHERE id=@id;", connection))
                {
                    command.Parameters.AddWithValue("id", id);
                    object value = command.ExecuteScalar();
                    NotesTextBox.Text = value == null || value == DBNull.Value ? "" : Convert.ToString(value);
                }
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!HolidayDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Выберите дату.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            string title = TitleTextBox.Text.Trim();
            if (title.Length == 0)
            {
                MessageBox.Show("Введите название дня.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                TitleTextBox.Focus();
                return;
            }
            ComboBoxItem selected = DayTypeComboBox.SelectedItem as ComboBoxItem;
            string dayType = selected == null ? "Праздник" : Convert.ToString(selected.Content);

            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    const string duplicateSql = @"SELECT COUNT(*) FROM holidays WHERE holiday_date=@date AND id<>@id;";
                    using (NpgsqlCommand duplicate = new NpgsqlCommand(duplicateSql, connection))
                    {
                        duplicate.Parameters.AddWithValue("date", HolidayDatePicker.SelectedDate.Value.Date);
                        duplicate.Parameters.AddWithValue("id", selectedHolidayId);
                        if (Convert.ToInt32(duplicate.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show("На эту дату уже заведена запись. Отредактируйте её.", "Дубликат даты", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }
                    string sql = selectedHolidayId == 0
                        ? "INSERT INTO holidays (holiday_date,title,day_type,notes) VALUES (@date,@title,@type,@notes);"
                        : "UPDATE holidays SET holiday_date=@date,title=@title,day_type=@type,notes=@notes WHERE id=@id;";
                    using (NpgsqlCommand command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("date", HolidayDatePicker.SelectedDate.Value.Date);
                        command.Parameters.AddWithValue("title", title);
                        command.Parameters.AddWithValue("type", dayType);
                        command.Parameters.AddWithValue("notes", string.IsNullOrWhiteSpace(NotesTextBox.Text) ? (object)DBNull.Value : NotesTextBox.Text.Trim());
                        if (selectedHolidayId != 0) command.Parameters.AddWithValue("id", selectedHolidayId);
                        command.ExecuteNonQuery();
                    }
                }
                LoadHolidays();
                NewButton_Click(null, null);
                MessageBox.Show("Запись календаря сохранена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedHolidayId == 0)
            {
                MessageBox.Show("Выберите запись.", "Удаление", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (MessageBox.Show("Удалить выбранную запись?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    using (NpgsqlCommand command = new NpgsqlCommand("DELETE FROM holidays WHERE id=@id;", connection))
                    {
                        command.Parameters.AddWithValue("id", selectedHolidayId);
                        command.ExecuteNonQuery();
                    }
                }
                LoadHolidays();
                NewButton_Click(null, null);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void NewButton_Click(object sender, RoutedEventArgs e)
        {
            selectedHolidayId = 0;
            HolidaysGrid.SelectedItem = null;
            HolidayDatePicker.SelectedDate = DateTime.Today;
            TitleTextBox.Clear();
            NotesTextBox.Clear();
            DayTypeComboBox.SelectedIndex = 0;
            FormTitle.Text = "Новый день";
        }
    }
}
