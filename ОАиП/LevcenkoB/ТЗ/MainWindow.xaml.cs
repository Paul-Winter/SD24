using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class MainWindow : Window
    {
        private readonly string connectionString =
            "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";

        private readonly DispatcherTimer clockTimer;
        private DateTime weekStartDate;
        private bool suppressDatePicker;

        private readonly string[] timeSlots =
        {
            "09:00 - 10:30",
            "10:40 - 12:10",
            "12:40 - 14:10",
            "14:20 - 15:50",
            "16:00 - 17:30"
        };

        private Point dragStartPoint;
        private LessonCardTag draggedCard;

        private class LessonCardTag
        {
            public int Id;
            public int TeacherId;
            public int GroupId;
            public int ClassroomId;
            public DateTime LessonDate;
            public TimeSpan StartTime;
            public TimeSpan EndTime;
        }

        public MainWindow()
        {
            InitializeComponent();
            txtRole.Text = Session.IsAdmin ? "Администратор" : "Менеджер";

            weekStartDate = GetMonday(DateTime.Today);
            suppressDatePicker = true;
            dpWeekPicker.SelectedDate = weekStartDate;
            suppressDatePicker = false;
            UpdateWeekRangeText();

            clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            clockTimer.Tick += (s, args) => UpdateClock();
            clockTimer.Start();
            UpdateClock();

            LoadFilters();
        }

        private void UpdateClock()
        {
            DateTime now = DateTime.Now;
            txtClock.Text = now.ToString("HH:mm:ss");
            string[] days =
            {
                "воскресенье", "понедельник", "вторник", "среда",
                "четверг", "пятница", "суббота"
            };
            txtDate.Text = now.ToString("dd.MM.yyyy") + ", " + days[(int)now.DayOfWeek];
        }

        private DateTime GetMonday(DateTime date)
        {
            int diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
            return date.Date.AddDays(-diff);
        }

        private void UpdateWeekRangeText()
        {
            txtWeekRange.Text = weekStartDate.ToString("dd.MM.yyyy") + " — " +
                                weekStartDate.AddDays(5).ToString("dd.MM.yyyy");
        }

        private void PrevWeek_Click(object sender, RoutedEventArgs e)
        {
            weekStartDate = weekStartDate.AddDays(-7);
            suppressDatePicker = true;
            dpWeekPicker.SelectedDate = weekStartDate;
            suppressDatePicker = false;
            UpdateWeekRangeText();
            DrawWeekGrid();
        }

        private void NextWeek_Click(object sender, RoutedEventArgs e)
        {
            weekStartDate = weekStartDate.AddDays(7);
            suppressDatePicker = true;
            dpWeekPicker.SelectedDate = weekStartDate;
            suppressDatePicker = false;
            UpdateWeekRangeText();
            DrawWeekGrid();
        }

        private void TodayWeek_Click(object sender, RoutedEventArgs e)
        {
            weekStartDate = GetMonday(DateTime.Today);
            suppressDatePicker = true;
            dpWeekPicker.SelectedDate = weekStartDate;
            suppressDatePicker = false;
            UpdateWeekRangeText();
            DrawWeekGrid();
        }

        private void dpWeekPicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (suppressDatePicker) return;
            if (!dpWeekPicker.SelectedDate.HasValue) return;

            weekStartDate = GetMonday(dpWeekPicker.SelectedDate.Value);
            UpdateWeekRangeText();
            DrawWeekGrid();
        }

        private void LoadFilters()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    string sqlGroups = "SELECT id, name FROM groups WHERE is_deleted = FALSE ORDER BY name;";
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

                    string sqlTeachers = "SELECT id, full_name FROM teachers WHERE is_deleted = FALSE ORDER BY full_name;";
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
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки фильтров: " + ex.Message);
            }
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
            LoadFilters();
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

                    string whereClause = " WHERE 1=1 AND s.is_deleted = FALSE ";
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
                            s.end_time AS ""EndTime"",
                            TO_CHAR(s.start_time, 'HH24:MI') || ' - ' || TO_CHAR(s.end_time, 'HH24:MI') AS ""Время"",
                            s.status AS ""Статус"",
                            s.teacher_id AS ""TeacherId"",
                            s.group_id AS ""GroupId"",
                            s.classroom_id AS ""ClassroomId""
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
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки: " + ex.Message);
            }
        }

        private void DrawWeekGrid()
        {
            if (ScheduleDataGrid.ItemsSource == null) return;

            WeekGrid.Children.Clear();
            WeekGrid.RowDefinitions.Clear();
            WeekGrid.ColumnDefinitions.Clear();

            WeekGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            for (int i = 0; i < 6; i++)
                WeekGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            WeekGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(55) });
            for (int i = 0; i < timeSlots.Length; i++)
                WeekGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(115) });

            Brush headerBg = (Brush)new BrushConverter().ConvertFrom("#F3F4F6");
            Brush borderBrush = (Brush)new BrushConverter().ConvertFrom("#E5E7EB");

            Border timeHeader = new Border { Background = headerBg, BorderBrush = borderBrush, BorderThickness = new Thickness(0, 0, 1, 1) };
            TextBlock timeText = new TextBlock
            {
                Text = "Время",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = FontWeights.Bold,
                Foreground = (Brush)new BrushConverter().ConvertFrom("#6B7280")
            };
            timeHeader.Child = timeText;
            Grid.SetRow(timeHeader, 0);
            Grid.SetColumn(timeHeader, 0);
            WeekGrid.Children.Add(timeHeader);

            DateTime today = DateTime.Today;
            string[] dayNames = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб" };

            for (int i = 0; i < 6; i++)
            {
                DateTime currentDate = weekStartDate.AddDays(i);
                Border dayHeader = new Border { Background = headerBg, BorderBrush = borderBrush, BorderThickness = new Thickness(0, 0, 1, 1) };
                StackPanel sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

                sp.Children.Add(new TextBlock
                {
                    Text = dayNames[i],
                    FontWeight = FontWeights.Bold,
                    Foreground = (Brush)new BrushConverter().ConvertFrom("#374151"),
                    HorizontalAlignment = HorizontalAlignment.Center
                });

                sp.Children.Add(new TextBlock
                {
                    Text = currentDate.ToString("dd.MM.yyyy"),
                    Foreground = currentDate.Date == today.Date
                        ? (Brush)new BrushConverter().ConvertFrom("#EF4444")
                        : (Brush)new BrushConverter().ConvertFrom("#6B7280"),
                    FontWeight = currentDate.Date == today.Date ? FontWeights.Bold : FontWeights.Normal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    FontSize = 11
                });

                dayHeader.Child = sp;
                Grid.SetRow(dayHeader, 0);
                Grid.SetColumn(dayHeader, i + 1);
                WeekGrid.Children.Add(dayHeader);
            }

            for (int i = 0; i < timeSlots.Length; i++)
            {
                Border b = new Border
                {
                    BorderBrush = borderBrush,
                    BorderThickness = new Thickness(0, 0, 1, 1),
                    Background = (Brush)new BrushConverter().ConvertFrom("#F9FAFB")
                };
                TextBlock tb = new TextBlock
                {
                    Text = timeSlots[i],
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    FontSize = 12,
                    Foreground = (Brush)new BrushConverter().ConvertFrom("#6B7280")
                };
                b.Child = tb;
                Grid.SetRow(b, i + 1);
                Grid.SetColumn(b, 0);
                WeekGrid.Children.Add(b);
            }

            Grid[,] cellGrids = new Grid[timeSlots.Length, 6];

            for (int r = 0; r < timeSlots.Length; r++)
            {
                for (int c = 0; c < 6; c++)
                {
                    Grid cellGrid = new Grid { Margin = new Thickness(3) };
                    cellGrids[r, c] = cellGrid;

                    Border cell = new Border
                    {
                        BorderBrush = borderBrush,
                        BorderThickness = new Thickness(0, 0, 1, 1),
                        AllowDrop = true,
                        ClipToBounds = true,
                        Background = Brushes.Transparent,
                        Tag = new Tuple<int, int>(r, c),
                        Child = cellGrid
                    };
                    cell.DragEnter += Cell_DragEnter;
                    cell.DragLeave += Cell_DragLeave;
                    cell.DragOver += Cell_DragOver;
                    cell.Drop += Cell_Drop;

                    Grid.SetRow(cell, r + 1);
                    Grid.SetColumn(cell, c + 1);
                    WeekGrid.Children.Add(cell);
                }
            }

            List<DataRowView>[,] cellRows = new List<DataRowView>[timeSlots.Length, 6];
            for (int r = 0; r < timeSlots.Length; r++)
                for (int c = 0; c < 6; c++)
                    cellRows[r, c] = new List<DataRowView>();

            DataView view = (DataView)ScheduleDataGrid.ItemsSource;
            foreach (DataRowView row in view)
            {
                if (row["Дата"] == DBNull.Value) continue;
                DateTime lessonDate = Convert.ToDateTime(row["Дата"]).Date;

                int dayIndex = (lessonDate - weekStartDate.Date).Days;
                if (dayIndex < 0 || dayIndex > 5) continue;

                TimeSpan startTime = (TimeSpan)row["StartTime"];
                int slotIndex = GetSlotIndex(startTime);
                cellRows[slotIndex, dayIndex].Add(row);
            }

            for (int r = 0; r < timeSlots.Length; r++)
            {
                for (int c = 0; c < 6; c++)
                {
                    var rows = cellRows[r, c];
                    if (rows.Count == 0) continue;

                    Grid cellGrid = cellGrids[r, c];
                    cellGrid.RowDefinitions.Clear();
                    cellGrid.Children.Clear();

                    for (int i = 0; i < rows.Count; i++)
                        cellGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

                    for (int i = 0; i < rows.Count; i++)
                    {
                        DataRowView row = rows[i];

                        LessonCardTag cardTag = new LessonCardTag
                        {
                            Id = Convert.ToInt32(row["ID"]),
                            TeacherId = Convert.ToInt32(row["TeacherId"]),
                            GroupId = Convert.ToInt32(row["GroupId"]),
                            ClassroomId = row["ClassroomId"] == DBNull.Value ? 0 : Convert.ToInt32(row["ClassroomId"]),
                            LessonDate = Convert.ToDateTime(row["Дата"]),
                            StartTime = (TimeSpan)row["StartTime"],
                            EndTime = (TimeSpan)row["EndTime"]
                        };

                        Border card = new Border
                        {
                            CornerRadius = new CornerRadius(6),
                            Margin = new Thickness(2),
                            Padding = new Thickness(6, 3, 6, 3),
                            Background = new SolidColorBrush(Color.FromRgb(224, 231, 255)),
                            BorderBrush = new SolidColorBrush(Color.FromRgb(79, 70, 229)),
                            BorderThickness = new Thickness(3, 0, 0, 0),
                            Cursor = Cursors.Hand,
                            Tag = cardTag,
                            VerticalAlignment = VerticalAlignment.Stretch,
                            HorizontalAlignment = HorizontalAlignment.Stretch,
                            ToolTip = row["Предмет"].ToString() + "\n" +
                                      row["Преподаватель"].ToString() + "\n" +
                                      row["Группа"].ToString() + " • ауд. " + row["Аудитория"].ToString()
                        };

                        StackPanel sp = new StackPanel
                        {
                            VerticalAlignment = VerticalAlignment.Center,
                            HorizontalAlignment = HorizontalAlignment.Center
                        };
                        sp.Children.Add(new TextBlock
                        {
                            Text = row["Предмет"].ToString(),
                            FontWeight = FontWeights.Bold,
                            Foreground = new SolidColorBrush(Color.FromRgb(55, 48, 163)),
                            FontSize = 11,
                            TextWrapping = TextWrapping.Wrap,
                            TextAlignment = TextAlignment.Center,
                            TextTrimming = TextTrimming.CharacterEllipsis
                        });
                        sp.Children.Add(new TextBlock
                        {
                            Text = row["Группа"].ToString() + " • ауд. " + row["Аудитория"].ToString(),
                            Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128)),
                            FontSize = 10,
                            Margin = new Thickness(0, 2, 0, 0),
                            TextWrapping = TextWrapping.Wrap,
                            TextAlignment = TextAlignment.Center
                        });

                        card.Child = sp;

                        ContextMenu cardMenu = new ContextMenu();
                        MenuItem menuEdit = new MenuItem { Header = "Редактировать" };
                        menuEdit.Click += (s, args) =>
                        {
                            LessonEditWindow w = new LessonEditWindow(cardTag.Id);
                            w.Owner = this;
                            if (w.ShowDialog() == true) LoadData();
                        };
                        cardMenu.Items.Add(menuEdit);

                        if (Session.IsManager)
                        {
                            MenuItem menuDelete = new MenuItem { Header = "Удалить" };
                            menuDelete.Click += (s, args) => DeleteLesson(cardTag.Id);
                            cardMenu.Items.Add(menuDelete);
                        }

                        card.ContextMenu = cardMenu;

                        card.MouseLeftButtonDown += Card_MouseLeftButtonDown;
                        card.MouseMove += Card_MouseMove;

                        Grid.SetRow(card, i);
                        cellGrid.Children.Add(card);
                    }
                }
            }
        }

        private bool TryParseSlot(string slot, out TimeSpan start, out TimeSpan end)
        {
            start = TimeSpan.Zero;
            end = TimeSpan.Zero;
            string[] parts = slot.Split(new[] { '-' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2) return false;

            return TimeSpan.TryParseExact(parts[0].Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out start)
                && TimeSpan.TryParseExact(parts[1].Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out end)
                && end > start;
        }

        private int GetSlotIndex(TimeSpan startTime)
        {
            for (int i = 0; i < timeSlots.Length; i++)
            {
                if (TryParseSlot(timeSlots[i], out TimeSpan slotStart, out _) && startTime == slotStart)
                    return i;
            }

            int minutes = (int)startTime.TotalMinutes;
            if (minutes < 10 * 60 + 20) return 0;
            if (minutes < 12 * 60 + 20) return 1;
            if (minutes < 14 * 60) return 2;
            if (minutes < 15 * 60 + 50) return 3;
            return 4;
        }

        private void Card_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            dragStartPoint = e.GetPosition(null);
            draggedCard = (sender as Border)?.Tag as LessonCardTag;
        }

        private void Card_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed || draggedCard == null) return;

            Border card = sender as Border;
            if (card == null) return;

            Point pos = e.GetPosition(null);
            if (Math.Abs(pos.X - dragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(pos.Y - dragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;

            try
            {
                card.Opacity = 0.6;
                DataObject data = new DataObject("LessonCardTag", draggedCard);
                DragDrop.DoDragDrop(card, data, DragDropEffects.Move);
            }
            finally
            {
                card.Opacity = 1.0;
                draggedCard = null;
            }
        }

        private void Cell_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent("LessonCardTag") && sender is Border border)
                border.Background = new SolidColorBrush(Color.FromRgb(238, 242, 255));
        }

        private void Cell_DragLeave(object sender, DragEventArgs e)
        {
            if (sender is Border border)
                border.Background = Brushes.Transparent;
        }

        private void Cell_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent("LessonCardTag")
                ? DragDropEffects.Move
                : DragDropEffects.None;
            e.Handled = true;
        }

        private void Cell_Drop(object sender, DragEventArgs e)
        {
            if (sender is Border border)
                border.Background = Brushes.Transparent;

            if (!e.Data.GetDataPresent("LessonCardTag")) return;

            LessonCardTag tag = (LessonCardTag)e.Data.GetData("LessonCardTag");
            Border cell = sender as Border;
            if (cell == null || cell.Tag == null) return;

            Tuple<int, int> idx = cell.Tag as Tuple<int, int>;
            if (idx == null) return;

            int slotIndex = idx.Item1;
            int dayIndex = idx.Item2;

            DateTime newDate = weekStartDate.AddDays(dayIndex);
            if (!TryParseSlot(timeSlots[slotIndex], out TimeSpan newStart, out TimeSpan newEnd)) return;

            if (newDate.Date == tag.LessonDate.Date && newStart == tag.StartTime && newEnd == tag.EndTime)
                return;

            MoveLesson(tag, newDate, newStart, newEnd);
            e.Handled = true;
        }

        private void MoveLesson(LessonCardTag tag, DateTime newDate, TimeSpan newStart, TimeSpan newEnd)
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    List<int> groupIds = new List<int> { tag.GroupId };
                    using (NpgsqlCommand cmd = new NpgsqlCommand(
                        "SELECT group_id FROM schedule_additional_groups WHERE schedule_id=@id;", conn))
                    {
                        cmd.Parameters.AddWithValue("id", tag.Id);
                        using (NpgsqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                                groupIds.Add(Convert.ToInt32(reader["group_id"]));
                        }
                    }

                    const string conflictSql = @"
                        SELECT COUNT(*) FROM schedule s
                        WHERE s.lesson_date=@date AND s.status <> 'отменено' AND s.is_deleted = FALSE
                          AND s.id <> @id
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

                    using (NpgsqlCommand conflict = new NpgsqlCommand(conflictSql, conn))
                    {
                        conflict.Parameters.AddWithValue("date", newDate);
                        conflict.Parameters.AddWithValue("start_time", newStart);
                        conflict.Parameters.AddWithValue("end_time", newEnd);
                        conflict.Parameters.AddWithValue("teacher_id", tag.TeacherId);
                        conflict.Parameters.AddWithValue("classroom_id", tag.ClassroomId);
                        conflict.Parameters.AddWithValue("group_ids", groupIds.ToArray());
                        conflict.Parameters.AddWithValue("id", tag.Id);

                        if (Convert.ToInt32(conflict.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show(
                                "Нельзя переместить пару: конфликт по времени (преподаватель, группа или аудитория заняты).",
                                "Конфликт расписания",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                            return;
                        }
                    }

                    decimal hours = Math.Round(
                        Convert.ToDecimal((newEnd - newStart).TotalMinutes) / 45m,
                        1,
                        MidpointRounding.AwayFromZero);

                    int dayOfWeek = newDate.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)newDate.DayOfWeek;
                    int weekNumber = CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(
                        newDate,
                        CalendarWeekRule.FirstFourDayWeek,
                        DayOfWeek.Monday);

                    using (NpgsqlCommand upd = new NpgsqlCommand(@"
                        UPDATE schedule
                        SET lesson_date=@date,
                            day_of_week=@dow,
                            start_time=@start,
                            end_time=@end,
                            hours_count=@hours,
                            week_number=@week
                        WHERE id=@id;", conn))
                    {
                        upd.Parameters.AddWithValue("date", newDate);
                        upd.Parameters.AddWithValue("dow", dayOfWeek);
                        upd.Parameters.AddWithValue("start", newStart);
                        upd.Parameters.AddWithValue("end", newEnd);
                        upd.Parameters.AddWithValue("hours", hours);
                        upd.Parameters.AddWithValue("week", weekNumber);
                        upd.Parameters.AddWithValue("id", tag.Id);
                        upd.ExecuteNonQuery();
                    }
                }

                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка перемещения: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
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
                        WHERE sub.assessment_type IN ('Зачёт', 'Дифференцированный зачёт', 'Курсовая работа', 'Экзамен')
                          AND s.is_deleted = FALSE
                        ORDER BY s.lesson_date;";

                    NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    AssessmentsDataGrid.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке зачётов: " + ex.Message);
            }
        }

        private void btnRowEdit_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn != null && btn.Tag != null)
            {
                int scheduleId = Convert.ToInt32(btn.Tag);
                LessonEditWindow w = new LessonEditWindow(scheduleId);
                w.Owner = this;
                if (w.ShowDialog() == true) LoadData();
            }
        }

        private void btnRowDone_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn != null && btn.Tag != null)
                ChangeStatus(Convert.ToInt32(btn.Tag), "проведено");
        }

        private void btnRowCancel_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn != null && btn.Tag != null)
                ChangeStatus(Convert.ToInt32(btn.Tag), "отменено");
        }

        private void btnRowDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!Session.IsManager)
            {
                MessageBox.Show("Удаление пар доступно только менеджеру.", "Доступ запрещён",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Button btn = sender as Button;
            if (btn != null && btn.Tag != null)
                DeleteLesson(Convert.ToInt32(btn.Tag));
        }

        private void DeleteLesson(int scheduleId)
        {
            if (!Session.IsManager)
            {
                MessageBox.Show("Удаление пар доступно только менеджеру.", "Доступ запрещён",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show(
                    "Удалить выбранную пару из расписания? Запись попадёт в корзину, администратор сможет её восстановить.",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (NpgsqlCommand cmd = new NpgsqlCommand(
                        "UPDATE schedule SET is_deleted = TRUE WHERE id = @id;", conn))
                    {
                        cmd.Parameters.AddWithValue("id", scheduleId);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при удалении пары: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ChangeStatus(int id, string newStatus)
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (NpgsqlCommand cmd = new NpgsqlCommand(
                        "UPDATE schedule SET status = @status WHERE id = @id AND is_deleted = FALSE", conn))
                    {
                        cmd.Parameters.AddWithValue("status", newStatus);
                        cmd.Parameters.AddWithValue("id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void btnLoadWorkload_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            t.full_name AS ""Преподаватель"",
                            COALESCE(SUM(s.hours_count), 0) AS ""Всего_часов""
                        FROM teachers t
                        LEFT JOIN schedule s ON t.id = s.teacher_id AND s.is_deleted = FALSE
                        WHERE t.is_deleted = FALSE
                        GROUP BY t.id, t.full_name
                        ORDER BY ""Всего_часов"" DESC;";

                    NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    WorkloadDataGrid.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void btnOpenTeachers_Click(object sender, RoutedEventArgs e)
        {
            try { new TeachersListWindow().ShowDialog(); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void btnOpenGroups_Click(object sender, RoutedEventArgs e)
        {
            try { new GroupsWindow().ShowDialog(); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void btnClassrooms_Click(object sender, RoutedEventArgs e)
        {
            try { new ClassroomsWindow().ShowDialog(); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void btnSubjects_Click(object sender, RoutedEventArgs e)
        {
            try { new SubjectsWindow().ShowDialog(); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void btnHolidays_Click(object sender, RoutedEventArgs e)
        {
            try { new HolidaysWindow().ShowDialog(); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void btnGroupLoad_Click(object sender, RoutedEventArgs e)
        {
            try { new GroupSubjectLoadWindow().ShowDialog(); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void btnAddLesson_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                new LessonEditWindow().ShowDialog();
                LoadData();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void btnAddTeacher_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                new TeacherEditWindow(0).ShowDialog();
                LoadFilters();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void btnMarkAll_Click(object sender, RoutedEventArgs e) => ChangeAllStatus("проведено");
        private void btnCancelAll_Click(object sender, RoutedEventArgs e) => ChangeAllStatus("отменено");

        private void ChangeAllStatus(string newStatus)
        {
            if (MessageBox.Show(
                    "Вы уверены, что хотите изменить статус у ВСЕХ пар?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                    {
                        conn.Open();
                        using (NpgsqlCommand cmd = new NpgsqlCommand(
                            "UPDATE schedule SET status = @status WHERE is_deleted = FALSE", conn))
                        {
                            cmd.Parameters.AddWithValue("status", newStatus);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    LoadData();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка: " + ex.Message);
                }
            }
        }
    }
}