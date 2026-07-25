using Contracts.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Dtos;
using OrderService.Models;

namespace OrderService.Services
{
    public class OrderServices : IOrderService
    {
        private readonly OrderDbContext _context;
        private readonly IPublishEndpoint _publishEndpoint;

        public OrderServices(OrderDbContext context, IPublishEndpoint publishEndpoint)
        {
            _context = context;
            _publishEndpoint = publishEndpoint;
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
                //var product = await _productClient.GetProductByIdAsync(request.ProductId);

                var product = await _context.ProductSnapshots.FirstOrDefaultAsync(x => x.ProductId == request.ProductId);

                if (product == null)
                    return null;

                var order = new Order
                {
                    ProductId = product.Id,
                    Quantity = request.Quantity,
                    TotalPrice = product.Price * request.Quantity
                };

                _context.Orders.Add(order);


                await _publishEndpoint.Publish(
                    new OrderCreatedEvent(
                        order.Id,
                        order.ProductId,
                        order.Quantity)
                    );

                await _context.SaveChangesAsync();

                return order;
            }
            catch
            {
                throw;
            }
        }

        public async Task<ProductSnapshot?> GetProductSnapshotByIdAsync(int productId)
        {
            return await _context.ProductSnapshots.FirstOrDefaultAsync(x => x.ProductId == productId);
        }
    }
}
