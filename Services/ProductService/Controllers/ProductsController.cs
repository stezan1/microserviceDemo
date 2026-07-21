using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductService.Data;
using ProductService.Models;
using ProductService.Services;

namespace ProductService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        return Ok(await _productService.GetAllAsync());
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById([FromRoute] int id)
    {
        var product = await _productService.GetByIdAsync(id);

        if (product == null)
            return NotFound();

        return Ok(product);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(Product product)
    {
        var created = await _productService.CreateAsync(product);

        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPost("{id}/reduce-stock")]
    public async Task<IActionResult> ReduceStock([FromRoute] int id, [FromQuery] int quantity)
    {
        var result = await _productService
            .ReduceStockAsync(id, quantity);


        if (!result)
            return BadRequest(
                "Insufficient stock or product not found");


        return Ok(new
        {
            message = "Stock updated successfully"
        });
    }

    [HttpPost("{id}/restore-stock")]
    public async Task<IActionResult> RestoreStock([FromRoute] int id, [FromQuery] int quantity)
    {
        var result = await _productService
            .RestoreStockAsync(id, quantity);


        if (!result)
            return BadRequest();


        return Ok(new
        {
            message = "Stock restored"
        });
    }
}