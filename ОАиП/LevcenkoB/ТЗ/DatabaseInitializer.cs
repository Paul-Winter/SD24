using Npgsql;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TeacherScheduleApp
{
    public static class DatabaseInitializer
    {
        private const string DatabaseName = "schedule_db";
        private const string Host = "localhost";
        private const int Port = 5432;
        private const string Username = "postgres";
        private const string Password = "0000";

        public static string AppConnectionString
        {
            get
            {
                return new NpgsqlConnectionStringBuilder
                {
                    Host = Host,
                    Port = Port,
                    Database = DatabaseName,
                    Username = Username,
                    Password = Password
                }.ConnectionString;
            }
        }

        public static void Initialize()
        {
            string sqlFilePath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "database.sql"
            );

            if (!File.Exists(sqlFilePath))
            {
                throw new FileNotFoundException(
                    "Не найден файл database.sql.\n" +
                    "Ожидаемый путь:\n" + sqlFilePath
                );
            }

            string sql = File.ReadAllText(sqlFilePath);

            var adminBuilder = new NpgsqlConnectionStringBuilder
            {
                Host = Host,
                Port = Port,
                Database = "postgres",
                Username = Username,
                Password = Password
            };

            using (var connection = new NpgsqlConnection(
                adminBuilder.ConnectionString))
            {
                connection.Open();

                bool databaseExists;

                using (var command = new NpgsqlCommand(
                    "SELECT EXISTS (" +
                    "SELECT 1 FROM pg_database WHERE datname = @name" +
                    ");",
                    connection))
                {
                    command.Parameters.AddWithValue("name", DatabaseName);
                    databaseExists = (bool)command.ExecuteScalar();
                }

                if (!databaseExists)
                {
                    using (var command = new NpgsqlCommand(
                        "CREATE DATABASE schedule_db " +
                        "WITH ENCODING 'UTF8' TEMPLATE template0;",
                        connection))
                    {
                        command.ExecuteNonQuery();
                    }
                }
            }

            using (var connection = new NpgsqlConnection(AppConnectionString))
            {
                connection.Open();

                bool tablesExist;

                using (var command = new NpgsqlCommand(
                    "SELECT to_regclass('public.groups') IS NOT NULL;",
                    connection))
                {
                    tablesExist = (bool)command.ExecuteScalar();
                }

                if (!tablesExist)
                {
                    using (var transaction = connection.BeginTransaction())
                    {
                        try
                        {
                            using (var command = new NpgsqlCommand(
                                sql, connection, transaction))
                            {
                                command.ExecuteNonQuery();
                            }

                            transaction.Commit();
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
        }
    }
}
