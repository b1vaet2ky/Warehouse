using System;
using WarehouseApp.Models;

namespace WarehouseApp.Services
{
    public static class SessionService
    {
        private static User? currentUser;

        public static User CurrentUser =>
            currentUser ??
            throw new UnauthorizedAccessException(
                "Пользователь не авторизован.");

        public static void Start(User user)
        {
            AccessService.EnsureActive(user);

            currentUser = user;
        }

        public static void EnsureActive()
        {
            AccessService.EnsureActive(CurrentUser);
        }

        public static void EnsureAdmin()
        {
            AccessService.EnsureAdmin(CurrentUser);
        }

        public static void End()
        {
            currentUser = null;
        }
    }
}