using System;
using System.Collections.Generic;
using System.Text;

namespace Contracts.Events
{
    public record ProductCreatedEvent
    (
        int ProductId,
        string Name,
        decimal Price,
        int InitialStock
    );
}
