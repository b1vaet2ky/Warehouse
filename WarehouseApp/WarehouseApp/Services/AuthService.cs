using Microsoft.Data.SqlClient;
using System;
using System.Data;
using WarehouseApp.Data;
using WarehouseApp.Models;
using WarehouseSecurity;

namespace WarehouseApp.Services
{
    public static class AuthService
    {
        public static User? Login(
            string login,
            string password)
        {
            DataTable table = Db.Query(
                @"SELECT Id, Login, PasswordHash,
                         FullName, Role
                  FROM dbo.kp_Users
                  WHERE Login = @Login
                  AND IsActive = 1",

                new SqlParameter("@Login", login));

            if (table.Rows.Count == 0)
                return null;

            DataRow row = table.Rows[0];

            string passwordHash =
                row["PasswordHash"].ToString()!;

            if (!PasswordService.VerifyPassword(
                    password, passwordHash))
            {
                return null;
            }

            return new User
            {
                Id = Convert.ToInt32(row["Id"]),
                Login = row["Login"].ToString()!,
                FullName = row["FullName"].ToString()!,
                Role = row["Role"].ToString()!
            };
        }

        public static bool HasUsers()
        {
            object? result = Db.Scalar(
                "SELECT COUNT(*) FROM dbo.kp_Users");

            return Convert.ToInt32(result) > 0;
        }

        public static void CreateFirstAdmin(
            string login,
            string password,
            string fullName)
        {
            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(fullName) ||
                password.Length < 8)
            {
                throw new ArgumentException(
                    "Заполните все поля. Пароль — от 8 символов.");
            }

            string hash =
                PasswordService.HashPassword(password);

            int result = Db.Execute(
                @"INSERT INTO dbo.kp_Users
                  (Login, PasswordHash, FullName, Role, IsActive)
                  SELECT @Login, @PasswordHash,
                         @FullName, N'Admin', 1
                  WHERE NOT EXISTS
                  (
                      SELECT 1
                      FROM dbo.kp_Users WITH (UPDLOCK, HOLDLOCK)
                  )",

                new SqlParameter("@Login", login),
                new SqlParameter("@PasswordHash", hash),
                new SqlParameter("@FullName", fullName));

            if (result == 0)
            {
                throw new InvalidOperationException(
                    "Первый пользователь уже создан.");
            }
        }
    }
}