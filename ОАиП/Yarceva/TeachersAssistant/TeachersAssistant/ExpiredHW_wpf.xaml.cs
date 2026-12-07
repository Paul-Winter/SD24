using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Npgsql;

namespace TeachersAssistant
{
    public partial class ExpiredHW_wpf : Window
    {
        private string connectionString = "Host=localhost;Port=5432;Database=teacher_ass;Username=postgres;Password=0000";
        List<GroupItem> groupsList = new List<GroupItem>();
        bool isUpdating = false;

        public ExpiredHW_wpf()
        {
            InitializeComponent();
        }
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            CheckAndCreateDatabase();
            LoadGroupsFromDB();
            ListFill();
            CbAllGroups.IsChecked = true;
        }
        public void CheckAndCreateDatabase()
        {

            string adminConnectionString = "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=0000";
            string targetDbName = "teacher_ass";

            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(adminConnectionString))
                {
                    conn.Open();
                    bool dbExists = false;
                    using (var cmd = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @dbname", conn))
                    {
                        cmd.Parameters.AddWithValue("dbname", targetDbName);
                        dbExists = cmd.ExecuteScalar() != null;
                    }

                    if (!dbExists)
                    {
                        using (var cmd = new NpgsqlCommand($"CREATE DATABASE {targetDbName}", conn))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        string targetConnectionString = $"Host=localhost;Port=5432;Database={targetDbName};Username=postgres;Password=0000";
                        using (NpgsqlConnection targetConn = new NpgsqlConnection(targetConnectionString))
                        {
                            targetConn.Open();

                            string createTablesSql = @"
                        CREATE TABLE students (
                            id                      INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                            students_group          VARCHAR(50)  NOT NULL,
                            full_name               VARCHAR(255) NOT NULL,
                            overdue_hw_count        INT NOT NULL DEFAULT 0,
                            non_attestation_count   INT NOT NULL DEFAULT 0,
                            lateness_count          INT NOT NULL DEFAULT 0
                        );
                        CREATE TABLE overdue_hw (
                            id            INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                            student_id    INT          NOT NULL REFERENCES students(id) ON DELETE CASCADE,
                            subject       VARCHAR(100) NOT NULL,
                            overdue_date  DATE         NOT NULL,
                            mark          INT          NOT NULL DEFAULT 1,
                            retake        BOOLEAN      NOT NULL DEFAULT TRUE
                        );
                        CREATE TABLE lateness (
                            id             INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                            student_id     INT          NOT NULL REFERENCES students(id),
                            subject        VARCHAR(100) NOT NULL,
                            lateness_date  DATE         NOT NULL
                        );
                        CREATE TABLE non_attestation (
                            id             INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                            student_id     INT          NOT NULL REFERENCES students(id),
                            subject        VARCHAR(100) NOT NULL,
                            na_date        DATE         NOT NULL,
                            retake_count   INT          NOT NULL CHECK (retake_count BETWEEN 0 AND 3)
                        );
                        CREATE TABLE hw_marks (
                            id          INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                            student_id  INT          NOT NULL REFERENCES students(id),
                            subject     VARCHAR(100) NOT NULL,
                            mark_date   DATE         NOT NULL,
                            mark        INT          NOT NULL CHECK (mark BETWEEN 1 AND 12),
                            overdue     BOOLEAN      NOT NULL DEFAULT FALSE
                        );
                        CREATE TABLE cw_marks (
                            id          INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                            student_id  INT          NOT NULL REFERENCES students(id),
                            subject     VARCHAR(100) NOT NULL,
                            mark_date   DATE         NOT NULL,
                            mark        INT          NOT NULL CHECK (mark BETWEEN 1 AND 12)
                        );";

                            using (var cmd = new NpgsqlCommand(createTablesSql, targetConn))
                            {
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при проверке/создании БД: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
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

                string query = "SELECT id, students_group, full_name, overdue_hw_count FROM students";

                if (CbAllGroups.IsChecked == false && selectedGroups.Count > 0)
                {
                    string inClause = string.Join(",", selectedGroups.Select(g => $"'{g}'"));
                    query += $" WHERE students_group IN ({inClause})";
                }

                query += " ORDER BY overdue_hw_count DESC";

                using (var cmd = new NpgsqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        studentsList.Add(new Students
                        {
                            Id = reader.GetInt32(0),               
                            StudentsGroup = reader.GetString(1),   
                            FullName = reader.GetString(2),        
                            OverdueHWCount = reader.GetInt32(3)    
                        });
                    }
                }
            }
            StudentsDataGrid.ItemsSource = studentsList;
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
                            IsChecked = true 
                        });
                    }
                }
            }
            GroupsItemsControl.ItemsSource = groupsList;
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
                StudentDetails_wpf detailsWindow = new StudentDetails_wpf(student.Id, student.FullName, "Overdue");
                detailsWindow.ShowDialog();
            }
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
        private void AverageGrades_ButtonClick(object sender, RoutedEventArgs e)
        {
            AverageGrades_wpf averageGrades_wpf = new AverageGrades_wpf();
            averageGrades_wpf.Show();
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
