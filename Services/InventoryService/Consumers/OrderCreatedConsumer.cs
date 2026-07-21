using Contracts.Events;
using InventoryService.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using static MassTransit.Monitoring.Performance.BuiltInCounters;

namespace InventoryService.Consumers
{
    public class OrderCreatedConsumer : IConsumer<OrderCreatedEvent>
    {
        private readonly InventoryDbContext _context;
        public OrderCreatedConsumer(InventoryDbContext context)
        {
            _context = context;
        }
        public async Task Consume(ConsumeContext<OrderCreatedEvent> context)
        {
            var message = context.Message;

            var inventory = await _context.Inventory.FirstOrDefaultAsync(x =>x.ProductId == message.ProductId);

            if (inventory == null)
                throw new Exception("Inventory not found");

            if (inventory.AvailableQuantity < message.Quantity)
                throw new Exception("Not enough stock");

            inventory.AvailableQuantity -= message.Quantity;

            await _context.SaveChangesAsync();
        }
    }
}
