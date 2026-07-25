using Contracts.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Models;

namespace OrderService.Consumers
{
    public class ProductCreatedConsumer : IConsumer<ProductCreatedEvent>
    {
        private readonly OrderDbContext _context;
        public ProductCreatedConsumer(OrderDbContext context)
        {
            _context = context;
        }
        public async Task Consume(ConsumeContext<ProductCreatedEvent> context)
        {
            var message = context.Message;

            // Idempotency check
            if (await _context.ProductSnapshots.AnyAsync(x => x.ProductId == message.ProductId))
            {
                return;
            }
            var snapshot = new ProductSnapshot
            {
                ProductId = message.ProductId,
                Name = message.Name,
                Price = message.Price
            };

            _context.ProductSnapshots.Add(snapshot);

            await _context.SaveChangesAsync();
        }
    }
}
