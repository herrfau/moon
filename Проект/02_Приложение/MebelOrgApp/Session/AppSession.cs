using MebelOrgApp.Models;

namespace MebelOrgApp.Session
{
    /// <summary>
    /// Текущая сессия пользователя на всё время работы приложения.
    /// CurrentUser == null означает роль "Гость".
    /// </summary>
    public static class AppSession
    {
        public static User CurrentUser { get; set; }

        public static bool IsGuest => CurrentUser == null;
        public static bool IsAuthorizedClient => CurrentUser != null && CurrentUser.RoleName == Role.AuthorizedClient;
        public static bool IsManager => CurrentUser != null && CurrentUser.RoleName == Role.Manager;
        public static bool IsAdministrator => CurrentUser != null && CurrentUser.RoleName == Role.Administrator;

        public static void LogOut()
        {
            CurrentUser = null;
        }
    }
}
