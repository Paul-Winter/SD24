using System;
using System.Data;
using System.Windows;
using Npgsql;

namespace TeacherScheduleApp
{
    public partial class GroupsWindow : Window
    {
        private readonly string connectionString = "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";

        public GroupsWindow()
        {
            InitializeComponent();
            LoadGroups();
        }

        private void LoadGroups()
        {
            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(
                    "SELECT name AS \"Группа\", student_count AS \"Студентов\", course AS \"Курс\" FROM groups WHERE is_deleted = FALSE ORDER BY name", conn);
                DataTable dt = new DataTable();
                adapter.Fill(dt);
                GroupsGrid.ItemsSource = dt.DefaultView;
            }
        }

        private void btnCalcLoad_Click(object sender, RoutedEventArgs e)
        {
            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    WITH lesson_groups AS (
                        SELECT id AS schedule_id, group_id FROM schedule WHERE is_deleted = FALSE
                        UNION ALL
                        SELECT sag.schedule_id, sag.group_id
                        FROM schedule_additional_groups sag
                        JOIN schedule s ON s.id = sag.schedule_id
                        WHERE s.is_deleted = FALSE
                    )
                    SELECT
                        g.name AS ""Группа"",
                        sub.name AS ""Дисциплина"",
                        s.lesson_type AS ""Тип пары"",
                        SUM(s.hours_count) AS ""Всего академических часов за семестр"",
                        ROUND(SUM(s.hours_count) / 18, 1) AS ""Академических часов в неделю""
                    FROM lesson_groups lg
                    JOIN schedule s ON s.id = lg.schedule_id
                    JOIN groups g ON g.id = lg.group_id
                    JOIN subjects sub ON sub.id = s.subject_id
                    WHERE s.status <> 'отменено' AND g.is_deleted = FALSE
                    GROUP BY g.name, sub.name, s.lesson_type
                    ORDER BY g.name, sub.name";
                NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, conn);
                DataTable dt = new DataTable();
                adapter.Fill(dt);
                LoadGrid.ItemsSource = dt.DefaultView;
            }
        }

        private void btnCompare_Click(object sender, RoutedEventArgs e)
        {
            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    WITH lesson_groups AS (
                        SELECT id AS schedule_id, group_id FROM schedule WHERE is_deleted = FALSE
                        UNION ALL
                        SELECT sag.schedule_id, sag.group_id
                        FROM schedule_additional_groups sag
                        JOIN schedule s ON s.id = sag.schedule_id
                        WHERE s.is_deleted = FALSE
                    )
                    SELECT
                        g.name AS ""Группа"",
                        g.student_count AS ""Студентов"",
                        COALESCE(SUM(s.hours_count), 0) AS ""Академических часов за семестр"",
                        ROUND(COALESCE(SUM(s.hours_count), 0) / 18, 1) AS ""Академических часов в неделю"",
                        COUNT(CASE WHEN sub.assessment_type = 'Экзамен' THEN 1 END) AS ""Экзаменов"",
                        COUNT(CASE WHEN sub.assessment_type = 'Зачёт' THEN 1 END) AS ""Зачётов"",
                        CASE
                            WHEN ROUND(COALESCE(SUM(s.hours_count), 0) / 18, 1) > 30 THEN 'ПРЕВЫШЕНИЕ!'
                            ELSE 'Норма'
                        END AS ""Контроль нагрузки""
                    FROM groups g
                    LEFT JOIN lesson_groups lg ON g.id = lg.group_id
                    LEFT JOIN schedule s ON s.id = lg.schedule_id AND s.status <> 'отменено' AND s.is_deleted = FALSE
                    LEFT JOIN subjects sub ON sub.id = s.subject_id
                    WHERE g.is_deleted = FALSE
                    GROUP BY g.id, g.name, g.student_count
                    ORDER BY g.name";
                NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(sql, conn);
                DataTable dt = new DataTable();
                adapter.Fill(dt);
                CompareGrid.ItemsSource = dt.DefaultView;
            }
        }
    }
}