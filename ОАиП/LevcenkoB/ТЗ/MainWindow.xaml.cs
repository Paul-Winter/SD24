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

        public MainWindow()
        {
            InitializeComponent();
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
                DrawWeekGrid(); // Перерисовываем сетку при переключении
            }
        }

        private void LoadData()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = @"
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

            // Очищаем старые данные, оставляя только заголовки (первые 7 элементов)
            while (WeekGrid.Children.Count > 7)
                WeekGrid.Children.RemoveAt(7);

            // Настраиваем строки для пар (например, 5 пар в день)
            WeekGrid.RowDefinitions.Clear();
            WeekGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) }); // Заголовки

            string[] times = { "08:30 - 10:00", "10:10 - 11:40", "12:10 - 13:40", "14:00 - 15:30", "15:40 - 17:10" };
            for (int i = 0; i < times.Length; i++)
                WeekGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(100) });

            // Рисуем колонку времени
            for (int i = 0; i < times.Length; i++)
            {
                Border b = new Border { BorderBrush = (Brush)new BrushConverter().ConvertFrom("#E5E7EB"), BorderThickness = new Thickness(0, 0, 1, 1), Background = (Brush)new BrushConverter().ConvertFrom("#F9FAFB") };
                TextBlock tb = new TextBlock { Text = times[i], HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = 12, Foreground = (Brush)new BrushConverter().ConvertFrom("#6B7280") };
                b.Child = tb;
                Grid.SetRow(b, i + 1); Grid.SetColumn(b, 0);
                WeekGrid.Children.Add(b);
            }

            // Сетка пустых ячеек
            for (int r = 1; r <= times.Length; r++)
            {
                for (int c = 1; c <= 6; c++)
                {
                    Border b = new Border { BorderBrush = (Brush)new BrushConverter().ConvertFrom("#E5E7EB"), BorderThickness = new Thickness(0, 0, 1, 1) };
                    Grid.SetRow(b, r); Grid.SetColumn(b, c);
                    WeekGrid.Children.Add(b);
                }
            }

            // Расставляем пары
            DataView view = (DataView)ScheduleDataGrid.ItemsSource;
            Random rnd = new Random(); // Для цветов (можно заменить на статичный словарь)

            foreach (DataRowView row in view)
            {
                int dayOfWeek = Convert.ToInt32(row["DayOfWeek"]); // 1=Пн, 2=Вт...
                if (dayOfWeek > 6) continue; // Вс пропускаем

                TimeSpan startTime = ((TimeSpan)row["StartTime"]);
                int rowIdx = -1;
                if (startTime.Hours < 10) rowIdx = 1;
                else if (startTime.Hours < 12) rowIdx = 2;
                else if (startTime.Hours < 14) rowIdx = 3;
                else if (startTime.Hours < 16) rowIdx = 4;
                else rowIdx = 5;

                Border card = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Margin = new Thickness(2),
                    Padding = new Thickness(5),
                    Background = new SolidColorBrush(Color.FromRgb(224, 231, 255)), // Светло-синий фон
                    BorderBrush = new SolidColorBrush(Color.FromRgb(79, 70, 229)), // Темно-синяя рамка
                    BorderThickness = new Thickness(2, 0, 0, 0)
                };

                StackPanel sp = new StackPanel();
                sp.Children.Add(new TextBlock { Text = row["Предмет"].ToString(), FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(67, 56, 202)), TextWrapping = TextWrapping.Wrap, FontSize = 11 });
                sp.Children.Add(new TextBlock { Text = row["Группа"].ToString(), Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128)), FontSize = 10, Margin = new Thickness(0, 2, 0, 0) });
                sp.Children.Add(new TextBlock { Text = "ауд. " + row["Аудитория"].ToString(), Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128)), FontSize = 10 });

                card.Child = sp;

                Grid.SetRow(card, rowIdx);
                Grid.SetColumn(card, dayOfWeek); 
                WeekGrid.Children.Add(card);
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

        // --- МЕТОДЫ КНОПОК (ОСТАВЛЯЕМ БЕЗ ИЗМЕНЕНИЙ) ---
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
        private void btnAddLesson_Click(object sender, RoutedEventArgs e) { try { new LessonEditWindow().ShowDialog(); } catch (Exception ex) { MessageBox.Show(ex.Message); } }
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