using Contracts.Events;
using InventoryService.Data;
using InventoryService.Models;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace InventoryService.Consumers
{
    public class ProductCreatedConsumer : IConsumer<ProductCreatedEvent>
    {
        private readonly InventoryDbContext _context;
        private readonly ILogger<ProductCreatedConsumer> _logger;

        public ProductCreatedConsumer(InventoryDbContext context, ILogger<ProductCreatedConsumer> logger)
        {
            _context = context;
            _logger = logger;
        }
        public async Task Consume(ConsumeContext<ProductCreatedEvent> context)
        {
            var message = context.Message;

            _logger.LogInformation("Received ProductCreatedEvent for ProductId {ProductId}", message.ProductId);

            var inventory = new InventoryItem
            {
                ProductId = message.ProductId,
                AvailableQuantity = message.InitialStock
            };

            _context.Inventory.Add(inventory);

            await _context.SaveChangesAsync();

            _logger.LogInformation("Inventory item created for ProductId {ProductId}", message.ProductId);
        }
    }
}
