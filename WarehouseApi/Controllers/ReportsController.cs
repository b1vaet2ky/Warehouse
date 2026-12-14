using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using WarehouseApi.Models;
using WarehouseApi.Services;

namespace WarehouseApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,Employee")]
    public class ReportsController : ControllerBase
    {
        private readonly ReportService reportService;

        private readonly ILogger<ReportsController> logger;

        public ReportsController(
            ReportService reportService,
            ILogger<ReportsController> logger)
        {
            this.reportService = reportService;
            this.logger = logger;
        }


        [HttpGet("stock")]
        [ProducesResponseType(
            typeof(List<StockReportItem>), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(500)]
        public ActionResult<List<StockReportItem>> GetStockReport(
            [FromQuery] string? search = null,
            [FromQuery] int categoryId = 0,
            [FromQuery] string? status = null)
        {
            try
            {
                List<StockReportItem> items =
                    reportService.GetStockReport(
                        search ?? "",
                        categoryId,
                        status ?? "");

                return Ok(items);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Ошибка получения складского отчета.");

                return StatusCode(500, new
                {
                    message =
                        "Не удалось получить складской отчет."
                });
            }
        }


        [HttpGet("stock/summary")]
        [ProducesResponseType(
            typeof(StockReportSummary), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(500)]
        public ActionResult<StockReportSummary> GetSummary(
            [FromQuery] string? search = null,
            [FromQuery] int categoryId = 0,
            [FromQuery] string? status = null)
        {
            try
            {
                StockReportSummary summary =
                    reportService.GetSummary(
                        search ?? "",
                        categoryId,
                        status ?? "");

                return Ok(summary);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Ошибка расчета итоговых показателей.");

                return StatusCode(500, new
                {
                    message =
                        "Не удалось рассчитать итоговые показатели."
                });
            }
        }


        [HttpGet("stock/export")]
        [ProducesResponseType(
            typeof(FileContentResult), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(500)]
        public IActionResult ExportToCsv(
            [FromQuery] string? search = null,
            [FromQuery] int categoryId = 0,
            [FromQuery] string? status = null)
        {
            try
            {
                byte[] fileContent =
                    reportService.ExportToCsv(
                        search ?? "",
                        categoryId,
                        status ?? "");

                string fileName =
                    $"StockReport_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                return File(
                    fileContent,
                    "text/csv; charset=utf-8",
                    fileName);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Ошибка экспорта складского отчета.");

                return StatusCode(500, new
                {
                    message =
                        "Не удалось экспортировать складской отчет."
                });
            }
        }
    }
}