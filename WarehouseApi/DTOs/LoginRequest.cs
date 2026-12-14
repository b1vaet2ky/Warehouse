using System.ComponentModel.DataAnnotations;

namespace WarehouseApi.DTOs
{
    public class LoginRequest
    {
        [Required(ErrorMessage = "Введите логин.")]
        [StringLength(50)]
        public string Login { get; set; } = "";

        [Required(ErrorMessage = "Введите пароль.")]
        [StringLength(128)]
        public string Password { get; set; } = "";
    }
}