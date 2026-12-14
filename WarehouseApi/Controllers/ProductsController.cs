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
    public class ProductsController : ControllerBase
    {
        private readonly ProductService productService;
        private readonly ILogger<ProductsController> logger;

        public ProductsController(
            ProductService productService,
            ILogger<ProductsController> logger)
        {
            this.productService = productService;
            this.logger = logger;
        }


        [HttpGet]
        public ActionResult<List<Product>> GetProducts(
            [FromQuery] string? search = null,
            [FromQuery] int categoryId = 0)
        {
            try
            {
                if (categoryId < 0)
                {
                    return BadRequest(new
                    {
                        message =
                            "Некорректный ID категории."
                    });
                }

                search = (search ?? "").Trim();

                if (search.Length > 200)
                {
                    return BadRequest(new
                    {
                        message =
                            "Поисковый запрос слишком длинный."
                    });
                }

                List<Product> products =
                    productService.GetProducts(
                        search,
                        categoryId);

                return Ok(products);
            }
            catch (Exception ex)
            {
                return ServerError(ex);
            }
        }


        [HttpGet("{id:int}")]
        public ActionResult<Product> GetProductById(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new
                    {
                        message =
                            "Некорректный ID товара."
                    });
                }

                Product? product =
                    productService.GetProductById(id);

                if (product == null)
                {
                    return NotFound(new
                    {
                        message = "Товар не найден."
                    });
                }

                return Ok(product);
            }
            catch (Exception ex)
            {
                return ServerError(ex);
            }
        }


        [HttpGet("categories")]
        public ActionResult<List<Category>> GetCategories()
        {
            try
            {
                List<Category> categories =
                    productService.GetCategories();

                return Ok(categories);
            }
            catch (Exception ex)
            {
                return ServerError(ex);
            }
        }


        [HttpPost]
        public ActionResult<Product> CreateProduct(
            [FromBody] ProductCreateRequest request)
        {
            try
            {
                int id =
                    productService.AddProduct(request);

                Product? product =
                    productService.GetProductById(id);

                if (product == null)
                {
                    return CreatedAtAction(
                        nameof(GetProductById),
                        new { id },
                        new { id });
                }

                return CreatedAtAction(
                    nameof(GetProductById),
                    new { id },
                    product);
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
                return Conflict(new
                {
                    message =
                        "Товар с таким артикулом уже существует."
                });
            }
            catch (SqlException ex)
                when (ex.Number == 547)
            {
                return BadRequest(new
                {
                    message =
                        "Данные нарушают ограничения базы данных."
                });
            }
            catch (Exception ex)
            {
                return ServerError(ex);
            }
        }


        [HttpPut("{id:int}")]
        public ActionResult<Product> UpdateProduct(
            int id,
            [FromBody] ProductUpdateRequest request)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new
                    {
                        message =
                            "Некорректный ID товара."
                    });
                }

                bool updated =
                    productService.UpdateProduct(
                        id,
                        request);

                if (!updated)
                {
                    return NotFound(new
                    {
                        message = "Товар не найден."
                    });
                }

                Product? product =
                    productService.GetProductById(id);

                if (product == null)
                {
                    return NoContent();
                }

                return Ok(product);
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
                return Conflict(new
                {
                    message =
                        "Товар с таким артикулом уже существует."
                });
            }
            catch (SqlException ex)
                when (ex.Number == 547)
            {
                return BadRequest(new
                {
                    message =
                        "Данные нарушают ограничения базы данных."
                });
            }
            catch (Exception ex)
            {
                return ServerError(ex);
            }
        }


        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public IActionResult DeleteProduct(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new
                    {
                        message =
                            "Некорректный ID товара."
                    });
                }

                bool deleted =
                    productService.DeleteProduct(id);

                if (!deleted)
                {
                    return NotFound(new
                    {
                        message = "Товар не найден."
                    });
                }

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new
                {
                    message = ex.Message
                });
            }
            catch (SqlException ex)
                when (ex.Number == 547)
            {
                return Conflict(new
                {
                    message =
                        "Нельзя удалить товар, " +
                        "связанный с другими записями."
                });
            }
            catch (Exception ex)
            {
                return ServerError(ex);
            }
        }

        private ObjectResult ServerError(Exception ex)
        {
            logger.LogError(
                ex,
                "Ошибка при выполнении операции с товарами.");

            return StatusCode(500, new
            {
                message =
                    "Внутренняя ошибка сервера."
            });
        }
    }
}