using Contracts.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProductService.Data;
using ProductService.Models;

namespace ProductService.Services
{
    public class ProductServices : IProductService
    {
        private readonly ProductDbContext _context;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly ILogger<ProductServices> _logger;
        public ProductServices(ProductDbContext context, IPublishEndpoint publishEndpoint, ILogger<ProductServices> logger)
        {
            _context = context;
            _publishEndpoint = publishEndpoint;
            _logger = logger;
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

            _logger.LogInformation("Publishing ProductCreatedEvent for ProductId {ProductId}", product.Id);

            await _publishEndpoint.Publish(new 
            ProductCreatedEvent(
                product.Id,
                product.Name,
                product.Price,
                product.StockQuantity)
            );

            //here we are using SaveChangesAsync() twice because we are using int as id and the id is genreated after first SaveChangesAsync()
            //then our outbox publishes the event with the generated id and again SaveChangesAsync() for saving the event.
            await _context.SaveChangesAsync();

            _logger.LogInformation("ProductCreatedEvent persisted to outbox for ProductId {ProductId}", product.Id);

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
