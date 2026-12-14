using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarehouseApi.DTOs;
using WarehouseApi.Models;
using WarehouseApi.Security;
using WarehouseApi.Services;

namespace WarehouseApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService authService;
        private readonly JwtService jwtService;
        private readonly ILogger<AuthController> logger;

        public AuthController(
            AuthService authService,
            JwtService jwtService,
            ILogger<AuthController> logger)
        {
            this.authService = authService;
            this.jwtService = jwtService;
            this.logger = logger;
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public ActionResult<LoginResponse> Login(
            [FromBody] LoginRequest request)
        {
            try
            {
                ApiUser? user = authService.Login(
                    request.Login,
                    request.Password);

                if (user == null)
                {
                    return Unauthorized(new
                    {
                        message =
                            "Неверный логин или пароль, " +
                            "либо учетная запись недоступна."
                    });
                }

                LoginResponse response =
                    jwtService.GenerateToken(user);

                Response.Headers["Cache-Control"] =
                    "no-store";

                Response.Headers["Pragma"] =
                    "no-cache";

                return Ok(response);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Ошибка при выполнении входа.");

                return StatusCode(500, new
                {
                    message =
                        "Внутренняя ошибка сервера."
                });
            }
        }

        [Authorize]
        [HttpGet("me")]
        public IActionResult GetCurrentUser()
        {
            string? userIdValue =
                User.FindFirst(
                    JwtRegisteredClaimNames.Sub)?.Value;

            if (!int.TryParse(
                    userIdValue,
                    out int userId))
            {
                return Unauthorized(new
                {
                    message =
                        "Некорректный идентификатор пользователя."
                });
            }

            try
            {
                ApiUser? user =
                    authService.GetActiveUserById(userId);

                if (user == null)
                {
                    return Unauthorized(new
                    {
                        message =
                            "Учетная запись недоступна."
                    });
                }

                return Ok(new
                {
                    id = user.Id,
                    login = user.Login,
                    fullName = user.FullName,
                    role = user.Role,
                    isActive = user.IsActive,
                    isAdmin = user.IsAdmin
                });
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Ошибка получения пользователя.");

                return StatusCode(500, new
                {
                    message =
                        "Внутренняя ошибка сервера."
                });
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("admin")]
        public IActionResult CheckAdminAccess()
        {
            return Ok(new
            {
                status = "OK",
                message =
                    "Доступ администратора разрешен.",
                login = User.Identity?.Name,
                role = "Admin"
            });
        }
    }
}