using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WarehouseApi.DTOs;
using WarehouseApi.Models;
using WarehouseApi.Services;

namespace WarehouseApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,Employee")]
    public class InvoicesController : ControllerBase
    {
        private readonly InvoiceService invoiceService;

        private readonly ILogger<InvoicesController> logger;

        public InvoicesController(
            InvoiceService invoiceService,
            ILogger<InvoicesController> logger)
        {
            this.invoiceService = invoiceService;
            this.logger = logger;
        }


        [HttpGet]
        [ProducesResponseType(
            typeof(List<Invoice>), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(500)]
        public ActionResult<List<Invoice>> GetInvoices(
            [FromQuery] string? search = null,
            [FromQuery] string? type = null)
        {
            try
            {
                search = (search ?? "").Trim();
                type = (type ?? "").Trim();

                if (search.Length > 200)
                {
                    return BadRequest(new
                    {
                        message =
                            "Поисковый запрос слишком длинный."
                    });
                }

                if (type != "" &&
                    type != "Приход" &&
                    type != "Расход")
                {
                    return BadRequest(new
                    {
                        message =
                            "Тип накладной должен быть " +
                            "Приход или Расход."
                    });
                }

                List<Invoice> invoices =
                    invoiceService.GetInvoices(
                        search,
                        type);

                return Ok(invoices);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Ошибка получения списка накладных.");

                return StatusCode(500, new
                {
                    message =
                        "Не удалось получить список накладных."
                });
            }
        }


        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(Invoice), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(404)]
        [ProducesResponseType(500)]
        public ActionResult<Invoice> GetInvoiceById(
            int id)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    message =
                        "Некорректный ID накладной."
                });
            }

            try
            {
                Invoice? invoice =
                    invoiceService.GetInvoiceById(id);

                if (invoice == null)
                {
                    return NotFound(new
                    {
                        message =
                            "Накладная не найдена."
                    });
                }

                return Ok(invoice);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Ошибка получения накладной {Id}.",
                    id);

                return StatusCode(500, new
                {
                    message =
                        "Не удалось получить накладную."
                });
            }
        }


        [HttpGet("{id:int}/items")]
        [ProducesResponseType(
            typeof(List<InvoiceItem>), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(404)]
        [ProducesResponseType(500)]
        public ActionResult<List<InvoiceItem>>
            GetInvoiceItems(int id)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    message =
                        "Некорректный ID накладной."
                });
            }

            try
            {
                Invoice? invoice =
                    invoiceService.GetInvoiceById(id);

                if (invoice == null)
                {
                    return NotFound(new
                    {
                        message =
                            "Накладная не найдена."
                    });
                }

                List<InvoiceItem> items =
                    invoiceService.GetInvoiceItems(id);

                return Ok(items);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Ошибка получения состава накладной {Id}.",
                    id);

                return StatusCode(500, new
                {
                    message =
                        "Не удалось получить состав накладной."
                });
            }
        }


        [HttpGet("suppliers")]
        [ProducesResponseType(
            typeof(List<Supplier>), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(500)]
        public ActionResult<List<Supplier>> GetSuppliers()
        {
            try
            {
                List<Supplier> suppliers =
                    invoiceService.GetSuppliers();

                return Ok(suppliers);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Ошибка получения поставщиков.");

                return StatusCode(500, new
                {
                    message =
                        "Не удалось получить поставщиков."
                });
            }
        }


        [HttpGet("customers")]
        [ProducesResponseType(
            typeof(List<Customer>), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(500)]
        public ActionResult<List<Customer>> GetCustomers()
        {
            try
            {
                List<Customer> customers =
                    invoiceService.GetCustomers();

                return Ok(customers);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Ошибка получения покупателей.");

                return StatusCode(500, new
                {
                    message =
                        "Не удалось получить покупателей."
                });
            }
        }

        [HttpPost]
        [ProducesResponseType(typeof(Invoice), 201)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(409)]
        [ProducesResponseType(500)]
        public ActionResult<Invoice> CreateInvoice(
            [FromBody] InvoiceCreateRequest request)
        {
            int invoiceId;

            try
            {
                invoiceId =
                    invoiceService.CreateInvoice(request);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new
                {
                    message = ex.Message
                });
            }
            catch (SqlException ex)
                when (ex.Number == 2601 ||
                      ex.Number == 2627)
            {
                logger.LogWarning(
                    ex,
                    "Конфликт уникальности накладной.");

                return Conflict(new
                {
                    message =
                        "Накладная с таким номером " +
                        "уже существует."
                });
            }
            catch (SqlException ex)
                when (ex.Number == 547)
            {
                logger.LogWarning(
                    ex,
                    "Нарушение ограничений базы данных.");

                return Conflict(new
                {
                    message =
                        "Операция нарушает ограничения " +
                        "базы данных."
                });
            }
            catch (SqlException ex)
                when (ex.Number == 1205)
            {
                logger.LogWarning(
                    ex,
                    "Взаимоблокировка при создании накладной.");

                return Conflict(new
                {
                    message =
                        "Конфликт одновременных операций. " +
                        "Транзакция отменена."
                });
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Ошибка создания накладной.");

                return StatusCode(500, new
                {
                    message =
                        "Не удалось подтвердить создание " +
                        "накладной. Проверьте журнал " +
                        "перед повторной отправкой."
                });
            }


            try
            {
                Invoice? invoice =
                    invoiceService.GetInvoiceById(
                        invoiceId);

                if (invoice != null)
                {
                    return CreatedAtAction(
                        nameof(GetInvoiceById),
                        new { id = invoiceId },
                        invoice);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Накладная {Id} создана, " +
                    "но не удалось получить ее данные.",
                    invoiceId);
            }

            return CreatedAtAction(
                nameof(GetInvoiceById),
                new { id = invoiceId },
                new
                {
                    id = invoiceId,
                    message =
                        "Накладная успешно создана. " +
                        "Получите подробности по ее ID."
                });
        }
    }
}