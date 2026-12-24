using System;
using System.Globalization;
using Npgsql;

namespace TeacherScheduleApp
{
    public static class DbInitializer
    {
        private const string AdminConn =
            "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=0000;";
        private const string AppConn =
            "Host=localhost;Port=5432;Database=schedule_db;Username=postgres;Password=0000;";

        public static void Initialize()
        {
            EnsureDatabase();
            using (var conn = new NpgsqlConnection(AppConn))
            {
                conn.Open();
                CreateSchema(conn);
                SeedData(conn);
            }
        }

        private static void EnsureDatabase()
        {
            using (var conn = new NpgsqlConnection(AdminConn))
            {
                conn.Open();
                using (var check = new NpgsqlCommand(
                    "SELECT 1 FROM pg_database WHERE datname = 'schedule_db'", conn))
                {
                    if (check.ExecuteScalar() == null)
                    {
                        using (var create = new NpgsqlCommand(
                            "CREATE DATABASE schedule_db WITH ENCODING 'UTF8' TEMPLATE template0", conn))
                        {
                            create.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        private static void CreateSchema(NpgsqlConnection conn)
        {
            const string ddl = @"
CREATE TABLE IF NOT EXISTS app_meta (
    key VARCHAR(50) PRIMARY KEY,
    value VARCHAR(200)
);

CREATE TABLE IF NOT EXISTS managers (
    id SERIAL PRIMARY KEY,
    full_name VARCHAR(100) NOT NULL,
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS groups (
    id SERIAL PRIMARY KEY,
    name VARCHAR(20) NOT NULL UNIQUE,
    student_count INT NOT NULL CHECK (student_count > 0),
    course INT NOT NULL CHECK (course BETWEEN 1 AND 6),
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS teachers (
    id SERIAL PRIMARY KEY,
    full_name VARCHAR(100) NOT NULL,
    email VARCHAR(100),
    birth_year INT,
    experience_years INT CHECK (experience_years IS NULL OR experience_years >= 0),
    specialization TEXT,
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS subjects (
    id SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL UNIQUE,
    assessment_type VARCHAR(50) NOT NULL DEFAULT 'Нет',
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS classrooms (
    id SERIAL PRIMARY KEY,
    number VARCHAR(30) NOT NULL UNIQUE,
    capacity INTEGER CHECK (capacity IS NULL OR capacity > 0),
    room_type VARCHAR(50) NOT NULL DEFAULT 'Обычная',
    equipment TEXT,
    notes TEXT,
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS holidays (
    id SERIAL PRIMARY KEY,
    holiday_date DATE NOT NULL UNIQUE,
    title VARCHAR(150) NOT NULL,
    day_type VARCHAR(20) NOT NULL DEFAULT 'Праздник'
        CHECK (day_type IN ('Праздник', 'Выходной', 'Рабочий день')),
    notes TEXT,
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS schedule (
    id SERIAL PRIMARY KEY,
    teacher_id INT NOT NULL REFERENCES teachers(id) ON DELETE CASCADE,
    subject_id INT NOT NULL REFERENCES subjects(id) ON DELETE CASCADE,
    group_id INT NOT NULL REFERENCES groups(id) ON DELETE CASCADE,
    auditorium_number VARCHAR(20),
    classroom_id INT REFERENCES classrooms(id) ON DELETE SET NULL,
    day_of_week INT NOT NULL CHECK (day_of_week BETWEEN 1 AND 7),
    lesson_date DATE,
    start_time TIME NOT NULL,
    end_time TIME NOT NULL,
    status VARCHAR(20) NOT NULL DEFAULT 'ожидается'
        CHECK (status IN ('проведено', 'отменено', 'ожидается')),
    is_teacher_present BOOLEAN NOT NULL DEFAULT FALSE,
    hours_count NUMERIC(6,1) NOT NULL DEFAULT 0 CHECK (hours_count >= 0),
    lesson_type VARCHAR(20) NOT NULL DEFAULT 'Лекция',
    week_number INT NOT NULL DEFAULT 1 CHECK (week_number > 0),
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    CHECK (end_time > start_time)
);

CREATE TABLE IF NOT EXISTS schedule_additional_groups (
    schedule_id INTEGER NOT NULL REFERENCES schedule(id) ON DELETE CASCADE,
    group_id INTEGER NOT NULL REFERENCES groups(id) ON DELETE RESTRICT,
    PRIMARY KEY (schedule_id, group_id)
);

CREATE TABLE IF NOT EXISTS group_subject_load (
    id SERIAL PRIMARY KEY,
    group_id INTEGER NOT NULL REFERENCES groups(id) ON DELETE CASCADE,
    subject_id INTEGER NOT NULL REFERENCES subjects(id) ON DELETE RESTRICT,
    academic_year VARCHAR(9) NOT NULL,
    semester SMALLINT NOT NULL CHECK (semester IN (1, 2)),
    planned_hours NUMERIC(6,1) NOT NULL DEFAULT 0 CHECK (planned_hours >= 0),
    independent_work_hours NUMERIC(6,1) NOT NULL DEFAULT 0 CHECK (independent_work_hours >= 0),
    notes TEXT,
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    CONSTRAINT uq_group_subject_period UNIQUE (group_id, subject_id, academic_year, semester),
    CONSTRAINT chk_academic_year_format CHECK (academic_year ~ '^[0-9]{4}-[0-9]{4}$')
);

CREATE TABLE IF NOT EXISTS grades (
    id SERIAL PRIMARY KEY,
    schedule_id INT NOT NULL REFERENCES schedule(id) ON DELETE CASCADE,
    student_name VARCHAR(100) NOT NULL,
    grade_value INT CHECK (grade_value BETWEEN 2 AND 5),
    grade_date DATE DEFAULT CURRENT_DATE
);
";
            using (var cmd = new NpgsqlCommand(ddl, conn))
                cmd.ExecuteNonQuery();

            foreach (string table in new[] { "managers", "groups", "teachers", "subjects", "classrooms", "holidays", "schedule", "group_subject_load" })
            {
                using (var alter = new NpgsqlCommand(
                    $"ALTER TABLE {table} ADD COLUMN IF NOT EXISTS is_deleted BOOLEAN NOT NULL DEFAULT FALSE;", conn))
                {
                    alter.ExecuteNonQuery();
                }
            }

            using (var alterSub = new NpgsqlCommand(@"
ALTER TABLE subjects ALTER COLUMN assessment_type TYPE VARCHAR(50);
ALTER TABLE subjects DROP CONSTRAINT IF EXISTS subjects_assessment_type_check;
ALTER TABLE subjects ADD CONSTRAINT subjects_assessment_type_check
    CHECK (assessment_type IN ('Нет', 'Зачёт', 'Дифференцированный зачёт', 'Курсовая работа', 'Экзамен'));", conn))
            {
                alterSub.ExecuteNonQuery();
            }

            using (var fixCap = new NpgsqlCommand(
                "UPDATE classrooms SET capacity = 30 WHERE capacity IS NULL OR capacity <= 0;", conn))
            {
                fixCap.ExecuteNonQuery();
            }
        }

        private static void SeedData(NpgsqlConnection conn)
        {
            if (IsEmpty(conn, "managers"))
            {
                using (var cmd = new NpgsqlCommand(
                    "INSERT INTO managers (full_name) VALUES ('Менеджер по умолчанию');", conn))
                    cmd.ExecuteNonQuery();
            }

            if (IsEmpty(conn, "groups"))
            {
                using (var cmd = new NpgsqlCommand(@"
INSERT INTO groups (id, name, student_count, course) VALUES
(1,'ГД/1',17,1),(2,'ГД/2',15,2),(3,'ГД/3',15,3),(4,'ГД/4',14,4),
(5,'РПО/1',18,1),(6,'РПО/2',17,2),(7,'РПО/3',15,3),(8,'РПО/4',14,4);
SELECT setval(pg_get_serial_sequence('groups','id'), (SELECT MAX(id) FROM groups));", conn))
                    cmd.ExecuteNonQuery();
            }

            if (IsEmpty(conn, "teachers"))
            {
                using (var cmd = new NpgsqlCommand(@"
INSERT INTO teachers (id, full_name, email, birth_year, experience_years, specialization) VALUES
(1,'Кузнецов Артемий Валерьевич','a.kuznetsov@tech-univ.ru',1985,12,'Разработка ПО, Базы данных, C++, Алгоритмы, Искусственный интеллект'),
(2,'Волкова Мирослава Дмитриевна','m.volkova@institute.edu',1990,8,'Лингвистика, Иностранные языки'),
(3,'Лебедев Ростислав Игоревич','r.lebedev@prof-edu.ru',1982,15,'Программирование, Математика, Дискретная математика'),
(4,'Соколова Евангелина Андреевна','e.sokolova@univer.net',1988,10,'Высшая математика, Физика'),
(5,'Морозов Даниил Максимович','d.morozov@college.ru',1979,20,'Общая физика, Механика, Термодинамика, Оптика'),
(6,'Степанов Илья Олегович','i.stepanov@tech-univ.ru',1995,5,'C++, ООП'),
(7,'Никитина Алиса Павловна','a.nikitina@institute.edu',1992,7,'Информационные технологии, ОИТ, Сетевые технологии, Базы данных'),
(8,'Орлов Максим Сергеевич','m.orlov@prof-edu.ru',1987,11,'Органическая химия, Лабораторный анализ, Неорганическая химия'),
(9,'Федорова Виктория Андреевна','v.fedorova@univer.net',1993,6,'Биология, Экология, Анатомия, Ботаника, Зоология'),
(10,'Белов Артем Дмитриевич','a.belov@college.ru',1980,18,'Физическая культура, Спортивные игры');
SELECT setval(pg_get_serial_sequence('teachers','id'), (SELECT MAX(id) FROM teachers));", conn))
                    cmd.ExecuteNonQuery();
            }

            if (IsEmpty(conn, "subjects"))
            {
                using (var cmd = new NpgsqlCommand(@"
INSERT INTO subjects (id, name, assessment_type) VALUES
(1,'Английский язык','Зачёт'),
(2,'Основы информационных технологий (ОИТ)','Нет'),
(3,'Основы программирования','Экзамен'),
(4,'Математика','Экзамен'),
(5,'Физика','Экзамен'),
(6,'Основы языка С++','Дифференцированный зачёт'),
(7,'Введение в специальность','Нет'),
(8,'Химия','Нет'),
(9,'Биология','Зачёт'),
(10,'Физра','Зачёт');
SELECT setval(pg_get_serial_sequence('subjects','id'), (SELECT MAX(id) FROM subjects));", conn))
                    cmd.ExecuteNonQuery();
            }

            if (IsEmpty(conn, "classrooms"))
            {
                using (var cmd = new NpgsqlCommand(@"
INSERT INTO classrooms (id, number, capacity, room_type) VALUES
(1,'101',30,'Обычная'),(2,'102',30,'Обычная'),(3,'103',30,'Обычная'),
(4,'202',30,'Обычная'),(5,'203',30,'Обычная'),(6,'Хим-1',25,'Лаборатория'),
(7,'Био-2',25,'Лаборатория'),(8,'Спортзал',40,'Спортивная');
SELECT setval(pg_get_serial_sequence('classrooms','id'), (SELECT MAX(id) FROM classrooms));", conn))
                    cmd.ExecuteNonQuery();
            }

            SeedLoad(conn);
            SeedSchedule(conn);
        }

        private static void SeedLoad(NpgsqlConnection conn)
        {
            DateTime today = DateTime.Today;
            string currentYear = today.Month >= 9
                ? today.Year + "-" + (today.Year + 1)
                : (today.Year - 1) + "-" + today.Year;

            using (var cmd = new NpgsqlCommand(@"
INSERT INTO group_subject_load (group_id, subject_id, academic_year, semester, planned_hours, independent_work_hours)
SELECT g.id, s.id, @year, sem.semester, 120, 20
FROM groups g
CROSS JOIN subjects s
CROSS JOIN (VALUES (1), (2)) AS sem(semester)
WHERE g.is_deleted = FALSE AND s.is_deleted = FALSE
ON CONFLICT (group_id, subject_id, academic_year, semester) DO NOTHING;", conn))
            {
                cmd.Parameters.AddWithValue("year", currentYear);
                cmd.ExecuteNonQuery();
            }
        }

        private static void SeedSchedule(NpgsqlConnection conn)
        {
            string seedVersion = "3weeks_v2";
            string existingVersion = null;
            using (var checkVer = new NpgsqlCommand(
                "SELECT value FROM app_meta WHERE key = 'seed_version';", conn))
            {
                object val = checkVer.ExecuteScalar();
                if (val != null && val != DBNull.Value)
                    existingVersion = Convert.ToString(val);
            }

            if (existingVersion == seedVersion)
                return;

            DateTime today = DateTime.Today;
            int diff = (7 + ((int)today.DayOfWeek - (int)DayOfWeek.Monday)) % 7;
            DateTime monday = today.Date.AddDays(-diff);

            using (var del = new NpgsqlCommand("DELETE FROM schedule_additional_groups; DELETE FROM schedule;", conn))
                del.ExecuteNonQuery();

            // (неделя, день 0=Пн..4=Пт, слот 0..3, teacherId, subjectId, groupId, номер ауд., classroomId, тип, статус)
            var lessons = new (int week, int day, int slot, int teacher, int subject, int group, string roomNum, int roomId, string type, string status)[]
            {
                // ================= НЕДЕЛЯ 1 =================
                // Пн (3)
                (0, 0, 0, 6, 6, 5, "101", 1, "Лекция", "проведено"),
                (0, 0, 1, 7, 2, 1, "102", 2, "Практика", "ожидается"),
                (0, 0, 2, 8, 8, 2, "Хим-1", 6, "Лабораторная", "ожидается"),
                // Вт (2)
                (0, 1, 0, 2, 1, 6, "103", 3, "Практика", "ожидается"),
                (0, 1, 2, 9, 9, 3, "Био-2", 7, "Лекция", "ожидается"),
                // Ср (3)
                (0, 2, 0, 4, 4, 4, "203", 5, "Лекция", "ожидается"),
                (0, 2, 1, 3, 3, 7, "101", 1, "Практика", "ожидается"),
                (0, 2, 3, 10, 10, 8, "Спортзал", 8, "Практика", "ожидается"),
                // Чт (3)
                (0, 3, 0, 1, 6, 1, "101", 1, "Лекция", "ожидается"),
                (0, 3, 1, 5, 5, 2, "202", 4, "Лекция", "ожидается"),
                (0, 3, 2, 2, 1, 5, "102", 2, "Практика", "ожидается"),
                // Пт (3)
                (0, 4, 0, 7, 7, 3, "103", 3, "Лекция", "ожидается"),
                (0, 4, 1, 8, 8, 6, "Хим-1", 6, "Практика", "ожидается"),
                (0, 4, 2, 3, 3, 4, "101", 1, "Лекция", "ожидается"),

                // ================= НЕДЕЛЯ 2 =================
                // Пн (3)
                (1, 0, 0, 3, 3, 5, "103", 3, "Лекция", "ожидается"),
                (1, 0, 1, 5, 5, 1, "203", 5, "Практика", "ожидается"),
                (1, 0, 3, 2, 1, 8, "102", 2, "Практика", "ожидается"),
                // Вт (2)
                (1, 1, 0, 4, 4, 2, "101", 1, "Практика", "ожидается"),
                (1, 1, 2, 9, 9, 7, "Био-2", 7, "Лабораторная", "ожидается"),
                // Ср (3)
                (1, 2, 0, 8, 8, 3, "Хим-1", 6, "Практика", "ожидается"),
                (1, 2, 1, 6, 6, 6, "203", 5, "Лекция", "ожидается"),
                (1, 2, 2, 10, 10, 4, "Спортзал", 8, "Практика", "ожидается"),
                // Чт (3)
                (1, 3, 0, 1, 2, 5, "101", 1, "Практика", "ожидается"),
                (1, 3, 1, 7, 7, 2, "102", 2, "Лекция", "ожидается"),
                (1, 3, 3, 2, 1, 1, "103", 3, "Практика", "ожидается"),
                // Пт (3)
                (1, 4, 0, 5, 5, 7, "203", 5, "Лекция", "ожидается"),
                (1, 4, 1, 3, 6, 8, "101", 1, "Практика", "ожидается"),
                (1, 4, 2, 9, 9, 3, "Био-2", 7, "Практика", "ожидается"),

                // ================= НЕДЕЛЯ 3 =================
                // Пн (3)
                (2, 0, 0, 6, 3, 4, "103", 3, "Лекция", "ожидается"),
                (2, 0, 1, 4, 4, 5, "203", 5, "Практика", "ожидается"),
                (2, 0, 2, 10, 10, 2, "Спортзал", 8, "Практика", "ожидается"),
                // Вт (2)
                (2, 1, 0, 1, 6, 6, "101", 1, "Лекция", "ожидается"),
                (2, 1, 1, 8, 8, 1, "Хим-1", 6, "Лабораторная", "ожидается"),
                // Ср (3)
                (2, 2, 0, 2, 1, 3, "102", 2, "Практика", "ожидается"),
                (2, 2, 1, 9, 9, 8, "Био-2", 7, "Лекция", "ожидается"),
                (2, 2, 3, 7, 2, 7, "101", 1, "Практика", "ожидается"),
                // Чт (3)
                (2, 3, 0, 3, 3, 1, "103", 3, "Практика", "ожидается"),
                (2, 3, 1, 5, 5, 6, "203", 5, "Лекция", "ожидается"),
                (2, 3, 2, 4, 4, 3, "202", 4, "Лекция", "ожидается"),
                // Пт (3)
                (2, 4, 0, 10, 10, 5, "Спортзал", 8, "Практика", "ожидается"),
                (2, 4, 1, 8, 8, 4, "Хим-1", 6, "Практика", "ожидается"),
                (2, 4, 2, 1, 2, 2, "101", 1, "Практика", "ожидается"),
            };

            string[] slotStarts = { "09:00", "10:40", "12:40", "14:20" };
            string[] slotEnds = { "10:30", "12:10", "14:10", "15:50" };

            foreach (var l in lessons)
            {
                DateTime date = monday.AddDays(l.week * 7 + l.day);
                TimeSpan start = TimeSpan.Parse(slotStarts[l.slot]);
                TimeSpan end = TimeSpan.Parse(slotEnds[l.slot]);
                int dayOfWeek = date.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)date.DayOfWeek;
                int weekNumber = CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(
                    date, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);

                using (var cmd = new NpgsqlCommand(@"
INSERT INTO schedule
(teacher_id, subject_id, group_id, auditorium_number, classroom_id,
 day_of_week, lesson_date, start_time, end_time, status,
 is_teacher_present, hours_count, lesson_type, week_number)
VALUES
(@teacher_id, @subject_id, @group_id, @auditorium_number, @classroom_id,
 @day_of_week, @lesson_date, @start_time, @end_time, @status,
 FALSE, 2.0, @lesson_type, @week_number);", conn))
                {
                    cmd.Parameters.AddWithValue("teacher_id", l.teacher);
                    cmd.Parameters.AddWithValue("subject_id", l.subject);
                    cmd.Parameters.AddWithValue("group_id", l.group);
                    cmd.Parameters.AddWithValue("auditorium_number", l.roomNum);
                    cmd.Parameters.AddWithValue("classroom_id", l.roomId);
                    cmd.Parameters.AddWithValue("day_of_week", dayOfWeek);
                    cmd.Parameters.AddWithValue("lesson_date", date);
                    cmd.Parameters.AddWithValue("start_time", start);
                    cmd.Parameters.AddWithValue("end_time", end);
                    cmd.Parameters.AddWithValue("status", l.status);
                    cmd.Parameters.AddWithValue("lesson_type", l.type);
                    cmd.Parameters.AddWithValue("week_number", weekNumber);
                    cmd.ExecuteNonQuery();
                }
            }

            using (var saveVer = new NpgsqlCommand(@"
INSERT INTO app_meta (key, value) VALUES ('seed_version', @v)
ON CONFLICT (key) DO UPDATE SET value = EXCLUDED.value;", conn))
            {
                saveVer.Parameters.AddWithValue("v", seedVersion);
                saveVer.ExecuteNonQuery();
            }
        }

        private static bool IsEmpty(NpgsqlConnection conn, string table)
        {
            using (var cmd = new NpgsqlCommand($"SELECT COUNT(*) FROM {table};", conn))
                return Convert.ToInt64(cmd.ExecuteScalar()) == 0;
        }
    }


}



