using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarehouseApi.Data;

namespace WarehouseApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HealthController : ControllerBase
    {
        private readonly Db db;
        private readonly ILogger<HealthController> logger;
        private readonly IWebHostEnvironment environment;

        public HealthController(
            Db db,
            ILogger<HealthController> logger,
            IWebHostEnvironment environment)
        {
            this.db = db;
            this.logger = logger;
            this.environment = environment;
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult GetStatus()
        {
            return Ok(new
            {
                status = "OK",
                application = "WarehouseApi",
                message = "API работает",
                timestamp = DateTime.UtcNow
            });
        }

        [AllowAnonymous]
        [HttpGet("database")]
        public IActionResult CheckDatabase()
        {
            if (!environment.IsDevelopment())
            {
                return NotFound();
            }

            try
            {
                object? result = db.Scalar("SELECT 1");

                if (Convert.ToInt32(result) != 1)
                {
                    return StatusCode(503, new
                    {
                        status = "Error",
                        message =
                            "Ошибка проверки базы данных"
                    });
                }

                return Ok(new
                {
                    status = "OK",
                    database = "Connected",
                    message =
                        "Подключение к SQL Server успешно"
                });
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Ошибка подключения к SQL Server");

                return StatusCode(503, new
                {
                    status = "Error",
                    message =
                        "Не удалось подключиться к базе данных"
                });
            }
        }
    }
}