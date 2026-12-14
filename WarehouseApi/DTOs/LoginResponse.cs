namespace WarehouseApi.DTOs
{
    public class LoginResponse
    {
        public string Token { get; set; } = "";

        public string TokenType { get; set; } = "Bearer";

        public DateTime ExpiresAt { get; set; }

        public int UserId { get; set; }

        public string Login { get; set; } = "";

        public string FullName { get; set; } = "";

        public string Role { get; set; } = "";
    }
}