namespace MebelOrgApp.Models
{
    public class Role
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; }

        public const string Administrator = "Администратор";
        public const string Manager = "Менеджер";
        public const string AuthorizedClient = "Авторизированный клиент";
        // "Гость" не хранится в БД как роль — это пользователь, который не вошёл в систему.
    }
}
