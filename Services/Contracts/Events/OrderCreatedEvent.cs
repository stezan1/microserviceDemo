namespace Contracts.Events
{
    public record OrderCreatedEvent
    (
        int OrderId,
        int ProductId,
        int Quantity
    );
}
