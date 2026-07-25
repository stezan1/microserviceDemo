using OrderService.Dtos;
using OrderService.Models;

namespace OrderService.Services
{
    public interface IOrderService
    {
        Task<List<Order>> GetAllAsync();
        Task<Order?> GetByIdAsync(int id);
        Task<Order> CreateOrderAsync(CreateOrderRequest request);
        Task<ProductSnapshot?> GetProductSnapshotByIdAsync(int productId);
    }
}
