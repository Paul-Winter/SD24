using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class ClassroomsWindow : Window
    {
        private readonly string connectionString =
            "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";

        private int selectedClassroomId = 0;
        private bool isLoadingSelection = false;

        public ClassroomsWindow()
        {
            InitializeComponent();
            LoadClassrooms();
        }

        private void LoadClassrooms()
        {
            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    const string sql = @"
                        SELECT id, number, capacity, room_type
                        FROM classrooms
                        WHERE is_deleted = FALSE
                        ORDER BY number;";

                    using (NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, connection))
                    {
                        DataTable table = new DataTable();
                        adapter.Fill(table);
                        ClassroomsGrid.ItemsSource = table.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить аудитории: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClassroomsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ClassroomsGrid.SelectedItem == null || isLoadingSelection)
                return;

            DataRowView row = ClassroomsGrid.SelectedItem as DataRowView;
            if (row == null)
                return;

            isLoadingSelection = true;
            try
            {
                selectedClassroomId = Convert.ToInt32(row["id"]);
                NumberTextBox.Text = Convert.ToString(row["number"]);
                CapacityTextBox.Text = row["capacity"] == DBNull.Value ? "" : Convert.ToString(row["capacity"]);

                string roomType = Convert.ToString(row["room_type"]);
                RoomTypeComboBox.Text = roomType;

                LoadAdditionalFields(selectedClassroomId);
                FormTitle.Text = "Редактирование аудитории";
            }
            finally
            {
                isLoadingSelection = false;
            }
        }

        private void LoadAdditionalFields(int classroomId)
        {
            using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
            {
                connection.Open();
                const string sql = "SELECT equipment, notes FROM classrooms WHERE id = @id;";
                using (NpgsqlCommand command = new NpgsqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("id", classroomId);
                    using (NpgsqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            EquipmentTextBox.Text = reader["equipment"] == DBNull.Value ? "" : Convert.ToString(reader["equipment"]);
                            NotesTextBox.Text = reader["notes"] == DBNull.Value ? "" : Convert.ToString(reader["notes"]);
                        }
                    }
                }
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string number = NumberTextBox.Text.Trim();
            string roomType = RoomTypeComboBox.Text.Trim();
            string capacityText = CapacityTextBox.Text.Trim();

            if (number.Length == 0)
            {
                MessageBox.Show("Укажите номер аудитории.", "Проверка данных",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                NumberTextBox.Focus();
                return;
            }

            int capacity;
            if (!int.TryParse(capacityText, out capacity) || capacity <= 0)
            {
                MessageBox.Show("Вместимость должна быть целым положительным числом.", "Проверка данных",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                CapacityTextBox.Focus();
                return;
            }

            if (roomType.Length == 0)
                roomType = "Обычная";

            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();

                    if (selectedClassroomId == 0)
                    {
                        int deletedId = 0;
                        using (NpgsqlCommand find = new NpgsqlCommand(
                            "SELECT id FROM classrooms WHERE number=@number AND is_deleted = TRUE LIMIT 1;", connection))
                        {
                            find.Parameters.AddWithValue("number", number);
                            object val = find.ExecuteScalar();
                            if (val != null && val != DBNull.Value) deletedId = Convert.ToInt32(val);
                        }

                        if (deletedId != 0)
                        {
                            using (NpgsqlCommand restore = new NpgsqlCommand(@"
                                UPDATE classrooms
                                SET number=@number, capacity=@capacity, room_type=@room_type,
                                    equipment=@equipment, notes=@notes, is_deleted=FALSE
                                WHERE id=@id;", connection))
                            {
                                restore.Parameters.AddWithValue("number", number);
                                restore.Parameters.AddWithValue("capacity", capacity);
                                restore.Parameters.AddWithValue("room_type", roomType);
                                restore.Parameters.AddWithValue("equipment", string.IsNullOrWhiteSpace(EquipmentTextBox.Text) ? (object)DBNull.Value : EquipmentTextBox.Text.Trim());
                                restore.Parameters.AddWithValue("notes", string.IsNullOrWhiteSpace(NotesTextBox.Text) ? (object)DBNull.Value : NotesTextBox.Text.Trim());
                                restore.Parameters.AddWithValue("id", deletedId);
                                restore.ExecuteNonQuery();
                            }
                            LoadClassrooms();
                            ClearForm();
                            MessageBox.Show("Аудитория восстановлена из корзины и обновлена.", "Готово",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            return;
                        }

                        using (NpgsqlCommand command = new NpgsqlCommand(@"
                            INSERT INTO classrooms (number, capacity, room_type, equipment, notes)
                            VALUES (@number, @capacity, @room_type, @equipment, @notes);", connection))
                        {
                            command.Parameters.AddWithValue("number", number);
                            command.Parameters.AddWithValue("capacity", capacity);
                            command.Parameters.AddWithValue("room_type", roomType);
                            command.Parameters.AddWithValue("equipment", string.IsNullOrWhiteSpace(EquipmentTextBox.Text) ? (object)DBNull.Value : EquipmentTextBox.Text.Trim());
                            command.Parameters.AddWithValue("notes", string.IsNullOrWhiteSpace(NotesTextBox.Text) ? (object)DBNull.Value : NotesTextBox.Text.Trim());
                            command.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        using (NpgsqlCommand command = new NpgsqlCommand(@"
                            UPDATE classrooms
                            SET number=@number, capacity=@capacity, room_type=@room_type,
                                equipment=@equipment, notes=@notes
                            WHERE id=@id;", connection))
                        {
                            command.Parameters.AddWithValue("number", number);
                            command.Parameters.AddWithValue("capacity", capacity);
                            command.Parameters.AddWithValue("room_type", roomType);
                            command.Parameters.AddWithValue("equipment", string.IsNullOrWhiteSpace(EquipmentTextBox.Text) ? (object)DBNull.Value : EquipmentTextBox.Text.Trim());
                            command.Parameters.AddWithValue("notes", string.IsNullOrWhiteSpace(NotesTextBox.Text) ? (object)DBNull.Value : NotesTextBox.Text.Trim());
                            command.Parameters.AddWithValue("id", selectedClassroomId);
                            command.ExecuteNonQuery();
                        }
                    }
                }

                LoadClassrooms();
                ClearForm();
                MessageBox.Show("Аудитория сохранена.", "Готово",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                MessageBox.Show("Аудитория с таким номером уже существует.", "Дубликат",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedClassroomId == 0)
            {
                MessageBox.Show("Сначала выберите аудиторию в списке.", "Удаление",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult answer = MessageBox.Show(
                "Переместить выбранную аудиторию в корзину? Записи расписания сохранятся.",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
                return;

            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    using (NpgsqlCommand command = new NpgsqlCommand(
                        "UPDATE classrooms SET is_deleted = TRUE WHERE id = @id;", connection))
                    {
                        command.Parameters.AddWithValue("id", selectedClassroomId);
                        command.ExecuteNonQuery();
                    }
                }

                LoadClassrooms();
                ClearForm();
                MessageBox.Show("Аудитория перемещена в корзину.", "Готово",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при удалении: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadClassrooms();
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        private void ClearForm()
        {
            selectedClassroomId = 0;
            ClassroomsGrid.SelectedItem = null;
            NumberTextBox.Clear();
            CapacityTextBox.Clear();
            RoomTypeComboBox.Text = "Обычная";
            EquipmentTextBox.Clear();
            NotesTextBox.Clear();
            FormTitle.Text = "Новая аудитория";
        }
    }
}