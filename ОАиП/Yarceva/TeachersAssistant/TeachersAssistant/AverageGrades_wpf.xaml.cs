using Npgsql;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace TeachersAssistant
{
    public partial class AverageGrades_wpf : Window
    {
        private string connectionString = "Host=localhost;Port=5432;Database=teacher_ass;Username=postgres;Password=0000";
        List<GroupItem> groupsList = new List<GroupItem>();

        // ВОТ ОНА, ПЕРЕМЕННАЯ, КОТОРОЙ НЕ ХВАТАЛО
        bool isUpdating = false;

        public AverageGrades_wpf()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadGroupsFromDB();
            CbAllGroups.IsChecked = true; // Ставим главную галочку
            ListFill();
        }

        private void LoadGroupsFromDB()
        {
            groupsList.Clear();
            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT DISTINCT students_group FROM students ORDER BY students_group;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        groupsList.Add(new GroupItem
                        {
                            GroupName = reader.GetString(0),
                            IsChecked = true // По умолчанию все включены
                        });
                    }
                }
            }
            GroupsItemsControl.ItemsSource = groupsList;
        }

        public void ListFill()
        {
            if (StudentsDataGrid == null) return;

            List<Students> studentsList = new List<Students>();
            List<string> selectedGroups = groupsList.Where(g => g.IsChecked).Select(g => g.GroupName).ToList();

            if (selectedGroups.Count == 0 && CbAllGroups.IsChecked == false)
            {
                StudentsDataGrid.ItemsSource = null;
                return;
            }

            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                // ОБРАТИ ВНИМАНИЕ: добавили s.id в самый верх
                string query = @"
            SELECT 
                s.id, 
                s.full_name, 
                s.students_group, 
                COALESCE(ROUND(hw.avg_hw, 1), 0) AS avg_hw,
                COALESCE(ROUND(cw.avg_cw, 1), 0) AS avg_cw
            FROM students s
            LEFT JOIN (
                SELECT student_id, AVG(mark) as avg_hw 
                FROM hw_marks 
                GROUP BY student_id
            ) hw ON s.id = hw.student_id
            LEFT JOIN (
                SELECT student_id, AVG(mark) as avg_cw 
                FROM cw_marks 
                GROUP BY student_id
            ) cw ON s.id = cw.student_id
            WHERE 1=1";

                if (CbAllGroups.IsChecked == false && selectedGroups.Count > 0)
                {
                    string inClause = string.Join(",", selectedGroups.Select(g => $"'{g}'"));
                    query += $" AND s.students_group IN ({inClause})";
                }

                query += " ORDER BY avg_hw DESC";

                using (var cmd = new NpgsqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        // Проверь эти индексы! Если база выдает ошибку, значит колонки в базе идут не по порядку.
                        studentsList.Add(new Students
                        {
                            Id = reader.GetInt32(0),
                            FullName = reader.GetString(1),
                            StudentsGroup = reader.GetString(2),
                            AverageHWMarks = reader.GetDouble(3),
                            AverageCWMarks = reader.GetDouble(4)
                        });
                    }
                }
            }
            StudentsDataGrid.ItemsSource = studentsList;
        }

        private void CbAllGroups_Checked(object sender, RoutedEventArgs e)
        {
            if (isUpdating) return;
            isUpdating = true;

            if (groupsList != null)
            {
                foreach (var group in groupsList)
                {
                    group.IsChecked = true;
                }
            }
            isUpdating = false;
            ListFill();
        }

        private void CbAllGroups_Unchecked(object sender, RoutedEventArgs e)
        {
            if (isUpdating) return;
            isUpdating = true;

            if (groupsList != null)
            {
                foreach (var group in groupsList)
                {
                    group.IsChecked = false;
                }
            }
            isUpdating = false;
            ListFill();
        }

        private void GroupCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (isUpdating) return;

            if (CbAllGroups != null && CbAllGroups.IsChecked == true)
            {
                isUpdating = true;
                CbAllGroups.IsChecked = false;
                isUpdating = false;
            }
            ListFill();
        }

        private void BtnDetails_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is Students student)
            {
                // Передаем тип "Marks" (Оценки)
                StudentDetails_wpf detailsWindow = new StudentDetails_wpf(student.Id, student.FullName, "Marks");
                detailsWindow.ShowDialog();
            }
        }

        // Переключение по меню
        private void ExpiredHW_ButtonClick(object sender, RoutedEventArgs e)
        {
            ExpiredHW_wpf expiredHW_wpf = new ExpiredHW_wpf();
            expiredHW_wpf.Show();
            this.Close();
        }
        private void Na_ButtonClick(object sender, RoutedEventArgs e)
        {
            Na_wpf na_wpf = new Na_wpf();
            na_wpf.Show();
            this.Close();
        }
        private void StatisticsOnLateness_ButtonClick(object sender, RoutedEventArgs e)
        {
            StatisticsOnLateness_wpf statisticsOnLateness_wpf = new StatisticsOnLateness_wpf();
            statisticsOnLateness_wpf.Show();
            this.Close();
        }
        private void AddStudentsInfo_ButtonClick(object sender, RoutedEventArgs e)
        {
            AddStudentsInfo_wpf addStudentsInfo_wpf = new AddStudentsInfo_wpf();
            addStudentsInfo_wpf.Show();
            this.Close();
        }

    }
}