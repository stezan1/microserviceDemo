using ProductService.Models;

namespace ProductService.Services
{
    public interface IProductService
    {
        Task<List<Product>> GetAllAsync();
        Task<Product?> GetByIdAsync(int id);
        Task<Product> CreateAsync(Product product);
        Task<bool> ReduceStockAsync(int productId, int quantity);
        Task<bool> RestoreStockAsync(int productId, int quantity);
    }
}
