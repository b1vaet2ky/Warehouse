using System.Data;
using Microsoft.Data.SqlClient;
using WarehouseApi.Data;
using WarehouseApi.Models;
using WarehouseSecurity;

namespace WarehouseApi.Services
{
    public class AuthService
    {
        private readonly Db db;

        public AuthService(Db db)
        {
            this.db = db;
        }

        public ApiUser? Login(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password))
            {
                return null;
            }

            login = login.Trim();

            if (login.Length > 50 || password.Length > 128)
            {
                return null;
            }

            const string sql = @"
                SELECT
                    Id,
                    Login,
                    PasswordHash,
                    FullName,
                    Role,
                    IsActive
                FROM dbo.kp_Users
                WHERE Login = @Login";

            DataTable table = db.Query(
                sql,
                new SqlParameter(
                    "@Login",
                    SqlDbType.NVarChar,
                    50)
                {
                    Value = login
                });

            if (table.Rows.Count != 1)
            {
                return null;
            }

            DataRow row = table.Rows[0];

            bool isActive = Convert.ToBoolean(row["IsActive"]);

            if (!isActive)
            {
                return null;
            }

            string passwordHash =
                Convert.ToString(row["PasswordHash"]) ?? "";

            if (!PasswordService.VerifyPassword(
                    password,
                    passwordHash))
            {
                return null;
            }

            string role =
                Convert.ToString(row["Role"]) ?? "";

            if (role != "Admin" && role != "Employee")
            {
                return null;
            }

            return new ApiUser
            {
                Id = Convert.ToInt32(row["Id"]),

                Login =
                    Convert.ToString(row["Login"]) ?? "",

                FullName =
                    Convert.ToString(row["FullName"]) ?? "",

                Role = role,

                IsActive = isActive
            };
        }

        public ApiUser? GetActiveUserById(int userId)
        {
            const string sql = @"
                SELECT
                    Id,
                    Login,
                    FullName,
                    Role,
                    IsActive
                FROM dbo.kp_Users
                WHERE Id = @Id
                  AND IsActive = 1";

            DataTable table = db.Query(
                sql,
                new SqlParameter("@Id", SqlDbType.Int)
                {
                    Value = userId
                });

            if (table.Rows.Count != 1)
            {
                return null;
            }

            DataRow row = table.Rows[0];

            string role =
                Convert.ToString(row["Role"]) ?? "";

            if (role != "Admin" && role != "Employee")
            {
                return null;
            }

            return new ApiUser
            {
                Id = Convert.ToInt32(row["Id"]),

                Login =
                    Convert.ToString(row["Login"]) ?? "",

                FullName =
                    Convert.ToString(row["FullName"]) ?? "",

                Role = role,

                IsActive =
                    Convert.ToBoolean(row["IsActive"])
            };
        }
    }
}