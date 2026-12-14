using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using WarehouseApp.Data;
using WarehouseApp.Models;
using WarehouseSecurity;

namespace WarehouseApp.Services
{
    public static class UserService
    {

        private static void EnsureAdmin(User actor)
        {
            object? result = Db.Scalar(
                @"SELECT COUNT(*)
                  FROM dbo.kp_Users
                  WHERE Id = @Id
                    AND Role = N'Admin'
                    AND IsActive = 1",

                new SqlParameter("@Id", actor.Id));

            if (Convert.ToInt32(result) == 0)
            {
                throw new UnauthorizedAccessException(
                    "Недостаточно прав доступа.");
            }
        }


        public static List<UserAccount> GetUsers(
            User actor,
            string search = "")
        {
            EnsureAdmin(actor);

            var users = new List<UserAccount>();

            DataTable table = Db.Query(
                @"SELECT
                    Id,
                    Login,
                    FullName,
                    Role,
                    IsActive
                  FROM dbo.kp_Users
                  WHERE
                    @Search = N''
                    OR Login LIKE N'%' + @Search + N'%'
                    OR FullName LIKE N'%' + @Search + N'%'
                  ORDER BY FullName",

                new SqlParameter(
                    "@Search", search.Trim()));

            foreach (DataRow row in table.Rows)
            {
                users.Add(new UserAccount
                {
                    Id = Convert.ToInt32(row["Id"]),

                    Login = Convert.ToString(
                        row["Login"]) ?? "",

                    FullName = Convert.ToString(
                        row["FullName"]) ?? "",

                    Role = Convert.ToString(
                        row["Role"]) ?? "",

                    IsActive = Convert.ToBoolean(
                        row["IsActive"])
                });
            }

            return users;
        }


        public static void AddUser(
            User actor,
            UserAccount account,
            string password)
        {
            EnsureAdmin(actor);

            ValidateAccount(account);

            ValidatePassword(password);

            string passwordHash =
                PasswordService.HashPassword(password);

            Db.Execute(
                @"INSERT INTO dbo.kp_Users
                  (
                    Login,
                    PasswordHash,
                    FullName,
                    Role,
                    IsActive
                  )
                  VALUES
                  (
                    @Login,
                    @PasswordHash,
                    @FullName,
                    @Role,
                    @IsActive
                  )",

                new SqlParameter(
                    "@Login", account.Login.Trim()),

                new SqlParameter(
                    "@PasswordHash", passwordHash),

                new SqlParameter(
                    "@FullName", account.FullName.Trim()),

                new SqlParameter(
                    "@Role", account.Role),

                new SqlParameter(
                    "@IsActive", account.IsActive));
        }


        public static void UpdateUser(
            User actor,
            UserAccount account)
        {
            EnsureAdmin(actor);

            ValidateAccount(account);

            if (account.Id == actor.Id)
            {
                if (!account.IsActive ||
                    account.Role != "Admin")
                {
                    throw new InvalidOperationException(
                        "Нельзя заблокировать себя " +
                        "или лишить себя прав администратора.");
                }
            }

            int affected = Db.Execute(
                @"UPDATE dbo.kp_Users
                  SET
                    Login = @Login,
                    FullName = @FullName,
                    Role = @Role,
                    IsActive = @IsActive
                  WHERE Id = @Id",

                new SqlParameter(
                    "@Login", account.Login.Trim()),

                new SqlParameter(
                    "@FullName", account.FullName.Trim()),

                new SqlParameter(
                    "@Role", account.Role),

                new SqlParameter(
                    "@IsActive", account.IsActive),

                new SqlParameter(
                    "@Id", account.Id));

            if (affected == 0)
            {
                throw new InvalidOperationException(
                    "Пользователь не найден.");
            }
        }


        public static void ChangePassword(
            User actor,
            int userId,
            string newPassword)
        {
            EnsureAdmin(actor);

            ValidatePassword(newPassword);

            string passwordHash =
                PasswordService.HashPassword(newPassword);

            int affected = Db.Execute(
                @"UPDATE dbo.kp_Users
                  SET PasswordHash = @PasswordHash
                  WHERE Id = @Id",

                new SqlParameter(
                    "@PasswordHash", passwordHash),

                new SqlParameter(
                    "@Id", userId));

            if (affected == 0)
            {
                throw new InvalidOperationException(
                    "Пользователь не найден.");
            }
        }


        public static void SetActive(
            User actor,
            int userId,
            bool isActive)
        {
            EnsureAdmin(actor);

            if (userId == actor.Id && !isActive)
            {
                throw new InvalidOperationException(
                    "Нельзя заблокировать собственную " +
                    "учетную запись.");
            }

            int affected = Db.Execute(
                @"UPDATE dbo.kp_Users
                  SET IsActive = @IsActive
                  WHERE Id = @Id",

                new SqlParameter(
                    "@IsActive", isActive),

                new SqlParameter(
                    "@Id", userId));

            if (affected == 0)
            {
                throw new InvalidOperationException(
                    "Пользователь не найден.");
            }
        }


        private static void ValidateAccount(
            UserAccount account)
        {
            if (string.IsNullOrWhiteSpace(account.Login))
            {
                throw new ArgumentException(
                    "Введите логин.");
            }

            if (account.Login.Trim().Length < 3 ||
                account.Login.Trim().Length > 50)
            {
                throw new ArgumentException(
                    "Логин должен содержать " +
                    "от 3 до 50 символов.");
            }

            foreach (char symbol in account.Login.Trim())
            {
                if (char.IsWhiteSpace(symbol))
                {
                    throw new ArgumentException(
                        "Логин не должен содержать пробелы.");
                }
            }

            if (string.IsNullOrWhiteSpace(account.FullName))
            {
                throw new ArgumentException(
                    "Введите ФИО пользователя.");
            }

            if (account.FullName.Trim().Length > 200)
            {
                throw new ArgumentException(
                    "ФИО не должно превышать 200 символов.");
            }

            if (account.Role != "Admin" &&
                account.Role != "Employee")
            {
                throw new ArgumentException(
                    "Выбрана недопустимая роль.");
            }
        }


        private static void ValidatePassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password) ||
                password.Length < 8)
            {
                throw new ArgumentException(
                    "Пароль должен содержать " +
                    "не менее 8 символов.");
            }

            if (password.Length > 128)
            {
                throw new ArgumentException(
                    "Пароль не должен превышать 128 символов.");
            }
        }
    }
}