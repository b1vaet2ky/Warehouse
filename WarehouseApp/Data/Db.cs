
using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace WarehouseApp.Data
{
    public static class Db
    {
        private static string GetConnectionString()
        {
            string? connectionString =
                Environment.GetEnvironmentVariable(
                    "WAREHOUSE_DB_CONNECTION");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Не настроена переменная среды " +
                    "WAREHOUSE_DB_CONNECTION.");
            }

            return connectionString;
        }

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(GetConnectionString());
        }

        public static DataTable Query(
            string sql,
            params SqlParameter[] parameters)
        {
            using SqlConnection connection = GetConnection();

            using SqlCommand command =
                new SqlCommand(sql, connection);

            if (parameters.Length > 0)
            {
                command.Parameters.AddRange(parameters);
            }

            using SqlDataAdapter adapter =
                new SqlDataAdapter(command);

            DataTable table = new DataTable();

            connection.Open();
            adapter.Fill(table);

            return table;
        }

        public static int Execute(
            string sql,
            params SqlParameter[] parameters)
        {
            using SqlConnection connection = GetConnection();

            using SqlCommand command =
                new SqlCommand(sql, connection);

            if (parameters.Length > 0)
            {
                command.Parameters.AddRange(parameters);
            }

            connection.Open();

            return command.ExecuteNonQuery();
        }

        public static object? Scalar(
            string sql,
            params SqlParameter[] parameters)
        {
            using SqlConnection connection = GetConnection();

            using SqlCommand command =
                new SqlCommand(sql, connection);

            if (parameters.Length > 0)
            {
                command.Parameters.AddRange(parameters);
            }

            connection.Open();

            return command.ExecuteScalar();
        }
    }
}
