using Contracts.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using ProductService.Data;
using ProductService.Models;

namespace ProductService.Services
{
    public class ProductServices : IProductService
    {
        private readonly ProductDbContext _context;
        private readonly IPublishEndpoint _publishEndpoint;
        public ProductServices(ProductDbContext context, IPublishEndpoint publishEndpoint)
        {
            _context = context;
            _publishEndpoint = publishEndpoint;
        }

        public async Task<List<Product>> GetAllAsync()
        {
            return await _context.Products.ToListAsync();
        }

        public async Task<Product?> GetByIdAsync(int id)
        {
            return await _context.Products.FindAsync(id);
        }

        public async Task<Product> CreateAsync(Product product)
        {
            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            await _publishEndpoint.Publish(new 
            ProductCreatedEvent(
                product.Id,
                product.Name,
                product.Price,
                product.StockQuantity)
            );


            return product;
        }
        public async Task<bool> ReduceStockAsync(int productId, int quantity)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(x => x.Id == productId);


            if (product == null)
                return false;


            if (product.StockQuantity < quantity)
                return false;


            product.StockQuantity -= quantity;


            await _context.SaveChangesAsync();


            return true;
        }
        public async Task<bool> RestoreStockAsync(int productId, int quantity)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(x => x.Id == productId);

            if (product == null)
                return false;

            product.StockQuantity += quantity;

            await _context.SaveChangesAsync();

            return true;
        }
    }
}
