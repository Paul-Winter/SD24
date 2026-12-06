using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Npgsql;

namespace TeachersAssistant
{
    
    public partial class Na_wpf : Window
    {
        private string connectionString = "Host=localhost;Port=5432;Database=teacher_ass;Username=postgres;Password=0000";
        List<GroupItem> groupsList = new List<GroupItem>();
        bool isUpdating = false;
        public Na_wpf()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadGroupsFromDB();
            ListFill();
            CbAllGroups.IsChecked = true;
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
                string query = "SELECT * FROM students";
                if (CbAllGroups.IsChecked == false && selectedGroups.Count > 0)
                {
                    string inClause = string.Join(",", selectedGroups.Select(g => $"'{g}'"));
                    query += $" WHERE students_group IN ({inClause})";
                }
                query += " ORDER BY non_attestation_count DESC";

                using (var cmd = new NpgsqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        studentsList.Add(new Students
                        {
                            Id = reader.GetInt32(0), // <--- ДОБАВИЛИ ЧТЕНИЕ ID
                            FullName = reader.GetString(2),
                            StudentsGroup = reader.GetString(1),
                            NonAttestationCount = reader.GetInt32(4)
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
                            IsChecked = false // По умолчанию не выбраны
                        });
                    }
                }
            }
            GroupsItemsControl.ItemsSource = groupsList;
        }
        private void BtnDetails_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is Students student)
            {
                // Передаем ID, ФИО и тип "NA"
                StudentDetails_wpf detailsWindow = new StudentDetails_wpf(student.Id, student.FullName, "NA");
                detailsWindow.ShowDialog();
            }
        }
        private void ExpiredHW_ButtonClick(object sender, RoutedEventArgs e)
        {
            ExpiredHW_wpf expiredHW_wpf = new ExpiredHW_wpf();
            expiredHW_wpf.Show();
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

        //Галочки по группам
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
        //
    }
}
