using System;
using System.Data;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class LessonEditWindow : Window
    {
        private readonly string connectionString = "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";
        private DataTable groupsTable;

        public LessonEditWindow()
        {
            InitializeComponent();
            LessonDatePicker.SelectedDate = DateTime.Today;
            StartTimeTextBox.TextChanged += TimeTextBox_TextChanged;
            EndTimeTextBox.TextChanged += TimeTextBox_TextChanged;
            UpdateHoursInfo();
            LoadReferenceData();
        }

        private void TimeTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateHoursInfo();
        }

        private void UpdateHoursInfo()
        {
            if (HoursInfoText == null || StartTimeTextBox == null || EndTimeTextBox == null)
                return;

            TimeSpan startTime;
            TimeSpan endTime;
            bool validStart = TimeSpan.TryParseExact(StartTimeTextBox.Text.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out startTime);
            bool validEnd = TimeSpan.TryParseExact(EndTimeTextBox.Text.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out endTime);

            if (validStart && validEnd && endTime > startTime)
            {
                decimal minutes = Convert.ToDecimal((endTime - startTime).TotalMinutes);
                decimal academicHours = Math.Round(minutes / 45m, 1, MidpointRounding.AwayFromZero);
                HoursInfoText.Text = "Продолжительность: " + minutes.ToString("0") + " минут = " +
                    academicHours.ToString("0.0") + " академ. ч.";
            }
            else
            {
                HoursInfoText.Text = "Введите корректное время начала и окончания.";
            }
        }

        private void LoadReferenceData()
        {
            try
            {
                using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    LoadCombo(TeacherComboBox, "SELECT id, full_name FROM teachers ORDER BY full_name;", connection);
                    LoadCombo(SubjectComboBox, "SELECT id, name FROM subjects ORDER BY name;", connection);
                    groupsTable = new DataTable();
                    using (NpgsqlDataAdapter adapter = new NpgsqlDataAdapter("SELECT id, name, student_count FROM groups ORDER BY name;", connection))
                        adapter.Fill(groupsTable);
                    GroupsListBox.ItemsSource = groupsTable.DefaultView;
                    LoadCombo(ClassroomComboBox, "SELECT id, number, capacity FROM classrooms ORDER BY number;", connection);
                }
                if (TeacherComboBox.Items.Count > 0) TeacherComboBox.SelectedIndex = 0;
                if (SubjectComboBox.Items.Count > 0) SubjectComboBox.SelectedIndex = 0;
                if (GroupsListBox.Items.Count > 0) GroupsListBox.SelectedIndex = 0;
                if (ClassroomComboBox.Items.Count > 0) ClassroomComboBox.SelectedIndex = 0;
                UpdateGroupsInfo();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить списки. Проверьте, что миграции 001 и 002 выполнены.\n\n" + ex.Message,
                    "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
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

            TimeSpan startTime;
            TimeSpan endTime;
            if (!TimeSpan.TryParseExact(StartTimeTextBox.Text.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out startTime) ||
                !TimeSpan.TryParseExact(EndTimeTextBox.Text.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out endTime) ||
                startTime < TimeSpan.Zero || endTime >= TimeSpan.FromDays(1) || endTime <= startTime)
            {
                MessageBox.Show("Введите время в формате ЧЧ:ММ, например 09:00 и 10:30. Окончание должно быть позже начала.",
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
            // Учебная нагрузка хранится в академических часах: 1 академический час = 45 минут.
            decimal durationMinutes = Convert.ToDecimal((endTime - startTime).TotalMinutes);
            decimal hours = Math.Round(durationMinutes / 45m, 1, MidpointRounding.AwayFromZero);
            ComboBoxItem typeItem = LessonTypeComboBox.SelectedItem as ComboBoxItem;
            string lessonType = typeItem == null ? "Лекция" : Convert.ToString(typeItem.Content);
            int dayOfWeek = lessonDate.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)lessonDate.DayOfWeek;
            int weekNumber = CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(
                lessonDate, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);

            // Учебный год: сентябрь-декабрь относятся к году, который начинается в этом году;
            // январь-август — к учебному году, начавшемуся в предыдущем календарном году.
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
                            "SELECT title FROM holidays WHERE holiday_date=@date AND day_type IN ('Праздник','Выходной') LIMIT 1;", connection, transaction))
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

                        using (NpgsqlCommand capacity = new NpgsqlCommand("SELECT capacity FROM classrooms WHERE id=@id;", connection, transaction))
                        {
                            capacity.Parameters.AddWithValue("id", classroomId);
                            object capacityValue = capacity.ExecuteScalar();
                            if (capacityValue != null && capacityValue != DBNull.Value && Convert.ToInt32(capacityValue) < totalStudents)
                            {
                                MessageBox.Show("В аудитории " + classroomNumber + " недостаточно мест. Вместимость: " +
                                    Convert.ToInt32(capacityValue) + ", студентов в выбранных группах: " + totalStudents + ".",
                                    "Недостаточная вместимость", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }
                            if (capacityValue == null || capacityValue == DBNull.Value)
                            {
                                MessageBox.Show("Для аудитории " + classroomNumber + " не указана вместимость. Укажите её в справочнике аудиторий перед созданием пары.",
                                    "Не указана вместимость", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }
                        }

                        // Каждая выбранная группа должна иметь учебный план на соответствующий год и семестр.
                        foreach (int groupId in groupIds)
                        {
                            decimal plannedHours;
                            using (NpgsqlCommand plan = new NpgsqlCommand(@"
                                SELECT planned_hours FROM group_subject_load
                                WHERE group_id=@group_id AND subject_id=@subject_id
                                  AND academic_year=@academic_year AND semester=@semester;", connection, transaction))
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
                                WHERE s.subject_id=@subject_id AND s.status <> 'отменено'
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
                                usedHours = Convert.ToDecimal(used.ExecuteScalar());
                            }

                            if (usedHours + hours > plannedHours)
                            {
                                DataRow[] selected = groupsTable.Select("id=" + groupId);
                                string groupName = selected.Length > 0 ? Convert.ToString(selected[0]["name"]) : groupId.ToString();
                                MessageBox.Show("Нельзя добавить пару для группы " + groupName + ": план по дисциплине будет превышен.\n\n" +
                                    "План: " + plannedHours.ToString("0.##") + " академ. ч.\nУже запланировано: " + usedHours.ToString("0.##") + " академ. ч.\n" +
                                    "Новое занятие: " + hours.ToString("0.##") + " академ. ч.\nОстанется: " + Math.Max(0, plannedHours - usedHours).ToString("0.##") + " академ. ч.",
                                    "Превышение учебного плана", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }
                        }

                        // Проверка пересечений преподавателя, выбранных групп и аудитории.
                        const string conflictSql = @"
                            SELECT COUNT(*) FROM schedule s
                            WHERE s.lesson_date=@date AND s.status <> 'отменено'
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
                            if (Convert.ToInt32(conflict.ExecuteScalar()) > 0)
                            {
                                MessageBox.Show("Обнаружено пересечение по времени. Преподаватель, одна из выбранных групп или аудитория уже заняты.",
                                    "Конфликт расписания", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }
                        }

                        const string insertSql = @"INSERT INTO schedule
                            (teacher_id, subject_id, group_id, auditorium_number, classroom_id,
                             day_of_week, lesson_date, start_time, end_time, status,
                             is_teacher_present, hours_count, lesson_type, week_number)
                            VALUES (@teacher_id, @subject_id, @group_id, @auditorium_number, @classroom_id,
                                    @day_of_week, @lesson_date, @start_time, @end_time, 'ожидается',
                                    FALSE, @hours_count, @lesson_type, @week_number)
                            RETURNING id;";
                        int scheduleId;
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

                MessageBox.Show("Занятие успешно добавлено.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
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
