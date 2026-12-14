using System.Data;
using Microsoft.Data.SqlClient;

namespace WarehouseApi.Data
{
    public class Db
    {
        private readonly string connectionString;

        public Db(IConfiguration configuration)
        {
            connectionString =
                configuration.GetConnectionString("WarehouseDb")
                ?? throw new InvalidOperationException(
                    "Строка подключения WarehouseDb не найдена.");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Строка подключения WarehouseDb не заполнена.");
            }
        }

        public SqlConnection GetConnection()
        {
            return new SqlConnection(connectionString);
        }

        public DataTable Query(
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

        public int Execute(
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

        public object? Scalar(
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