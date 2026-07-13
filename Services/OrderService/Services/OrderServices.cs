using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Dtos;
using OrderService.Models;

namespace OrderService.Services
{
    public class OrderServices : IOrderService
    {
        private readonly OrderDbContext _context;
        private readonly ProductClient _productClient;

        public OrderServices(OrderDbContext context, ProductClient productClient)
        {
            _context = context;
            _productClient = productClient;
        }

        public async Task<List<Order>> GetAllAsync()
        {
            return await _context.Orders.ToListAsync();
        }

        public async Task<Order?> GetByIdAsync(int id)
        {
            return await _context.Orders.FindAsync(id);
        }

        public async Task<Order> CreateOrderAsync(CreateOrderRequest request)
        {
            try
            {
                var product = await _productClient.GetProductByIdAsync(request.ProductId);

                if (product == null)
                    return null;


                var stockUpdated = await _productClient
                    .ReduceStockAsync(
                        request.ProductId,
                        request.Quantity);

                if (!stockUpdated)
                    return null;

                var order = new Order
                {
                    ProductId = product.Id,
                    Quantity = request.Quantity,
                    TotalPrice = product.Price * request.Quantity
                };
                _context.Orders.Add(order);
                await _context.SaveChangesAsync();
                return order;
            }
            catch
            {
                await _productClient.RestoreStockAsync(request.ProductId, request.Quantity);
                throw;
            }
        }
    }
}
