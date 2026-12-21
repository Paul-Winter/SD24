using System;
using System.Data;
using System.Globalization;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class LessonEditWindow : Window
    {
        private readonly string connectionString = "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";
        private DataTable groupsTable;
        private readonly int editScheduleId;

        private static readonly string[] DefaultTimeSlots =
        {
            "09:00 - 10:30",
            "10:40 - 12:10",
            "12:40 - 14:10",
            "14:20 - 15:50",
            "16:00 - 17:30"
        };

        public LessonEditWindow(int scheduleId = 0)
        {
            InitializeComponent();
            editScheduleId = scheduleId;
            LessonDatePicker.SelectedDate = DateTime.Today;

            foreach (string slot in DefaultTimeSlots)
                TimeSlotComboBox.Items.Add(slot);
            TimeSlotComboBox.SelectedIndex = 0;

            UpdateHoursInfo();
            LoadReferenceData();

            if (editScheduleId > 0)
            {
                Title = "Редактирование пары";
                HeaderText.Text = "Редактирование занятия";
                LoadLessonForEdit();
            }
        }

        private void TimeSlotComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateHoursInfo();
        }

        private bool TryGetSelectedTime(out TimeSpan startTime, out TimeSpan endTime)
        {
            startTime = TimeSpan.Zero;
            endTime = TimeSpan.Zero;

            string slot = TimeSlotComboBox.SelectedItem as string;
            if (string.IsNullOrWhiteSpace(slot)) return false;

            string[] parts = slot.Split(new[] { " - " }, StringSplitOptions.None);
            if (parts.Length != 2) return false;

            return TimeSpan.TryParseExact(parts[0].Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out startTime)
                && TimeSpan.TryParseExact(parts[1].Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out endTime)
                && endTime > startTime;
        }

        private void UpdateHoursInfo()
        {
            if (HoursInfoText == null || TimeSlotComboBox == null) return;

            TimeSpan startTime, endTime;
            if (TryGetSelectedTime(out startTime, out endTime))
            {
                decimal minutes = Convert.ToDecimal((endTime - startTime).TotalMinutes);
                decimal academicHours = Math.Round(minutes / 45m, 1, MidpointRounding.AwayFromZero);
                HoursInfoText.Text = "Продолжительность: " + minutes.ToString("0") + " минут = " +
                    academicHours.ToString("0.0") + " академ. ч.";
            }
            else
            {
                HoursInfoText.Text = "Выберите время занятия из списка.";
            }
        }

        private void LoadReferenceData()
        {
            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    LoadCombo(TeacherComboBox, "SELECT id, full_name FROM teachers WHERE is_deleted = FALSE ORDER BY full_name;", connection);
                    LoadCombo(SubjectComboBox, "SELECT id, name FROM subjects WHERE is_deleted = FALSE ORDER BY name;", connection);
                    groupsTable = new DataTable();
                    using (NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(
                        "SELECT id, name, student_count FROM groups WHERE is_deleted = FALSE ORDER BY name;", connection))
                        adapter.Fill(groupsTable);
                    GroupsListBox.ItemsSource = groupsTable.DefaultView;
                    LoadCombo(ClassroomComboBox, "SELECT id, number, capacity FROM classrooms WHERE is_deleted = FALSE ORDER BY number;", connection);
                }
                if (TeacherComboBox.Items.Count > 0) TeacherComboBox.SelectedIndex = 0;
                if (SubjectComboBox.Items.Count > 0) SubjectComboBox.SelectedIndex = 0;
                if (GroupsListBox.Items.Count > 0) GroupsListBox.SelectedIndex = 0;
                if (ClassroomComboBox.Items.Count > 0) ClassroomComboBox.SelectedIndex = 0;
                UpdateGroupsInfo();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить списки.\n\n" + ex.Message,
                    "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadLessonForEdit()
        {
            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();

                    int teacherId, subjectId, groupId, classroomId;
                    DateTime lessonDate;
                    TimeSpan startTime, endTime;
                    string lessonType;

                    using (NpgsqlCommand cmd = new NpgsqlCommand(@"
                        SELECT teacher_id, subject_id, group_id, classroom_id, lesson_date,
                               start_time, end_time, lesson_type
                        FROM schedule WHERE id = @id AND is_deleted = FALSE;", connection))
                    {
                        cmd.Parameters.AddWithValue("id", editScheduleId);
                        using (NpgsqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                MessageBox.Show("Пара не найдена или перемещена в корзину.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                                Close();
                                return;
                            }
                            teacherId = Convert.ToInt32(reader["teacher_id"]);
                            subjectId = Convert.ToInt32(reader["subject_id"]);
                            groupId = Convert.ToInt32(reader["group_id"]);
                            classroomId = reader["classroom_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["classroom_id"]);
                            lessonDate = Convert.ToDateTime(reader["lesson_date"]);
                            startTime = (TimeSpan)reader["start_time"];
                            endTime = (TimeSpan)reader["end_time"];
                            lessonType = Convert.ToString(reader["lesson_type"]);
                        }
                    }

                    List<int> groupIds = new List<int> { groupId };
                    using (NpgsqlCommand cmd = new NpgsqlCommand(
                        "SELECT group_id FROM schedule_additional_groups WHERE schedule_id = @id;", connection))
                    {
                        cmd.Parameters.AddWithValue("id", editScheduleId);
                        using (NpgsqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                                groupIds.Add(Convert.ToInt32(reader["group_id"]));
                        }
                    }

                    TeacherComboBox.SelectedValue = teacherId;
                    SubjectComboBox.SelectedValue = subjectId;
                    if (classroomId != 0) ClassroomComboBox.SelectedValue = classroomId;
                    LessonDatePicker.SelectedDate = lessonDate;

                    string slot = startTime.ToString(@"hh\:mm") + " - " + endTime.ToString(@"hh\:mm");
                    if (!TimeSlotComboBox.Items.Contains(slot))
                        TimeSlotComboBox.Items.Add(slot);
                    TimeSlotComboBox.SelectedItem = slot;
                    UpdateHoursInfo();

                    foreach (ComboBoxItem item in LessonTypeComboBox.Items)
                    {
                        if (Convert.ToString(item.Content) == lessonType)
                        {
                            LessonTypeComboBox.SelectedItem = item;
                            break;
                        }
                    }

                    GroupsListBox.SelectedItems.Clear();
                    foreach (DataRowView row in GroupsListBox.Items)
                    {
                        int gid = Convert.ToInt32(row["id"]);
                        if (groupIds.Contains(gid))
                            GroupsListBox.SelectedItems.Add(row);
                    }
                    UpdateGroupsInfo();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить пару: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadCombo(ComboBox comboBox, string sql, NpgsqlConnection connection)
        {
            using (NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, connection))
            {
                DataTable table = new DataTable();
                adapter.Fill(table);
                comboBox.ItemsSource = table.DefaultView;
            }
        }

        private List<int> GetSelectedGroupIds()
        {
            List<int> ids = new List<int>();
            foreach (DataRowView row in GroupsListBox.SelectedItems)
                ids.Add(Convert.ToInt32(row["id"]));
            return ids;
        }

        private int GetSelectedStudentCount()
        {
            int total = 0;
            foreach (DataRowView row in GroupsListBox.SelectedItems)
                total += Convert.ToInt32(row["student_count"]);
            return total;
        }

        private void GroupsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateGroupsInfo();
        }

        private void UpdateGroupsInfo()
        {
            if (GroupsInfoText == null) return;
            List<string> names = new List<string>();
            foreach (DataRowView row in GroupsListBox.SelectedItems)
                names.Add(Convert.ToString(row["name"]));
            GroupsInfoText.Text = names.Count == 0
                ? "Выберите одну или несколько групп."
                : "Выбрано: " + string.Join(", ", names) + ". Всего студентов: " + GetSelectedStudentCount() + ".";
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            List<int> groupIds = GetSelectedGroupIds();
            if (TeacherComboBox.SelectedValue == null || SubjectComboBox.SelectedValue == null ||
                groupIds.Count == 0 || ClassroomComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите преподавателя, дисциплину, хотя бы одну группу и аудиторию.",
                    "Не хватает данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!LessonDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Выберите дату занятия.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            TimeSpan startTime, endTime;
            if (!TryGetSelectedTime(out startTime, out endTime))
            {
                MessageBox.Show("Выберите время занятия из выпадающего списка.",
                    "Неверное время", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView classroomRow = ClassroomComboBox.SelectedItem as DataRowView;
            if (classroomRow == null) return;

            int teacherId = Convert.ToInt32(TeacherComboBox.SelectedValue);
            int subjectId = Convert.ToInt32(SubjectComboBox.SelectedValue);
            int classroomId = Convert.ToInt32(ClassroomComboBox.SelectedValue);
            int totalStudents = GetSelectedStudentCount();
            string classroomNumber = Convert.ToString(classroomRow["number"]);
            DateTime lessonDate = LessonDatePicker.SelectedDate.Value.Date;

            decimal durationMinutes = Convert.ToDecimal((endTime - startTime).TotalMinutes);
            decimal hours = Math.Round(durationMinutes / 45m, 1, MidpointRounding.AwayFromZero);
            ComboBoxItem typeItem = LessonTypeComboBox.SelectedItem as ComboBoxItem;
            string lessonType = typeItem == null ? "Лекция" : Convert.ToString(typeItem.Content);
            int dayOfWeek = lessonDate.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)lessonDate.DayOfWeek;
            int weekNumber = CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(
                lessonDate, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);

            string academicYear = lessonDate.Month >= 9
                ? lessonDate.Year + "-" + (lessonDate.Year + 1)
                : (lessonDate.Year - 1) + "-" + lessonDate.Year;
            int semester = (lessonDate.Month >= 9 || lessonDate.Month == 1) ? 1 : 2;

            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    using (NpgsqlTransaction transaction = connection.BeginTransaction())
                    {
                        using (NpgsqlCommand holiday = new NpgsqlCommand(
                            "SELECT title FROM holidays WHERE holiday_date=@date AND day_type IN ('Праздник','Выходной') AND is_deleted = FALSE LIMIT 1;", connection, transaction))
                        {
                            holiday.Parameters.AddWithValue("date", lessonDate);
                            object holidayName = holiday.ExecuteScalar();
                            if (holidayName != null && holidayName != DBNull.Value)
                            {
                                MessageBox.Show("На выбранную дату отмечен нерабочий день: " + Convert.ToString(holidayName) + ". Измените тип дня в календаре, если занятие действительно проводится.",
                                    "Нерабочий день", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }
                        }

                        using (NpgsqlCommand capacity = new NpgsqlCommand(
                            "SELECT capacity FROM classrooms WHERE id=@id AND is_deleted = FALSE;", connection, transaction))
                        {
                            capacity.Parameters.AddWithValue("id", classroomId);
                            object capacityValue = capacity.ExecuteScalar();
                            if (capacityValue == null || capacityValue == DBNull.Value)
                            {
                                MessageBox.Show("Аудитория " + classroomNumber + " не найдена или перемещена в корзину. Выберите другую аудиторию.",
                                    "Аудитория недоступна", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }
                            if (Convert.ToInt32(capacityValue) < totalStudents)
                            {
                                MessageBox.Show("В аудитории " + classroomNumber + " недостаточно мест. Вместимость: " +
                                    Convert.ToInt32(capacityValue) + ", студентов в выбранных группах: " + totalStudents + ".",
                                    "Недостаточная вместимость", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }
                        }

                        foreach (int groupId in groupIds)
                        {
                            decimal plannedHours;
                            using (NpgsqlCommand plan = new NpgsqlCommand(@"
                                SELECT planned_hours FROM group_subject_load
                                WHERE group_id=@group_id AND subject_id=@subject_id
                                  AND academic_year=@academic_year AND semester=@semester
                                  AND is_deleted = FALSE;", connection, transaction))
                            {
                                plan.Parameters.AddWithValue("group_id", groupId);
                                plan.Parameters.AddWithValue("subject_id", subjectId);
                                plan.Parameters.AddWithValue("academic_year", academicYear);
                                plan.Parameters.AddWithValue("semester", semester);
                                object planValue = plan.ExecuteScalar();
                                if (planValue == null || planValue == DBNull.Value)
                                {
                                    DataRow[] selected = groupsTable.Select("id=" + groupId);
                                    string groupName = selected.Length > 0 ? Convert.ToString(selected[0]["name"]) : groupId.ToString();
                                    MessageBox.Show("Для группы " + groupName + " не задан учебный план по выбранной дисциплине на " +
                                        academicYear + " учебный год, семестр " + semester + ". Сначала добавьте план в разделе «Учебная нагрузка».",
                                        "Не задан учебный план", MessageBoxButton.OK, MessageBoxImage.Warning);
                                    return;
                                }
                                plannedHours = Convert.ToDecimal(planValue);
                            }

                            decimal usedHours;
                            using (NpgsqlCommand used = new NpgsqlCommand(@"
                                SELECT COALESCE(SUM(s.hours_count), 0)
                                FROM schedule s
                                WHERE s.subject_id=@subject_id AND s.status <> 'отменено' AND s.is_deleted = FALSE
                                  AND s.id <> @edit_id
                                  AND s.lesson_date >= @period_start AND s.lesson_date < @period_end
                                  AND (s.group_id=@group_id OR EXISTS (
                                      SELECT 1 FROM schedule_additional_groups sag
                                      WHERE sag.schedule_id=s.id AND sag.group_id=@group_id));", connection, transaction))
                            {
                                DateTime periodStart = semester == 1
                                    ? new DateTime(lessonDate.Month >= 9 ? lessonDate.Year : lessonDate.Year - 1, 9, 1)
                                    : new DateTime(lessonDate.Month >= 2 ? lessonDate.Year : lessonDate.Year - 1, 2, 1);
                                DateTime periodEnd = semester == 1 ? periodStart.AddMonths(5) : periodStart.AddMonths(7);
                                used.Parameters.AddWithValue("subject_id", subjectId);
                                used.Parameters.AddWithValue("group_id", groupId);
                                used.Parameters.AddWithValue("period_start", periodStart);
                                used.Parameters.AddWithValue("period_end", periodEnd);
                                used.Parameters.AddWithValue("edit_id", editScheduleId);
                                usedHours = Convert.ToDecimal(used.ExecuteScalar());
                            }

                            if (usedHours + hours > plannedHours)
                            {
                                DataRow[] selected = groupsTable.Select("id=" + groupId);
                                string groupName = selected.Length > 0 ? Convert.ToString(selected[0]["name"]) : groupId.ToString();
                                MessageBox.Show("Нельзя сохранить пару для группы " + groupName + ": план по дисциплине будет превышен.\n\n" +
                                    "План: " + plannedHours.ToString("0.##") + " академ. ч.\nУже запланировано: " + usedHours.ToString("0.##") + " академ. ч.\n" +
                                    "Новое занятие: " + hours.ToString("0.##") + " академ. ч.\nОстанется: " + Math.Max(0, plannedHours - usedHours).ToString("0.##") + " академ. ч.",
                                    "Превышение учебного плана", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }
                        }

                        const string conflictSql = @"
                            SELECT COUNT(*) FROM schedule s
                            WHERE s.lesson_date=@date AND s.status <> 'отменено' AND s.is_deleted = FALSE
                              AND s.id <> @edit_id
                              AND s.start_time < @end_time AND s.end_time > @start_time
                              AND (
                                  s.teacher_id=@teacher_id
                                  OR s.classroom_id=@classroom_id
                                  OR s.group_id = ANY(@group_ids)
                                  OR EXISTS (
                                      SELECT 1 FROM schedule_additional_groups sag
                                      WHERE sag.schedule_id=s.id AND sag.group_id = ANY(@group_ids)
                                  )
                              );";
                        using (NpgsqlCommand conflict = new NpgsqlCommand(conflictSql, connection, transaction))
                        {
                            conflict.Parameters.AddWithValue("date", lessonDate);
                            conflict.Parameters.AddWithValue("start_time", startTime);
                            conflict.Parameters.AddWithValue("end_time", endTime);
                            conflict.Parameters.AddWithValue("teacher_id", teacherId);
                            conflict.Parameters.AddWithValue("classroom_id", classroomId);
                            conflict.Parameters.AddWithValue("group_ids", groupIds.ToArray());
                            conflict.Parameters.AddWithValue("edit_id", editScheduleId);
                            if (Convert.ToInt32(conflict.ExecuteScalar()) > 0)
                            {
                                MessageBox.Show("Обнаружено пересечение по времени. Преподаватель, одна из выбранных групп или аудитория уже заняты.",
                                    "Конфликт расписания", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }
                        }

                        int scheduleId;
                        if (editScheduleId == 0)
                        {
                            const string insertSql = @"INSERT INTO schedule
                                (teacher_id, subject_id, group_id, auditorium_number, classroom_id,
                                 day_of_week, lesson_date, start_time, end_time, status,
                                 is_teacher_present, hours_count, lesson_type, week_number)
                                VALUES (@teacher_id, @subject_id, @group_id, @auditorium_number, @classroom_id,
                                        @day_of_week, @lesson_date, @start_time, @end_time, 'ожидается',
                                        FALSE, @hours_count, @lesson_type, @week_number)
                                RETURNING id;";
                            using (NpgsqlCommand command = new NpgsqlCommand(insertSql, connection, transaction))
                            {
                                command.Parameters.AddWithValue("teacher_id", teacherId);
                                command.Parameters.AddWithValue("subject_id", subjectId);
                                command.Parameters.AddWithValue("group_id", groupIds[0]);
                                command.Parameters.AddWithValue("auditorium_number", classroomNumber);
                                command.Parameters.AddWithValue("classroom_id", classroomId);
                                command.Parameters.AddWithValue("day_of_week", dayOfWeek);
                                command.Parameters.AddWithValue("lesson_date", lessonDate);
                                command.Parameters.AddWithValue("start_time", startTime);
                                command.Parameters.AddWithValue("end_time", endTime);
                                command.Parameters.AddWithValue("hours_count", hours);
                                command.Parameters.AddWithValue("lesson_type", lessonType);
                                command.Parameters.AddWithValue("week_number", weekNumber);
                                scheduleId = Convert.ToInt32(command.ExecuteScalar());
                            }
                        }
                        else
                        {
                            scheduleId = editScheduleId;
                            const string updateSql = @"
                                UPDATE schedule SET
                                    teacher_id=@teacher_id, subject_id=@subject_id, group_id=@group_id,
                                    auditorium_number=@auditorium_number, classroom_id=@classroom_id,
                                    day_of_week=@day_of_week, lesson_date=@lesson_date,
                                    start_time=@start_time, end_time=@end_time,
                                    hours_count=@hours_count, lesson_type=@lesson_type, week_number=@week_number
                                WHERE id=@id;";
                            using (NpgsqlCommand command = new NpgsqlCommand(updateSql, connection, transaction))
                            {
                                command.Parameters.AddWithValue("teacher_id", teacherId);
                                command.Parameters.AddWithValue("subject_id", subjectId);
                                command.Parameters.AddWithValue("group_id", groupIds[0]);
                                command.Parameters.AddWithValue("auditorium_number", classroomNumber);
                                command.Parameters.AddWithValue("classroom_id", classroomId);
                                command.Parameters.AddWithValue("day_of_week", dayOfWeek);
                                command.Parameters.AddWithValue("lesson_date", lessonDate);
                                command.Parameters.AddWithValue("start_time", startTime);
                                command.Parameters.AddWithValue("end_time", endTime);
                                command.Parameters.AddWithValue("hours_count", hours);
                                command.Parameters.AddWithValue("lesson_type", lessonType);
                                command.Parameters.AddWithValue("week_number", weekNumber);
                                command.Parameters.AddWithValue("id", editScheduleId);
                                command.ExecuteNonQuery();
                            }

                            using (NpgsqlCommand del = new NpgsqlCommand(
                                "DELETE FROM schedule_additional_groups WHERE schedule_id=@id;", connection, transaction))
                            {
                                del.Parameters.AddWithValue("id", editScheduleId);
                                del.ExecuteNonQuery();
                            }
                        }

                        for (int i = 1; i < groupIds.Count; i++)
                        {
                            using (NpgsqlCommand link = new NpgsqlCommand(
                                "INSERT INTO schedule_additional_groups (schedule_id, group_id) VALUES (@schedule_id, @group_id);", connection, transaction))
                            {
                                link.Parameters.AddWithValue("schedule_id", scheduleId);
                                link.Parameters.AddWithValue("group_id", groupIds[i]);
                                link.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();
                    }
                }

                MessageBox.Show(editScheduleId == 0 ? "Занятие успешно добавлено." : "Занятие успешно обновлено.",
                    "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении занятия: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}