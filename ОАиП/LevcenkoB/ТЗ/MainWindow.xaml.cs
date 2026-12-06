using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class MainWindow : Window
    {
        private string connectionString = "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";

        private DateTime weekStart = GetMonday(DateTime.Today);
        private bool isUpdatingWeekDate;

        private static DateTime GetMonday(DateTime date)
        {
            int daysFromMonday = ((int)date.DayOfWeek + 6) % 7;
            return date.Date.AddDays(-daysFromMonday);
        }

        public MainWindow()
        {
            InitializeComponent();

            isUpdatingWeekDate = true;
            dpWeekDate.SelectedDate = DateTime.Today;
            isUpdatingWeekDate = false;

            LoadFilters();
        }

        private void LoadFilters()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    string sqlGroups = "SELECT id, name FROM groups ORDER BY name;";
                    NpgsqlDataAdapter adapterG = new NpgsqlDataAdapter(sqlGroups, conn);
                    DataTable dtG = new DataTable();
                    adapterG.Fill(dtG);

                    DataRow allGroupRow = dtG.NewRow();
                    allGroupRow["id"] = 0;
                    allGroupRow["name"] = "Все группы";
                    dtG.Rows.InsertAt(allGroupRow, 0);

                    cmbGroupFilter.ItemsSource = dtG.DefaultView;
                    cmbGroupFilter.DisplayMemberPath = "name";
                    cmbGroupFilter.SelectedValuePath = "id";
                    cmbGroupFilter.SelectedIndex = 0;

                    string sqlTeachers = "SELECT id, full_name FROM teachers ORDER BY full_name;";
                    NpgsqlDataAdapter adapterT = new NpgsqlDataAdapter(sqlTeachers, conn);
                    DataTable dtT = new DataTable();
                    adapterT.Fill(dtT);

                    DataRow allTeacherRow = dtT.NewRow();
                    allTeacherRow["id"] = 0;
                    allTeacherRow["full_name"] = "Все преподаватели";
                    dtT.Rows.InsertAt(allTeacherRow, 0);

                    cmbTeacherFilter.ItemsSource = dtT.DefaultView;
                    cmbTeacherFilter.DisplayMemberPath = "full_name";
                    cmbTeacherFilter.SelectedValuePath = "id";
                    cmbTeacherFilter.SelectedIndex = 0;
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки фильтров: " + ex.Message); }
        }

        private void cmbGroupFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbGroupFilter.SelectedValue == null) return;
            LoadData();
        }

        private void cmbTeacherFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbTeacherFilter.SelectedValue == null) return;
            LoadData();
        }

        private void btnLoadData_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
            LoadAssessments();
        }

        private void View_Changed(object sender, RoutedEventArgs e)
        {
            if (pnlList == null || pnlGrid == null) return;

            if (rbList.IsChecked == true)
            {
                pnlList.Visibility = Visibility.Visible;
                pnlGrid.Visibility = Visibility.Collapsed;
            }
            else
            {
                pnlList.Visibility = Visibility.Collapsed;
                pnlGrid.Visibility = Visibility.Visible;
                DrawWeekGrid();
            }
        }

        private void LoadData()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    int groupId = cmbGroupFilter.SelectedValue != null ? Convert.ToInt32(cmbGroupFilter.SelectedValue) : 0;
                    int teacherId = cmbTeacherFilter.SelectedValue != null ? Convert.ToInt32(cmbTeacherFilter.SelectedValue) : 0;

                    string whereClause = " WHERE 1=1 ";
                    if (groupId > 0) whereClause += " AND s.group_id = " + groupId;
                    if (teacherId > 0) whereClause += " AND s.teacher_id = " + teacherId;

                    string sql = $@"
                        SELECT 
                            s.id AS ""ID"", 
                            t.full_name AS ""Преподаватель"", 
                            sub.name AS ""Предмет"",
                            s.lesson_type AS ""Тип"",
                            s.auditorium_number AS ""Аудитория"",
                            g.name AS ""Группа"",
                            s.day_of_week AS ""DayOfWeek"",
                            s.lesson_date AS ""Дата"",
                            s.start_time AS ""StartTime"",
                            TO_CHAR(s.start_time, 'HH24:MI') || ' - ' || TO_CHAR(s.end_time, 'HH24:MI') AS ""Время"",
                            s.status AS ""Статус""
                        FROM schedule s
                        JOIN teachers t ON s.teacher_id = t.id
                        JOIN subjects sub ON s.subject_id = sub.id
                        JOIN groups g ON s.group_id = g.id
                        {whereClause}
                        ORDER BY s.lesson_date, s.start_time;";

                    NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    ScheduleDataGrid.ItemsSource = dt.DefaultView;

                    if (rbGrid.IsChecked == true) DrawWeekGrid();
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки: " + ex.Message); }
        }

        private void DrawWeekGrid()
        {
            if (ScheduleDataGrid.ItemsSource == null) return;

            WeekGrid.Children.Clear();
            WeekGrid.RowDefinitions.Clear();
            WeekGrid.ColumnDefinitions.Clear();

            // Первый столбец - время, остальные семь - дни недели.
            WeekGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            for (int i = 0; i < 7; i++)
                WeekGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            WeekGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(60) });

            string[] times =
            {
                "09:00 - 10:30",
                "10:40 - 12:10",
                "12:40 - 14:10",
                "14:20 - 15:50",
                "16:00 - 17:30"
            };

            for (int i = 0; i < times.Length; i++)
                WeekGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(100) });

            Brush headerBackground = (Brush)new BrushConverter().ConvertFrom("#F3F4F6");
            Brush borderBrush = (Brush)new BrushConverter().ConvertFrom("#E5E7EB");
            Brush mutedBrush = (Brush)new BrushConverter().ConvertFrom("#6B7280");

            Border timeHeader = new Border
            {
                Background = headerBackground,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(0, 0, 1, 1)
            };

            timeHeader.Child = new TextBlock
            {
                Text = "Время",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = FontWeights.Bold,
                Foreground = mutedBrush
            };

            Grid.SetRow(timeHeader, 0);
            Grid.SetColumn(timeHeader, 0);
            WeekGrid.Children.Add(timeHeader);

            string[] dayNames = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" };

            for (int i = 0; i < 7; i++)
            {
                DateTime currentDate = weekStart.AddDays(i);

                Border dayHeader = new Border
                {
                    Background = headerBackground,
                    BorderBrush = borderBrush,
                    BorderThickness = new Thickness(0, 0, 1, 1)
                };

                StackPanel panel = new StackPanel
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                panel.Children.Add(new TextBlock
                {
                    Text = dayNames[i],
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(55, 65, 81)),
                    HorizontalAlignment = HorizontalAlignment.Center
                });

                panel.Children.Add(new TextBlock
                {
                    Text = currentDate.ToString("dd.MM.yyyy"),
                    Foreground = currentDate.Date == DateTime.Today
                        ? new SolidColorBrush(Color.FromRgb(239, 68, 68))
                        : mutedBrush,
                    FontWeight = currentDate.Date == DateTime.Today
                        ? FontWeights.Bold : FontWeights.Normal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    FontSize = 11
                });

                dayHeader.Child = panel;
                Grid.SetRow(dayHeader, 0);
                Grid.SetColumn(dayHeader, i + 1);
                WeekGrid.Children.Add(dayHeader);
            }

            for (int i = 0; i < times.Length; i++)
            {
                Border timeCell = new Border
                {
                    BorderBrush = borderBrush,
                    BorderThickness = new Thickness(0, 0, 1, 1),
                    Background = (Brush)new BrushConverter().ConvertFrom("#F9FAFB"),
                    Child = new TextBlock
                    {
                        Text = times[i],
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        FontSize = 12,
                        Foreground = mutedBrush
                    }
                };

                Grid.SetRow(timeCell, i + 1);
                Grid.SetColumn(timeCell, 0);
                WeekGrid.Children.Add(timeCell);
            }

            for (int rowIndex = 1; rowIndex <= times.Length; rowIndex++)
            {
                for (int columnIndex = 1; columnIndex <= 7; columnIndex++)
                {
                    Border cell = new Border
                    {
                        BorderBrush = borderBrush,
                        BorderThickness = new Thickness(0, 0, 1, 1)
                    };

                    Grid.SetRow(cell, rowIndex);
                    Grid.SetColumn(cell, columnIndex);
                    WeekGrid.Children.Add(cell);
                }
            }

            if (WeekRangeText != null)
            {
                DateTime weekEnd = weekStart.AddDays(6);
                WeekRangeText.Text = weekStart.ToString("dd.MM.yyyy") +
                    " - " + weekEnd.ToString("dd.MM.yyyy");
            }

            DataView view = ScheduleDataGrid.ItemsSource as DataView;
            if (view == null) return;

            DateTime weekEndExclusive = weekStart.AddDays(7);

            foreach (DataRowView row in view)
            {
                DateTime lessonDate = Convert.ToDateTime(row["Дата"]).Date;

                if (lessonDate < weekStart || lessonDate >= weekEndExclusive)
                    continue;

                int dayColumn = ((int)lessonDate.DayOfWeek + 6) % 7 + 1;

                TimeSpan startTime = (TimeSpan)row["StartTime"];
                int rowIndex;

                if (startTime.Hours == 9) rowIndex = 1;
                else if (startTime.Hours == 10) rowIndex = 2;
                else if (startTime.Hours == 12 || startTime.Hours == 13) rowIndex = 3;
                else if (startTime.Hours == 14 || startTime.Hours == 15) rowIndex = 4;
                else if (startTime.Hours >= 16) rowIndex = 5;
                else rowIndex = 1;

                Border card = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Margin = new Thickness(2),
                    Padding = new Thickness(5),
                    Background = new SolidColorBrush(Color.FromRgb(224, 231, 255)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(79, 70, 229)),
                    BorderThickness = new Thickness(2, 0, 0, 0)
                };

                StackPanel cardContent = new StackPanel();

                cardContent.Children.Add(new TextBlock
                {
                    Text = row["Предмет"].ToString(),
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(67, 56, 202)),
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 11
                });

                cardContent.Children.Add(new TextBlock
                {
                    Text = row["Группа"].ToString(),
                    Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128)),
                    FontSize = 10,
                    Margin = new Thickness(0, 2, 0, 0)
                });

                cardContent.Children.Add(new TextBlock
                {
                    Text = "ауд. " + row["Аудитория"].ToString(),
                    Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128)),
                    FontSize = 10
                });

                card.Child = cardContent;

                Grid.SetRow(card, rowIndex);
                Grid.SetColumn(card, dayColumn);
                WeekGrid.Children.Add(card);
            }
        }

        private void dpWeekDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isUpdatingWeekDate || dpWeekDate.SelectedDate == null)
                return;

            weekStart = GetMonday(dpWeekDate.SelectedDate.Value);
            DrawWeekGrid();
        }

        private void SetDisplayedWeek(DateTime date)
        {
            weekStart = GetMonday(date);
            isUpdatingWeekDate = true;
            dpWeekDate.SelectedDate = weekStart;
            isUpdatingWeekDate = false;

            DrawWeekGrid();
        }

        private void btnPreviousWeek_Click(object sender, RoutedEventArgs e)
        {
            SetDisplayedWeek(weekStart.AddDays(-7));
        }

        private void btnNextWeek_Click(object sender, RoutedEventArgs e)
        {
            SetDisplayedWeek(weekStart.AddDays(7));
        }

        private void btnCurrentWeek_Click(object sender, RoutedEventArgs e)
        {
            SetDisplayedWeek(DateTime.Today);
        }

        private void LoadAssessments()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            s.lesson_date AS ""Дата"",
                            g.name AS ""Группа"",
                            sub.name AS ""Дисциплина"",
                            sub.assessment_type AS ""Тип""
                        FROM schedule s
                        JOIN groups g ON s.group_id = g.id
                        JOIN subjects sub ON s.subject_id = sub.id
                        WHERE sub.assessment_type IN ('Зачёт', 'Экзамен')
                        ORDER BY s.lesson_date;";

                    NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    AssessmentsDataGrid.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка при загрузке зачётов: " + ex.Message); }
        }

        private void btnRowDone_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn != null && btn.Tag != null)
            {
                int scheduleId = Convert.ToInt32(btn.Tag);
                ChangeStatus(scheduleId, "проведено");
            }
        }

        private void btnRowCancel_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn != null && btn.Tag != null)
            {
                int scheduleId = Convert.ToInt32(btn.Tag);
                ChangeStatus(scheduleId, "отменено");
            }
        }

        private void ChangeStatus(int id, string newStatus)
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (NpgsqlCommand cmd = new NpgsqlCommand("UPDATE schedule SET status = @status WHERE id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("status", newStatus);
                        cmd.Parameters.AddWithValue("id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadData();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void btnLoadWorkload_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = @"SELECT t.full_name AS ""Преподаватель"", COALESCE(SUM(s.hours_count), 0) AS ""Всего_часов"" FROM teachers t LEFT JOIN schedule s ON t.id = s.teacher_id GROUP BY t.id, t.full_name ORDER BY ""Всего_часов"" DESC;";
                    NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    WorkloadDataGrid.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void btnOpenTeachers_Click(object sender, RoutedEventArgs e) { try { new TeachersListWindow().ShowDialog(); } catch (Exception ex) { MessageBox.Show(ex.Message); } }
        private void btnOpenGroups_Click(object sender, RoutedEventArgs e) { try { new GroupsWindow().ShowDialog(); } catch (Exception ex) { MessageBox.Show(ex.Message); } }
        private void btnClassrooms_Click(object sender, RoutedEventArgs e) { try { new ClassroomsWindow().ShowDialog(); } catch (Exception ex) { MessageBox.Show(ex.Message); } }
        private void btnSubjects_Click(object sender, RoutedEventArgs e) { try { new SubjectsWindow().ShowDialog(); } catch (Exception ex) { MessageBox.Show(ex.Message); } }
        private void btnHolidays_Click(object sender, RoutedEventArgs e) { try { new HolidaysWindow().ShowDialog(); } catch (Exception ex) { MessageBox.Show(ex.Message); } }
        private void btnGroupLoad_Click(object sender, RoutedEventArgs e) { try { new GroupSubjectLoadWindow().ShowDialog(); } catch (Exception ex) { MessageBox.Show(ex.Message); } }
        private void btnAddLesson_Click(object sender, RoutedEventArgs e) { try { new LessonEditWindow().ShowDialog(); LoadData(); } catch (Exception ex) { MessageBox.Show(ex.Message); } }
        private void btnAddTeacher_Click(object sender, RoutedEventArgs e) { try { new TeacherEditWindow(0).ShowDialog(); } catch (Exception ex) { MessageBox.Show(ex.Message); } }

        private void btnMarkAll_Click(object sender, RoutedEventArgs e) => ChangeAllStatus("проведено");
        private void btnCancelAll_Click(object sender, RoutedEventArgs e) => ChangeAllStatus("отменено");

        private void ChangeAllStatus(string newStatus)
        {
            if (MessageBox.Show("Вы уверены, что хотите изменить статус у ВСЕХ пар?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                    {
                        conn.Open();
                        using (NpgsqlCommand cmd = new NpgsqlCommand("UPDATE schedule SET status = @status", conn))
                        {
                            cmd.Parameters.AddWithValue("status", newStatus);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    LoadData();
                }
                catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
            }
        }
    }
}