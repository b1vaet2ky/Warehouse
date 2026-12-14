using System;
using Microsoft.Data.SqlClient;
using WarehouseApp.Data;
using WarehouseApp.Models;

namespace WarehouseApp.Services
{
    public static class AccessService
    {
        public static string GetCurrentRole(User user)
        {
            object? result = Db.Scalar(
                @"SELECT Role
                  FROM dbo.kp_Users
                  WHERE Id = @Id
                    AND IsActive = 1",

                new SqlParameter("@Id", user.Id));

            if (result == null || result == DBNull.Value)
            {
                throw new UnauthorizedAccessException(
                    "Ваша учетная запись заблокирована " +
                    "или больше не существует.");
            }

            return Convert.ToString(result) ?? "";
        }

        public static void EnsureActive(User user)
        {
            GetCurrentRole(user);
        }

        public static bool IsAdmin(User user)
        {
            return GetCurrentRole(user) == "Admin";
        }

        public static void EnsureAdmin(User user)
        {
            if (!IsAdmin(user))
            {
                throw new UnauthorizedAccessException(
                    "Данная операция доступна " +
                    "только администратору.");
            }
        }
    }
}