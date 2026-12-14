namespace WarehouseApp.Models
{
    public class UserAccount
    {
        public int Id { get; set; }

        public string Login { get; set; } = "";

        public string FullName { get; set; } = "";

        public string Role { get; set; } = "Employee";

        public bool IsActive { get; set; } = true;

        public string RoleName =>
            Role == "Admin"
                ? "Администратор"
                : "Сотрудник";

        public string StatusName =>
            IsActive
                ? "Активен"
                : "Заблокирован";
    }
}