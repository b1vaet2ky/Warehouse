namespace WarehouseApi.Models
{
    public class ApiUser
    {
        public int Id { get; set; }

        public string Login { get; set; } = "";

        public string FullName { get; set; } = "";

        public string Role { get; set; } = "";

        public bool IsActive { get; set; }

        public bool IsAdmin => Role == "Admin";
    }
}