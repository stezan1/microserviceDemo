using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OrderService.Dtos;
using OrderService.Models;
using OrderService.Services;

namespace OrderService.Controllers
{
    [Authorize(Roles = "Customer")]
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly ProductClient _productClient;
        public OrdersController(IOrderService orderService, ProductClient productClient)
        {
            _orderService = orderService;
            _productClient = productClient;
        }
        [HttpGet]
        public async Task<IActionResult> Get()
        {
            return Ok(await _orderService.GetAllAsync());
        }

        [HttpGet("GetById")]
        public async Task<IActionResult> Get(int id)
        {
            var product = await _orderService.GetByIdAsync(id);

            if (product == null)
                return NotFound();

            return Ok(product);
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateOrderRequest request)
        {
            var order = await _orderService.CreateOrderAsync(request);
            return Ok(order);
        }

        [HttpGet("product")]
        public async Task<IActionResult> GetProductById(int id)
        {
            var product = await _productClient.GetProductByIdAsync(id);

            return Ok(product);
        }
    }
}
