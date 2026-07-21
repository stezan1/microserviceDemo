using Contracts.Events;
using InventoryService.Data;
using InventoryService.Models;
using MassTransit;

namespace InventoryService.Consumers
{
    public class ProductCreatedConsumer : IConsumer<ProductCreatedEvent>
    {
        private readonly InventoryDbContext _context;
        public ProductCreatedConsumer(InventoryDbContext context)
        {
            _context = context;
        }
        public async Task Consume(ConsumeContext<ProductCreatedEvent> context)
        {
            var message = context.Message;

            var inventory = new InventoryItem
            {
                ProductId = message.ProductId,
                AvailableQuantity = message.InitialStock
            };

            _context.Inventory.Add(inventory);

            await _context.SaveChangesAsync();
        }
    }
}
